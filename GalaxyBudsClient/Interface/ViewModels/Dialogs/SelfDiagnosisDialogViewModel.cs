using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GalaxyBudsClient.Generated.I18N;
using GalaxyBudsClient.Message;
using GalaxyBudsClient.Message.Decoder;
using GalaxyBudsClient.Message.Encoder;
using GalaxyBudsClient.Model.Config;
using GalaxyBudsClient.Model.Constants;
using GalaxyBudsClient.Model.Specifications;

namespace GalaxyBudsClient.Interface.ViewModels.Dialogs;

/// <summary>
/// Runs all tests that the connected model supports.
/// Buds3 and later don't fill in most values of the <see cref="MsgIds.SELF_TEST"/> response, and Buds Core don't
/// answer it at all. Models before Buds2 Pro have no other diagnosis commands.
/// </summary>
public partial class SelfDiagnosisDialogViewModel : ViewModelBase
{
    private static readonly TimeSpan ResponseTimeout = TimeSpan.FromSeconds(5);
    // The earbuds collect accelerometer data for up to 8 seconds
    private static readonly TimeSpan SelfTestTimeout = TimeSpan.FromSeconds(10);
    // Usually takes less than 5 seconds
    private static readonly TimeSpan FitTestTimeout = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan SpeakerTimeout = TimeSpan.FromSeconds(10);
    // Fixed in the firmware
    private static readonly TimeSpan TouchTimeout = TimeSpan.FromSeconds(10);
    // The earbuds wait up to 9 seconds for the case
    private static readonly TimeSpan ChargingTimeout = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan ConfirmationDelay = TimeSpan.FromMilliseconds(800);

    /// <summary>
    /// Give up if this many requests in a row time out without any sign of life from the earbuds
    /// </summary>
    private const int MaximumSilentRequests = 2;

    // Limits used by the firmware
    private const double MinimumTemperature = 1;
    private const double MaximumTemperature = 45;

    private readonly IDeviceSpec _spec;
    private readonly Func<SppMessage, Task> _send;
    private readonly Func<bool> _isConnected;
    private readonly TimeProvider _time;
    
    private IBasicStatusUpdate? _status;
    private Task<SelfTestDecoder?>? _selfTest;
    private CancellationTokenSource? _currentTest;
    private int _silentRequests;
    private bool _isClosed;

    private event Action<BaseMessageDecoder>? Decoded;

    [Reactive] private string _header = Strings.SelftestHeader;
    [Reactive] private double _progress;
    [Reactive] private bool _isRunning;
    [Reactive] private bool _canSkip;
    [Reactive] private bool _canRetryFailed;
    [Reactive] private SelfDiagnosisItemViewModel? _currentItem;

    public IReadOnlyList<SelfDiagnosisItemViewModel> Items { get; }
    internal TemperatureUnits TemperatureUnit { get; init; } = Settings.Data.TemperatureUnit;

    public SelfDiagnosisDialogViewModel(IDeviceSpec spec, IBasicStatusUpdate? status,
        Func<SppMessage, Task> send, Func<bool> isConnected, TimeProvider? time = null)
    {
        _spec = spec;
        _status = status;
        _send = send;
        _isConnected = isConnected;
        _time = time ?? TimeProvider.System;

        // First everything that runs without the user, then in the ears, then in the case
        var items = new List<SelfDiagnosisItemViewModel>();
        if (spec.Device != Models.Buds)
            items.Add(new SelfDiagnosisItemViewModel(Strings.SelfdiagBattery, TestBatteryAsync) { IsRepeatable = false });
        if (spec.Supports(Features.SelfDiagnosis))
        {
            items.Add(new SelfDiagnosisItemViewModel(Strings.SelfdiagTemperature, TestTemperatureAsync));
            items.Add(new SelfDiagnosisItemViewModel(Strings.SelfdiagAccelerometer, TestAccelerometerAsync));
            items.Add(new SelfDiagnosisItemViewModel(Strings.SelfdiagVersion, TestVersionAsync));
        }
        else if (spec.Device != Models.BudsCore)
        {
            items.Add(new SelfDiagnosisItemViewModel(Strings.SelfdiagSensors, TestSensorsAsync));
        }

        items.Add(new SelfDiagnosisItemViewModel(Strings.SelfdiagWearing, TestWearingAsync));
        if (spec.Supports(Features.GearFitTest))
            items.Add(new SelfDiagnosisItemViewModel(Strings.SelfdiagFit, TestFitAsync));

        if (spec.Supports(Features.SelfDiagnosis) || IsLegacy)
        {
            items.Add(new SelfDiagnosisItemViewModel(HasTouchSensor ? Strings.SelfdiagTouch : Strings.SelfdiagPinch, TestTouchAsync));
            items.Add(new SelfDiagnosisItemViewModel(Strings.SelfdiagSpeaker, TestSpeakerAsync));
            items.Add(new SelfDiagnosisItemViewModel(Strings.SelfdiagWiredCharging,
                (item, cancel) => TestChargingAsync(item, SelfDiagnosticsCommands.WiredCharging, cancel)));
            if (spec.Supports(Features.WirelessCharging))
                items.Add(new SelfDiagnosisItemViewModel(Strings.SelfdiagWirelessCharging,
                    (item, cancel) => TestChargingAsync(item, SelfDiagnosticsCommands.WirelessCharging, cancel)));
        }
        else
        {
            items.Add(new SelfDiagnosisItemViewModel(Strings.SelfdiagSpeaker, TestSpeakerByRingingAsync));
        }
        Items = items;
    }

    private bool IsLegacy => _spec.Supports(Features.SelfDiagnosisLegacy);
    private bool HasTouchSensor => _spec.Device == Models.BudsOn || IsLegacy;

    #region Control

    public Task RunAllAsync() => RunAsync(Items);

    public Task RetryAsync(SelfDiagnosisItemViewModel item) => RunAsync([item]);

    public Task RetryFailedAsync() => RunAsync(Items.Where(IsRetryable).ToArray());

    public void Skip()
    {
        if (CanSkip)
            _currentTest?.Cancel();
    }

    public void Close()
    {
        _isClosed = true;
        _currentTest?.Cancel();
    }

    public void OnDisconnected() => _currentTest?.Cancel();

    public void OnMessageDecoded(BaseMessageDecoder decoder)
    {
        _silentRequests = 0;
        if (decoder is IBasicStatusUpdate status)
            _status = status;
        Decoded?.Invoke(decoder);
    }

    private bool IsUnresponsive => _silentRequests >= MaximumSilentRequests;

    private static bool IsRetryable(SelfDiagnosisItemViewModel item) =>
        item is { State: SelfDiagnosisState.Failed, CanRetry: true };

    private async Task RunAsync(IReadOnlyList<SelfDiagnosisItemViewModel> items)
    {
        if (IsRunning || items.Count == 0)
            return;

        _selfTest = null;
        _silentRequests = 0;
        IsRunning = true;
        CanRetryFailed = false;
        Header = Strings.SelftestHeader;
        foreach (var item in Items)
            item.IsCompact = true;
        foreach (var item in items)
            item.Apply(new SelfDiagnosisResult(SelfDiagnosisState.Waiting, string.Empty));

        for (var i = 0; i < items.Count && !_isClosed; i++)
        {
            Progress = 100d * i / items.Count;
            CurrentItem = items[i];
            items[i].Begin();
            items[i].Apply(await RunTestAsync(items[i]));
            CanSkip = false;
        }

        Progress = 100;
        CurrentItem = null;
        foreach (var item in Items)
            item.IsCompact = false;
        CanRetryFailed = Items.Any(IsRetryable);
        Header = IsUnresponsive ? Strings.SystemNoResponse :
            Items.Any(x => x.State == SelfDiagnosisState.Failed) ? Strings.SelftestFailLong :
            Items.All(x => x.State == SelfDiagnosisState.Passed) ? Strings.SelftestPassLong : Strings.SelfdiagIncomplete;
        IsRunning = false;
    }

    private async Task<SelfDiagnosisResult> RunTestAsync(SelfDiagnosisItemViewModel item)
    {
        if (!_isConnected())
            return Skipped(Strings.SelfdiagSkippedDisconnected);
        if (IsUnresponsive)
            return Skipped(Strings.SystemNoResponse);

        using var cancel = new CancellationTokenSource();
        _currentTest = cancel;
        try
        {
            return await item.Test(item, cancel.Token);
        }
        catch (OperationCanceledException)
        {
            return Skipped(_isConnected() ? Strings.SelfdiagSkipped : Strings.SelfdiagSkippedDisconnected);
        }
        finally
        {
            _currentTest = null;
            // Drop everything that still waits for the earbuds or the user
            cancel.Cancel();
        }
    }

    #endregion

    #region Tests judged by the earbuds

    private async Task<SelfDiagnosisResult> TestBatteryAsync(SelfDiagnosisItemViewModel item, CancellationToken cancel)
    {
        var response = await QueryAsync<SocBatteryCycleDecoder>(Request(MsgIds.SOC_BATTERY_CYCLE), null, ResponseTimeout, cancel);
        if (response == null)
            return NoResponse();

        // Without a known limit, the numbers are only for information
        if (response.MaximumCycles == null)
            return JudgeSides(_ => true, verdict: Cycles);

        var result = JudgeSides(side => side == Devices.L ? !response.IsLeftBatteryBad : !response.IsRightBatteryBad, Cycles);
        return response.IsLeftBatteryBad || response.IsRightBatteryBad
            ? result with { Description = $"{result.Description}. {string.Format(Strings.SelfdiagBatteryBad, response.MaximumCycles)}" }
            : result;

        string Cycles(Devices side) =>
            string.Format(Strings.SelfdiagCycles, side == Devices.L ? response.LeftCycles : response.RightCycles);
    }

    private async Task<SelfDiagnosisResult> TestTemperatureAsync(SelfDiagnosisItemViewModel item, CancellationToken cancel)
    {
        // The earbuds answer several times and fill in the values of each side later
        DebugGetAllDataDecoder? last = null;
        var response = await QueryAsync<DebugGetAllDataDecoder>(Request(MsgIds.DEBUG_GET_ALL_DATA), x =>
        {
            last = x;
            return Sides.All(side => !IsPresent(side) || Temperature(x, side) != 0);
        }, ResponseTimeout, cancel) ?? last;
        if (response == null)
            return NoResponse();

        return JudgeSides(
            side => Temperature(response, side) is >= MinimumTemperature and < MaximumTemperature,
            side => TemperatureUnit == TemperatureUnits.Fahrenheit
                ? $"{Temperature(response, side) * 9 / 5 + 32:0.0} °F"
                : $"{Temperature(response, side):0.0} °C");

        static double Temperature(DebugGetAllDataDecoder data, Devices side) =>
            side == Devices.L ? data.LeftThermistor : data.RightThermistor;
    }

    private async Task<SelfDiagnosisResult> TestAccelerometerAsync(SelfDiagnosisItemViewModel item, CancellationToken cancel)
    {
        var response = await RequestSelfTestAsync(cancel);
        return response == null
            ? NoResponse()
            : JudgeSides(side => side == Devices.L ? response.AllLeftAccelerator : response.AllRightAccelerator);
    }

    private async Task<SelfDiagnosisResult> TestVersionAsync(SelfDiagnosisItemViewModel item, CancellationToken cancel)
    {
        var response = await RequestSelfTestAsync(cancel);
        if (response == null)
            return NoResponse();

        return response is { HardwareVersion: true, SoftwareVersion: true } &&
               (response.LeftBluetoothAddress || !IsPresent(Devices.L)) &&
               (response.RightBluetoothAddress || !IsPresent(Devices.R))
            ? Passed(Strings.SelfdiagVersionPass)
            : Failed(Strings.SelfdiagVersionFail);
    }

    private async Task<SelfDiagnosisResult> TestSensorsAsync(SelfDiagnosisItemViewModel item, CancellationToken cancel)
    {
        var response = await RequestSelfTestAsync(cancel);
        if (response == null)
            return NoResponse();

        (string Name, bool Left, bool Right)[] tests =
        [
            (Strings.SystemBtaddr, response.LeftBluetoothAddress, response.RightBluetoothAddress),
            (Strings.SystemSerial, response.LeftSerialNo, response.RightSerialNo),
            (Strings.SystemProximity, response.LeftProximity, response.RightProximity),
            (Strings.SystemThermo, response.LeftThermistor, response.RightThermistor),
            (Strings.SystemAdcSoc, response.LeftAdcSoc, response.RightAdcSoc),
            (Strings.SystemAdcVoltage, response.LeftAdcVCell, response.RightAdcVCell),
            (Strings.SystemAdcCurrent, response.LeftAdcCurrent, response.RightAdcCurrent),
            (Strings.SystemHall, response.LeftHall, response.RightHall),
            (Strings.SystemAccel, response.AllLeftAccelerator, response.AllRightAccelerator)
        ];

        var failed = new List<string>();
        if (!response.HardwareVersion)
            failed.Add(Strings.SystemHwver);
        if (!response.SoftwareVersion)
            failed.Add(Strings.SystemSwver);
        if (!response.TouchFirmwareVersion)
            failed.Add(Strings.SystemTouchver);
        foreach (var (name, left, right) in tests)
        {
            if (!left && IsPresent(Devices.L))
                failed.Add($"{name} ({Strings.Left})");
            if (!right && IsPresent(Devices.R))
                failed.Add($"{name} ({Strings.Right})");
        }

        return failed.Count == 0
            ? Passed(Strings.SelfdiagSensorsPass)
            : Failed($"{Strings.SelftestFail}: {string.Join(", ", failed)}");
    }

    private Task<SelfTestDecoder?> RequestSelfTestAsync(CancellationToken cancel)
    {
        // One response covers two items
        if (_selfTest is not { IsCompletedSuccessfully: true })
            _selfTest = QueryAsync<SelfTestDecoder>(Request(MsgIds.SELF_TEST), null, SelfTestTimeout, cancel);
        return _selfTest;
    }

    private async Task<SelfDiagnosisResult> TestFitAsync(SelfDiagnosisItemViewModel item, CancellationToken cancel)
    {
        if (!Sides.All(IsWorn))
            return Skipped(Strings.SelfdiagSkippedNotWorn);

        // The result is wrong if the earbuds were just put in and still move
        CanSkip = true;
        var prompt = item.OpenPrompt();
        prompt.SetText(Strings.SelfdiagFitReadyTitle, Strings.SelfdiagFitReadyHint);
        foreach (var side in Sides)
            prompt[side].Set(Strings.SelfdiagWorn, done: true);
        await prompt.AskAsync(cancel, SelfDiagnosisAnswer.Start);

        item.IsBusy = true;
        prompt.Answers = [];
        prompt.SetText(Strings.SelfdiagFitTitle, Strings.SelfdiagFitHint);
        foreach (var side in Sides)
            prompt[side].Set(Strings.SelfdiagChecking, active: true);

        try
        {
            var response = await QueryAsync<FitTestDecoder>(Request(MsgIds.CHECK_THE_FIT_OF_EARBUDS, 1), null, FitTestTimeout, cancel);
            if (response == null)
                return NoResponse();

            var result = JudgeSides(
                side => Fit(response, side) == FitTestDecoder.Result.Good,
                describe: null,
                verdict: side => Fit(response, side) switch
                {
                    FitTestDecoder.Result.Good => Strings.GftGood,
                    FitTestDecoder.Result.Bad => Strings.GftBad,
                    _ => Strings.GftFail
                });
            return result.State == SelfDiagnosisState.Failed
                ? result with { Description = $"{result.Description}. {Strings.SelfdiagFitBad}" }
                : result;
        }
        finally
        {
            await _send(Request(MsgIds.CHECK_THE_FIT_OF_EARBUDS, 0));
        }

        static FitTestDecoder.Result Fit(FitTestDecoder data, Devices side) => side == Devices.L ? data.Left : data.Right;
    }

    private async Task<SelfDiagnosisResult> TestChargingAsync(SelfDiagnosisItemViewModel item,
        SelfDiagnosticsCommands command, CancellationToken cancel)
    {
        var isWireless = command == SelfDiagnosticsCommands.WirelessCharging;
        
        CanSkip = true;
        var prompt = item.OpenPrompt();
        if (isWireless)
            prompt.SetText(Strings.SelfdiagWirelessTitle, Strings.SelfdiagWirelessHint);
        else
            prompt.SetText(Strings.SelfdiagWiredTitle, Strings.SelfdiagWiredHint);
        foreach (var side in Sides)
            prompt[side].Set(isWireless ? Strings.SelfdiagKeepInCase : Strings.SelfdiagPutInCase);
        await prompt.AskAsync(cancel, SelfDiagnosisAnswer.Ready);

        CanSkip = false;
        item.IsBusy = true;
        prompt.Answers = [];
        prompt.SetText(Strings.SelfdiagChargingTitle, Strings.SelfdiagChargingHint);
        foreach (var side in Sides)
            prompt[side].Set(Strings.SelfdiagChecking);

        var response = await QueryAsync<SelfDiagnosticsDecoder>(Request(command),
            x => x.Command == command, ChargingTimeout, cancel);
        return response?.Value switch
        {
            null => NoResponse(),
            0 => Passed(Strings.SelfdiagChargingPass),
            1 => Failed(Strings.SelfdiagChargingBattery), // Buds Core
            2 => Failed(Strings.SelfdiagChargingNotInCase),
            3 => Failed(isWireless ? Strings.SelfdiagChargingNoPad : Strings.SelfdiagChargingNoCable),
            4 => Failed(Strings.SelfdiagChargingTooHot),
            5 => Failed(Strings.SelfdiagChargingTooCold),
            _ => Failed(Strings.SelfdiagChargingFault)
        };
    }

    #endregion

    #region Tests confirmed by the user

    private async Task<SelfDiagnosisResult> TestWearingAsync(SelfDiagnosisItemViewModel item, CancellationToken cancel)
    {
        CanSkip = true;
        var prompt = item.OpenPrompt();
        prompt.SetText(Strings.SelfdiagWearingTitle, Strings.SelfdiagWearingHint);
        var answer = prompt.AskAsync(cancel, SelfDiagnosisAnswer.NotDetected);

        while (true)
        {
            var update = NextAsync<BaseMessageDecoder>(x => x is IBasicStatusUpdate, cancel);
            foreach (var side in Sides)
            {
                var isWorn = IsWorn(side);
                prompt[side].Set(!IsPresent(side) ? Strings.PlacementDisconnected :
                    isWorn ? Strings.SelfdiagWorn : Strings.SelfdiagNotWorn, active: !isWorn, done: isWorn);
            }

            if (Sides.All(side => IsWorn(side) || !IsPresent(side)))
                break;
            if (await Task.WhenAny(update, answer) == answer)
            {
                await answer;
                return JudgeSides(IsWorn);
            }
            await update;
        }

        prompt.Answers = [];
        await Task.Delay(ConfirmationDelay, _time, cancel);
        return JudgeSides(IsWorn);
    }

    private async Task<SelfDiagnosisResult> TestTouchAsync(SelfDiagnosisItemViewModel item, CancellationToken cancel)
    {
        CanSkip = true;
        var prompt = item.OpenPrompt();
        try
        {
            return await TestSidesAsync(prompt, side => TestTouchAsync(prompt, side, cancel), Strings.SelfdiagDetected, Strings.SelfdiagNotDetected);
        }
        finally
        {
            // Without this, touches stay blocked on Buds Core. The right side has to be the last one.
            if (IsLegacy)
            {
                foreach (var side in Sides)
                    await _send(Request(SelfDiagnosticsCommands.TouchStop, side));
            }
        }
    }

    private async Task<bool> TestTouchAsync(SelfDiagnosisPromptViewModel prompt, Devices side, CancellationToken cancel)
    {
        var isLeft = side == Devices.L;
        var detected = HasTouchSensor ? SelfDiagnosticsCommands.TouchDetected : SelfDiagnosticsCommands.PinchDetected;
        var start = HasTouchSensor ? SelfDiagnosticsCommands.TouchStart : SelfDiagnosticsCommands.PinchStart;

        while (true)
        {
            prompt.SetText(HasTouchSensor
                ? isLeft ? Strings.SelfdiagTouchLeft : Strings.SelfdiagTouchRight
                : isLeft ? Strings.SelfdiagPinchLeft : Strings.SelfdiagPinchRight, Strings.SelfdiagTouchHint);
            prompt[side].Set(Strings.SelfdiagWaiting, active: true);

            using var attempt = CancellationTokenSource.CreateLinkedTokenSource(cancel);
            var answer = prompt.AskAsync(attempt.Token, SelfDiagnosisAnswer.NotDetected);
            var touch = RequestAsync<SelfDiagnosticsDecoder>(Request(start, side),
                x => x.Command == detected && x.Side == side, TouchTimeout, attempt.Token);
            _ = prompt.CountDownAsync(TouchTimeout, _time, attempt.Token);

            var isAnswered = await Task.WhenAny(touch, answer) == answer;
            if (isAnswered)
                await answer;
            var isDetected = !isAnswered && await touch != null;
            attempt.Cancel();
            if (isAnswered)
                return false;

            if (isDetected)
            {
                prompt.Answers = [];
                prompt[side].Set(Strings.SelfdiagDetected, done: true);
                await Task.Delay(ConfirmationDelay, _time, cancel);
                return true;
            }

            prompt.SetText(isLeft ? Strings.SelfdiagNoSignalLeft : Strings.SelfdiagNoSignalRight, Strings.SelfdiagNoSignalHint);
            prompt[side].Set(Strings.SelfdiagNoSignal);
            if (await prompt.AskAsync(cancel, SelfDiagnosisAnswer.TryAgain, SelfDiagnosisAnswer.NotDetected) == SelfDiagnosisAnswer.NotDetected)
                return false;
        }
    }

    private async Task<SelfDiagnosisResult> TestSpeakerAsync(SelfDiagnosisItemViewModel item, CancellationToken cancel)
    {
        CanSkip = true;
        var prompt = item.OpenPrompt();
        return await TestSidesAsync(prompt, side => TestSpeakerAsync(prompt, side, cancel), Strings.SelfdiagHeard, Strings.SelfdiagNotHeard);
    }

    private async Task<bool> TestSpeakerAsync(SelfDiagnosisPromptViewModel prompt, Devices side, CancellationToken cancel)
    {
        prompt.SetText(side == Devices.L ? Strings.SelfdiagSpeakerLeft : Strings.SelfdiagSpeakerRight, Strings.SelfdiagSpeakerHint);

        while (true)
        {
            prompt[side].Set(Strings.SelfdiagPlaying, active: true);

            using var attempt = CancellationTokenSource.CreateLinkedTokenSource(cancel);
            var answer = prompt.AskAsync(attempt.Token, SelfDiagnosisAnswer.Yes, SelfDiagnosisAnswer.No, SelfDiagnosisAnswer.PlayAgain);
            var sound = RequestAsync<SelfDiagnosticsDecoder>(
                Request(SelfDiagnosticsCommands.SpeakerStart, side),
                x => x.Command == SelfDiagnosticsCommands.SpeakerFinished, SpeakerTimeout, attempt.Token);
            try
            {
                if (await Task.WhenAny(sound, answer) == sound)
                {
                    await sound;
                    prompt[side].Set(Strings.SelfdiagWaitingForAnswer, active: true);
                }

                var choice = await answer;
                if (choice != SelfDiagnosisAnswer.PlayAgain)
                    return choice == SelfDiagnosisAnswer.Yes;
            }
            finally
            {
                if (!sound.IsCompletedSuccessfully)
                    await _send(Request(SelfDiagnosticsCommands.SpeakerStop, side));
                attempt.Cancel();
            }
        }
    }

    /// <summary>
    /// For models without a speaker test: use the sound that helps to find lost earbuds and mute one side at a time
    /// </summary>
    private async Task<SelfDiagnosisResult> TestSpeakerByRingingAsync(SelfDiagnosisItemViewModel item, CancellationToken cancel)
    {
        CanSkip = true;
        var prompt = item.OpenPrompt();

        // The sound is too loud for the ears
        while (Sides.Any(IsWorn))
        {
            var update = NextAsync<BaseMessageDecoder>(x => x is IBasicStatusUpdate, cancel);
            prompt.SetText(Strings.SelfdiagTakeOutTitle, Strings.SelfdiagTakeOutHint);
            foreach (var side in Sides)
                prompt[side].Set(IsWorn(side) ? Strings.SelfdiagWorn : Strings.SelfdiagNotWorn, active: IsWorn(side), done: !IsWorn(side));
            await update;
        }

        prompt.SetText(Strings.SelfdiagRingTitle, Strings.SelfdiagRingHint);
        foreach (var side in Sides)
            prompt[side].Set(IsPresent(side) ? Strings.SelfdiagNotWorn : Strings.PlacementDisconnected);
        await prompt.AskAsync(cancel, SelfDiagnosisAnswer.Start);

        await _send(Request(MsgIds.FIND_MY_EARBUDS_START));
        try
        {
            return await TestSidesAsync(prompt, side => TestRingingAsync(prompt, side, cancel), Strings.SelfdiagHeard, Strings.SelfdiagNotHeard);
        }
        finally
        {
            await MuteAsync(null);
            await _send(Request(MsgIds.FIND_MY_EARBUDS_STOP));
        }
    }

    private async Task<bool> TestRingingAsync(SelfDiagnosisPromptViewModel prompt, Devices side, CancellationToken cancel)
    {
        prompt.SetText(side == Devices.L ? Strings.SelfdiagSpeakerLeft : Strings.SelfdiagSpeakerRight, Strings.SelfdiagRingingHint);
        prompt[side].Set(Strings.SelfdiagPlaying, active: true);
        
        await MuteAsync(side == Devices.L ? Devices.R : Devices.L);
        return await prompt.AskAsync(cancel, SelfDiagnosisAnswer.Yes, SelfDiagnosisAnswer.No) == SelfDiagnosisAnswer.Yes;
    }

    private Task MuteAsync(Devices? side) => _send(new FmgMuteEarbudEncoder
    {
        IsLeftMuted = side == Devices.L,
        IsRightMuted = side == Devices.R
    }.Encode());

    private async Task<SelfDiagnosisResult> TestSidesAsync(SelfDiagnosisPromptViewModel prompt, Func<Devices, Task<bool>> test,
        string passed, string failed)
    {
        foreach (var side in Sides)
            prompt[side].Set(IsPresent(side) ? Strings.SelfdiagUpNext : Strings.PlacementDisconnected, dimmed: true);

        var results = new Dictionary<Devices, bool>();
        foreach (var side in Sides)
        {
            if (!IsPresent(side))
                continue;
            
            results[side] = await test(side);
            prompt[side].Set(results[side] ? passed : failed, done: results[side]);
        }
        return JudgeSides(side => results.GetValueOrDefault(side));
    }

    #endregion

    #region Helpers

    private static readonly Devices[] Sides = [Devices.L, Devices.R];

    private bool IsPresent(Devices side) => _status == null || (side == Devices.L
        ? _status is { BatteryL: > 0, PlacementL: not PlacementStates.Disconnected }
        : _status is { BatteryR: > 0, PlacementR: not PlacementStates.Disconnected });

    private bool IsWorn(Devices side) => IsPresent(side) &&
        (side == Devices.L ? _status?.PlacementL : _status?.PlacementR) == PlacementStates.Wearing;

    private static SppMessage Request(MsgIds id, params byte[] payload) => new(id, MsgTypes.Request, payload);

    private SppMessage Request(SelfDiagnosticsCommands command, Devices? side = null) =>
        new SelfDiagnosticsEncoder { TargetModel = _spec.Device, Command = command, Side = side }.Encode();

    private static SelfDiagnosisResult Passed(string description) => new(SelfDiagnosisState.Passed, description);
    private static SelfDiagnosisResult Failed(string description) => new(SelfDiagnosisState.Failed, description);
    private static SelfDiagnosisResult Skipped(string description) => new(SelfDiagnosisState.Skipped, description);
    // Says nothing about the tested part, so this is not a failure
    private static SelfDiagnosisResult NoResponse() => Skipped(Strings.SelfdiagNoResponse);

    private SelfDiagnosisResult JudgeSides(Func<Devices, bool> isPassed, Func<Devices, string>? describe = null,
        Func<Devices, string>? verdict = null)
    {
        var texts = Sides.Select(side =>
        {
            var name = side == Devices.L ? Strings.Left : Strings.Right;
            if (!IsPresent(side))
                return $"{name}: {Strings.PlacementDisconnected}";

            var text = verdict?.Invoke(side) ?? (isPassed(side) ? Strings.SelftestPass : Strings.SelftestFail);
            return $"{name}: {text}" + (describe == null ? string.Empty : $" ({describe(side)})");
        });

        return new SelfDiagnosisResult(
            Sides.All(side => IsPresent(side) && isPassed(side)) ? SelfDiagnosisState.Passed : SelfDiagnosisState.Failed,
            string.Join(", ", texts));
    }

    /// <summary>
    /// Sends a request that the earbuds have to answer without the help of the user
    /// </summary>
    private async Task<T?> QueryAsync<T>(SppMessage request, Func<T, bool>? match, TimeSpan timeout, CancellationToken cancel)
        where T : BaseMessageDecoder
    {
        var response = await RequestAsync(request, match, timeout, cancel);
        if (response == null)
            _silentRequests++;
        return response;
    }

    private async Task<T?> RequestAsync<T>(SppMessage request, Func<T, bool>? match, TimeSpan timeout, CancellationToken cancel)
        where T : BaseMessageDecoder
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        var response = NextAsync(match, stop.Token);
        try
        {
            await _send(request);
            return await response.WaitAsync(timeout, _time, cancel);
        }
        catch (TimeoutException)
        {
            return null;
        }
        finally
        {
            stop.Cancel();
        }
    }

    private async Task<T> NextAsync<T>(Func<T, bool>? match, CancellationToken cancel) where T : BaseMessageDecoder
    {
        var source = new TaskCompletionSource<T>();
        Decoded += OnDecoded;
        try
        {
            return await source.Task.WaitAsync(cancel);
        }
        finally
        {
            Decoded -= OnDecoded;
        }

        void OnDecoded(BaseMessageDecoder decoder)
        {
            if (decoder is T response && match?.Invoke(response) != false)
                source.TrySetResult(response);
        }
    }

    #endregion
}
