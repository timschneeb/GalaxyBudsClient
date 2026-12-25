using System.Buffers.Binary;
using FluentAssertions;
using GalaxyBudsClient.Interface.ViewModels.Dialogs;
using GalaxyBudsClient.Message;
using GalaxyBudsClient.Message.Decoder;
using GalaxyBudsClient.Message.Encoder;
using GalaxyBudsClient.Model.Constants;
using GalaxyBudsClient.Model.Specifications;

namespace GalaxyBudsClient.Tests;

[TestFixture]
public class SelfDiagnosisTests
{
    [TestCase(SelfDiagnosticsCommands.WiredCharging, null, "020100FF")]
    [TestCase(SelfDiagnosticsCommands.PinchStart, Devices.L, "00030101")]
    [TestCase(SelfDiagnosticsCommands.PinchStart, Devices.R, "00030100")]
    [TestCase(SelfDiagnosticsCommands.TouchStart, Devices.L, "05030101")]
    [TestCase(SelfDiagnosticsCommands.SpeakerStart, Devices.R, "00040100")]
    public void Encoder_MatchesOfficialApp(SelfDiagnosticsCommands command, Devices? side, string payload)
    {
        var message = new SelfDiagnosticsEncoder { Command = command, Side = side }.Encode();

        message.Id.Should().Be(MsgIds.SELF_DIAGNOSTICS);
        Convert.ToHexString(message.Payload).Should().Be(payload);
    }

    [TestCase(SelfDiagnosticsCommands.WiredCharging, null, MsgIds.SD_CABLE_CHARGING, 0xFF)]
    [TestCase(SelfDiagnosticsCommands.WirelessCharging, null, MsgIds.SD_WIRELESS_CHARGING, 0xFF)]
    [TestCase(SelfDiagnosticsCommands.TouchStart, Devices.L, MsgIds.SD_TOUCH_START, 1)]
    [TestCase(SelfDiagnosticsCommands.TouchStop, Devices.R, MsgIds.SD_TOUCH_STOP, 0)]
    [TestCase(SelfDiagnosticsCommands.SpeakerStart, Devices.R, MsgIds.SD_SPEAKER_START, 0)]
    [TestCase(SelfDiagnosticsCommands.SpeakerStop, Devices.L, MsgIds.SD_SPEAKER_STOP, 1)]
    public void Encoder_UsesSeparateMessagesOnOlderModels(SelfDiagnosticsCommands command, Devices? side, MsgIds id, byte value)
    {
        var message = new SelfDiagnosticsEncoder { TargetModel = Models.Buds2Pro, Command = command, Side = side }.Encode();

        message.Id.Should().Be(id);
        message.Payload.Should().Equal(value);
    }

    [TestCase(Models.BudsFe, new byte[] { 1, 0xFE, 0 }, SelfDiagnosticsCommands.TouchDetected, Devices.L)]
    [TestCase(Models.BudsCore, new byte[] { 0, 0xFE }, SelfDiagnosticsCommands.TouchDetected, Devices.R)]
    // Normal touches don't belong to the test, other models use the id for something else
    [TestCase(Models.BudsFe, new byte[] { 1, 0, 0 }, null, null)]
    [TestCase(Models.Buds4Pro, new byte[] { 1, 0xFE, 0 }, null, null)]
    public void TouchDecoder_OnlyAcceptsTouchesOfTheTest(Models model, byte[] payload, SelfDiagnosticsCommands? command, Devices? side)
    {
        var decoder = new SelfDiagnosticsTouchDecoder(Message(MsgIds.TOUCH_ON_BUDS, payload, model));

        decoder.Command.Should().Be(command);
        decoder.Side.Should().Be(side);
    }

    [TestCase("01030101", SelfDiagnosticsCommands.PinchDetected, 1, Devices.L)]
    [TestCase("06030100", SelfDiagnosticsCommands.TouchDetected, 0, Devices.R)]
    [TestCase("02010103", SelfDiagnosticsCommands.WiredCharging, 3, null)]
    // Buds2 Pro and Buds FE use the same id for their microphone test
    [TestCase("01", null, null, null)]
    [TestCase("", null, null, null)]
    public void Decoder_ReadsCommandAndValue(string payload, SelfDiagnosticsCommands? command, int? value, Devices? side)
    {
        var decoder = new SelfDiagnosticsDecoder(Message(MsgIds.SELF_DIAGNOSTICS, Convert.FromHexString(payload)));

        decoder.Command.Should().Be(command);
        ((int?)decoder.Value).Should().Be(value);
        decoder.Side.Should().Be(side);
    }

    [TestCase(Models.Buds4Pro, 399, false)]
    [TestCase(Models.Buds4Pro, 400, true)]
    [TestCase(Models.BudsPlus, 149, false)]
    [TestCase(Models.BudsPlus, 150, true)]
    [TestCase(Models.BudsPro, 900, false)]
    [TestCase(Models.BudsCore, 999, false)]
    [TestCase(Models.BudsCore, 1000, true)]
    public void BatteryCycles_UseTheLimitOfTheModel(Models model, int cycles, bool isBad)
    {
        var decoder = new SocBatteryCycleDecoder(Cycles(12, cycles, model));

        decoder.LeftCycles.Should().Be(12);
        decoder.RightCycles.Should().Be(cycles);
        decoder.IsLeftBatteryBad.Should().BeFalse();
        decoder.IsRightBatteryBad.Should().Be(isBad);
    }

    [TestCase(Models.Buds, 3)]
    [TestCase(Models.BudsPlus, 4)]
    [TestCase(Models.BudsLive, 4)]
    [TestCase(Models.BudsPro, 4)]
    [TestCase(Models.Buds2, 5)]
    [TestCase(Models.Buds2Pro, 8)]
    [TestCase(Models.BudsFe, 7)]
    [TestCase(Models.BudsCore, 6)]
    [TestCase(Models.Buds3, 10)]
    [TestCase(Models.Buds3Fe, 9)]
    [TestCase(Models.Buds3Pro, 10)]
    [TestCase(Models.Buds4, 10)]
    [TestCase(Models.Buds4Pro, 10)]
    [TestCase(Models.BudsOn, 8)]
    public void Items_DependOnTheModel(Models model, int count)
    {
        new Earbuds(model).ViewModel.Items.Should().HaveCount(count);
    }

    [Test]
    public async Task HealthyEarbuds_PassEverything(
        [Values(Models.Buds, Models.BudsPlus, Models.BudsLive, Models.BudsPro, Models.Buds2, Models.Buds2Pro, Models.BudsFe,
            Models.BudsCore, Models.Buds3, Models.Buds3Fe, Models.Buds3Pro, Models.Buds4, Models.Buds4Pro, Models.BudsOn)]
        Models model)
    {
        var earbuds = new Earbuds(model);

        var run = earbuds.ViewModel.RunAllAsync();
        await earbuds.PlayUntilFinished(run);

        earbuds.ViewModel.Items.Should().OnlyContain(x => x.State == SelfDiagnosisState.Passed);
        earbuds.ViewModel.Progress.Should().Be(100);
        earbuds.ViewModel.CanRetryFailed.Should().BeFalse();
    }

    [Test]
    public async Task BadBattery_NamesTheSide_AndCannotBeRepeated()
    {
        var earbuds = new Earbuds { RightCycles = 412 };

        await earbuds.PlayUntilFinished(earbuds.ViewModel.RunAllAsync());

        var battery = earbuds.ViewModel.Items[0];
        battery.State.Should().Be(SelfDiagnosisState.Failed);
        battery.Description.Should().Contain("Left: Pass (128 cycles), Right: Fail (412 cycles)");
        battery.CanRetry.Should().BeFalse();
        earbuds.ViewModel.CanRetryFailed.Should().BeFalse();
    }

    [TestCase(TemperatureUnits.Celsius, 27.4, 45.0, "°C")]
    [TestCase(TemperatureUnits.Fahrenheit, 81.3, 113.0, "°F")]
    public async Task Temperature_WaitsForBothSides(TemperatureUnits unit, double left, double right, string suffix)
    {
        // The first response only contains the values of the main earbud
        var earbuds = new Earbuds(unit: unit) { LeftTemperature = 27.4, RightTemperature = 45.0, SendsPartialData = true };

        await earbuds.PlayUntilFinished(earbuds.ViewModel.RunAllAsync());

        var temperature = earbuds.ViewModel.Items[1];
        temperature.State.Should().Be(SelfDiagnosisState.Failed);
        temperature.Description.Should().Be($"Left: Pass ({left:0.0} {suffix}), Right: Fail ({right:0.0} {suffix})");
    }

    [Test]
    public async Task UnansweredRequests_AreNotReportedAsFailures()
    {
        // Still sends its status, but no answers
        var earbuds = new Earbuds { IsSilent = true };

        var run = earbuds.ViewModel.RunAllAsync();
        await earbuds.Advance(25);

        earbuds.ViewModel.CurrentItem.Should().Be(earbuds.Item("Ear tip fit"));
        earbuds.ViewModel.Items.Take(4).Should().OnlyContain(x =>
            x.State == SelfDiagnosisState.Skipped && x.Description.StartsWith("No response") && x.CanRetry);
        earbuds.ViewModel.Close();
        await run;
    }

    [Test]
    public async Task UnresponsiveEarbuds_EndTheTest()
    {
        var earbuds = new Earbuds { IsFrozen = true };

        var run = earbuds.ViewModel.RunAllAsync();
        await earbuds.Advance(11);
        await run;

        earbuds.Sent.Should().HaveCount(2);
        earbuds.ViewModel.Header.Should().Be("No response from earbuds");
        earbuds.ViewModel.Items.Should().OnlyContain(x => x.State == SelfDiagnosisState.Skipped && x.CanRetry);

        // They work again after a restart
        earbuds.IsFrozen = false;
        await earbuds.PlayUntilFinished(earbuds.ViewModel.RunAllAsync());
        earbuds.ViewModel.Items.Should().OnlyContain(x => x.State == SelfDiagnosisState.Passed);
    }

    [Test]
    public async Task EarbudsFreezingDuringTheFitTest_DoNotBlockTheTest()
    {
        var earbuds = new Earbuds();
        var run = earbuds.ViewModel.RunAllAsync();
        await earbuds.Advance(1);

        earbuds.IsFrozen = true;
        earbuds.Item("Ear tip fit").Prompt!.Answers.Single().Command.Execute(null);
        await earbuds.Advance(16);

        earbuds.Item("Ear tip fit").State.Should().Be(SelfDiagnosisState.Skipped);
        earbuds.IsConnected = false;
        earbuds.ViewModel.OnDisconnected();
        await run;
        earbuds.ViewModel.Items.Should().NotContain(x => x.State == SelfDiagnosisState.Failed);
    }

    [Test]
    public async Task UnwornEarbuds_FailWearing_AndSkipTheFitTest()
    {
        var earbuds = new Earbuds { IsRightWorn = false };
        earbuds.Answers[earbuds.Item("Wear detection")] = SelfDiagnosisAnswer.NotDetected;

        await earbuds.PlayUntilFinished(earbuds.ViewModel.RunAllAsync());

        earbuds.Item("Wear detection").Description.Should().Be("Left: Pass, Right: Fail");
        earbuds.Item("Ear tip fit").State.Should().Be(SelfDiagnosisState.Skipped);
        earbuds.Sent.Should().NotContain(x => x.Id == MsgIds.CHECK_THE_FIT_OF_EARBUDS);
    }

    [Test]
    public async Task BadFit_NamesTheSide_AndCanBeRepeated()
    {
        var earbuds = new Earbuds { IsRightLoose = true };
        var fit = earbuds.Item("Ear tip fit");

        await earbuds.PlayUntilFinished(earbuds.ViewModel.RunAllAsync());

        fit.State.Should().Be(SelfDiagnosisState.Failed);
        fit.Description.Should().Be("Left: Good fit, Right: Bad fit. Adjust the earbuds or try other ear tips.");
        fit.CanRetry.Should().BeTrue();
    }

    [Test]
    public async Task MissingPinch_CanBeRepeatedAndReported()
    {
        var earbuds = new Earbuds { PinchesRight = false };
        var pinch = earbuds.Item("Pinch");
        earbuds.Answers[pinch] = SelfDiagnosisAnswer.NotDetected;

        var run = earbuds.ViewModel.RetryAsync(pinch);
        await earbuds.Advance(1); // Left earbud is confirmed
        await earbuds.Advance(10); // Nothing arrives for the right one
        pinch.Prompt!.Answers.Should().HaveCount(2);
        pinch.Prompt.Title.Should().Be("No signal from the right earbud");
        pinch.Prompt.Answers[0].Command.Execute(null);
        earbuds.Sent.Count(x => x.Payload is [0x00, 0x03, 0x01, 0x00]).Should().Be(2);
        await earbuds.PlayUntilFinished(run);

        pinch.State.Should().Be(SelfDiagnosisState.Failed);
        pinch.Description.Should().Be("Left: Pass, Right: Fail");
        earbuds.ViewModel.CanRetryFailed.Should().BeTrue();
    }

    [Test]
    public async Task Speaker_IsStoppedWhenTheUserAnswersEarly()
    {
        var earbuds = new Earbuds { IsSilent = true };
        var speaker = earbuds.Item("Speaker");

        var run = earbuds.ViewModel.RetryAsync(speaker);
        speaker.Prompt!.Answers[0].Command.Execute(null);
        speaker.Prompt!.Answers[1].Command.Execute(null);
        await run;

        speaker.Description.Should().Be("Left: Pass, Right: Fail");
        earbuds.Sent.Select(x => Convert.ToHexString(x.Payload)).Should()
            .Equal("00040101", "02040101", "00040100", "02040100");
    }

    [Test]
    public async Task ClosingTheDialog_StopsTheSound()
    {
        var earbuds = new Earbuds { IsSilent = true };

        var run = earbuds.ViewModel.RetryAsync(earbuds.Item("Speaker"));
        earbuds.ViewModel.Close();
        await run;

        earbuds.Sent[^1].Payload.Should().Equal(0x02, 0x04, 0x01, 0x01);
    }

    [TestCase(0, SelfDiagnosisState.Passed)]
    [TestCase(2, SelfDiagnosisState.Failed)]
    [TestCase(3, SelfDiagnosisState.Failed)]
    [TestCase(6, SelfDiagnosisState.Failed)]
    public async Task Charging_UsesTheVerdictOfTheEarbuds(byte result, SelfDiagnosisState state)
    {
        var earbuds = new Earbuds { ChargingResult = result };
        var charging = earbuds.Item("Wired charging");

        await earbuds.PlayUntilFinished(earbuds.ViewModel.RetryAsync(charging));

        charging.State.Should().Be(state);
    }

    [Test]
    public async Task Skip_OnlyAffectsTheCurrentItem()
    {
        var earbuds = new Earbuds();
        var run = earbuds.ViewModel.RunAllAsync();
        await earbuds.Advance(1);
        earbuds.ViewModel.CurrentItem.Should().Be(earbuds.Item("Ear tip fit"), "the worn earbuds confirm everything before");
        earbuds.Sent.Should().NotContain(x => x.Id == MsgIds.CHECK_THE_FIT_OF_EARBUDS, "the earbuds have to sit well first");
        earbuds.Item("Ear tip fit").Prompt!.Answers.Single().Command.Execute(null);

        earbuds.ViewModel.Skip();
        earbuds.Item("Ear tip fit").State.Should().Be(SelfDiagnosisState.Skipped);
        earbuds.Sent[^2].Payload.Should().Equal([0], "the fit test has to be stopped");
        earbuds.ViewModel.CurrentItem.Should().Be(earbuds.Item("Pinch"));

        await earbuds.PlayUntilFinished(run);
        earbuds.ViewModel.Items.Count(x => x.State == SelfDiagnosisState.Passed).Should().Be(9);
        earbuds.ViewModel.Header.Should().Be("Completed checks are fine");
    }

    [Test]
    public async Task Disconnect_SkipsTheRest_AndKeepsFinishedResults()
    {
        var earbuds = new Earbuds();
        var run = earbuds.ViewModel.RunAllAsync();
        await earbuds.Advance(1);

        earbuds.IsConnected = false;
        earbuds.ViewModel.OnDisconnected();
        await run;

        earbuds.ViewModel.IsRunning.Should().BeFalse();
        earbuds.ViewModel.Items.Take(5).Should().OnlyContain(x => x.State == SelfDiagnosisState.Passed);
        earbuds.ViewModel.Items.Skip(5).Should().OnlyContain(x =>
            x.State == SelfDiagnosisState.Skipped && x.Description.Contains("disconnected") && x.CanRetry);
    }

    [Test]
    public async Task Sensors_NameEveryFailedPart()
    {
        // Left proximity and right hall sensor
        var earbuds = new Earbuds(Models.Buds2) { SelfTestResult = 1 << 13 | 1 << 24 };

        await earbuds.PlayUntilFinished(earbuds.ViewModel.RetryAsync(earbuds.Item("Sensors")));

        earbuds.Item("Sensors").State.Should().Be(SelfDiagnosisState.Failed);
        earbuds.Item("Sensors").Description.Should().Be("Fail: Proximity measurement (Left), Hall measurement (Right)");
    }

    [Test]
    public async Task BatteryWithoutKnownLimit_OnlyShowsTheCycles()
    {
        var earbuds = new Earbuds(Models.BudsPro) { RightCycles = 900 };

        await earbuds.PlayUntilFinished(earbuds.ViewModel.RetryAsync(earbuds.Item("Battery health")));

        earbuds.Item("Battery health").State.Should().Be(SelfDiagnosisState.Passed);
        earbuds.Item("Battery health").Description.Should().Be("Left: 128 cycles, Right: 900 cycles");
    }

    [Test]
    public async Task TouchTestOfOlderModels_IsAlwaysStopped()
    {
        // Buds Core block all touches until the right side has been stopped
        var earbuds = new Earbuds(Models.BudsCore) { IsSilent = true };

        var run = earbuds.ViewModel.RetryAsync(earbuds.Item("Touch"));
        earbuds.ViewModel.Close();
        await run;

        earbuds.Sent.Select(x => x.Id).Should().Equal(MsgIds.SD_TOUCH_START, MsgIds.SD_TOUCH_STOP, MsgIds.SD_TOUCH_STOP);
        earbuds.Sent[^1].Payload.Should().Equal(0);
    }

    [Test]
    public async Task RingingSpeakerTest_WaitsUntilTheEarbudsAreTakenOut_AndStops()
    {
        var earbuds = new Earbuds(Models.Buds2);
        var speaker = earbuds.Item("Speaker");
        earbuds.SendStatus();

        var run = earbuds.ViewModel.RetryAsync(speaker);
        await earbuds.Advance(5);
        earbuds.Sent.Should().BeEmpty("the sound is too loud for the ears");

        earbuds.IsLeftWorn = earbuds.IsRightWorn = false;
        earbuds.SendStatus();
        earbuds.Sent.Should().BeEmpty();
        speaker.Prompt!.Answers.Single().Command.Execute(null);
        speaker.Prompt!.Answers[0].Command.Execute(null);
        speaker.Prompt!.Answers[1].Command.Execute(null);
        await run;

        speaker.Description.Should().Be("Left: Pass, Right: Fail");
        earbuds.Sent.Select(x => (x.Id, Convert.ToHexString(x.Payload))).Should().Equal(
            (MsgIds.FIND_MY_EARBUDS_START, ""),
            (MsgIds.MUTE_EARBUD, "0001"),
            (MsgIds.MUTE_EARBUD, "0100"),
            (MsgIds.MUTE_EARBUD, "0000"),
            (MsgIds.FIND_MY_EARBUDS_STOP, ""));
    }

    [Test]
    public async Task SingleEarbud_IsReportedAsDisconnected()
    {
        var earbuds = new Earbuds { HasRight = false };

        await earbuds.PlayUntilFinished(earbuds.ViewModel.RetryAsync(earbuds.Item("Speaker")));

        earbuds.Item("Speaker").State.Should().Be(SelfDiagnosisState.Failed);
        earbuds.Item("Speaker").Description.Should().Be("Left: Pass, Right: Disconnected");
        earbuds.Sent.Should().NotContain(x => x.Payload.Length == 4 && x.Payload[3] == 0);
    }

    private static SppMessage Message(MsgIds id, byte[] payload, Models model = Models.Buds4Pro) =>
        new(id, MsgTypes.Response, payload, model);

    private static SppMessage Cycles(int left, int right, Models model = Models.Buds4Pro)
    {
        var payload = new byte[16];
        if (model == Models.BudsCore)
        {
            BinaryPrimitives.WriteInt64LittleEndian(payload, left * 10000L);
            BinaryPrimitives.WriteInt64LittleEndian(payload.AsSpan(8), right * 10000L);
        }
        else
        {
            BinaryPrimitives.WriteInt64BigEndian(payload, left * 10000L);
            BinaryPrimitives.WriteInt64BigEndian(payload.AsSpan(8), right * 10000L);
        }
        return Message(MsgIds.SOC_BATTERY_CYCLE, payload, model);
    }

    /// <summary>
    /// Answers requests like the firmware does and presses the buttons of the dialog
    /// </summary>
    private class Earbuds
    {
        private readonly ManualTimeProvider _time = new();
        private readonly Models _model;

        public Earbuds(Models model = Models.Buds4Pro, TemperatureUnits unit = TemperatureUnits.Celsius)
        {
            _model = model;
            // Healthy Buds3 and later don't fill in most values
            SelfTestResult = DeviceSpecHelper.FindByModel(model)!.Supports(Features.SelfDiagnosis) ? 0x7FE004 : 0;
            ViewModel = new SelfDiagnosisDialogViewModel(DeviceSpecHelper.FindByModel(model)!, null, OnSent, () => IsConnected, _time)
            {
                TemperatureUnit = unit
            };
        }

        public SelfDiagnosisDialogViewModel ViewModel { get; }
        public List<SppMessage> Sent { get; } = [];
        public Dictionary<SelfDiagnosisItemViewModel, SelfDiagnosisAnswer> Answers { get; } = [];

        public bool IsConnected { get; set; } = true;
        public bool IsSilent { get; init; }
        public bool IsFrozen { get; set; }
        public bool HasRight { get; init; } = true;
        public bool IsLeftWorn { get; set; } = true;
        public bool IsRightWorn { get; set; } = true;
        public int SelfTestResult { get; init; }
        public bool IsRightLoose { get; init; }
        public bool PinchesRight { get; init; } = true;
        public bool SendsPartialData { get; init; }
        public int RightCycles { get; init; } = 131;
        public double LeftTemperature { get; init; } = 27.4;
        public double RightTemperature { get; init; } = 27.1;
        public byte ChargingResult { get; init; }

        public SelfDiagnosisItemViewModel Item(string title) => ViewModel.Items.Single(x => x.Title == title);

        public async Task Advance(int seconds)
        {
            for (var i = 0; i < seconds * 10; i++)
            {
                _time.Advance(TimeSpan.FromMilliseconds(100));
                await Task.Yield();
            }
        }

        public async Task PlayUntilFinished(Task run)
        {
            for (var i = 0; i < 200 && !run.IsCompleted; i++)
            {
                await Advance(1);
                if (ViewModel.CurrentItem is { Title: "Speaker", Prompt.Answers.Count: 0 })
                {
                    IsLeftWorn = IsRightWorn = false;
                    SendStatus();
                }
                if (ViewModel.CurrentItem is not { Prompt: { Answers.Count: > 0 } prompt } item)
                    continue;

                var answer = Answers.TryGetValue(item, out var custom) ? custom : SelfDiagnosisAnswer.Yes;
                var button = answer == SelfDiagnosisAnswer.NotDetected ? prompt.Answers[^1] : prompt.Answers[0];
                button.Command.Execute(null);
            }
            run.IsCompleted.Should().BeTrue();
            await run;
        }

        private void Receive(BaseMessageDecoder decoder) => ViewModel.OnMessageDecoded(decoder);

        public void SendStatus()
        {
            var left = IsLeftWorn ? PlacementStates.Wearing : PlacementStates.Idle;
            var right = !HasRight ? PlacementStates.Disconnected : IsRightWorn ? PlacementStates.Wearing : PlacementStates.Idle;
            Receive(new StatusUpdateDecoder(Message(MsgIds.STATUS_UPDATED,
                [1, 80, (byte)(HasRight ? 80 : 0), 1, 1, (byte)((int)left << 4 | (int)right), 50, 0, 0])));
        }

        private Task OnSent(SppMessage message)
        {
            Sent.Add(message);
            if (IsFrozen)
                return Task.CompletedTask;

            SendStatus();
            if (IsSilent)
                return Task.CompletedTask;

            switch (message.Id)
            {
                case MsgIds.SOC_BATTERY_CYCLE:
                    Receive(new SocBatteryCycleDecoder(Cycles(128, RightCycles, _model)));
                    break;
                case MsgIds.DEBUG_GET_ALL_DATA:
                    if (SendsPartialData)
                        Receive(new DebugGetAllDataDecoder(AllData(LeftTemperature, 0)));
                    Receive(new DebugGetAllDataDecoder(AllData(LeftTemperature, RightTemperature)));
                    break;
                case MsgIds.SELF_TEST:
                    Receive(new SelfTestDecoder(Message(MsgIds.SELF_TEST, BitConverter.GetBytes(SelfTestResult))));
                    break;
                case MsgIds.CHECK_THE_FIT_OF_EARBUDS when message.Payload is [1] && ViewModel.CurrentItem is { } item:
                    _ = Later(3, () => item == ViewModel.CurrentItem, () => Receive(new FitTestDecoder(Message(MsgIds.CHECK_THE_FIT_OF_EARBUDS_RESULT, [1, (byte)(IsRightLoose ? 0 : 1)]))));
                    break;
                case MsgIds.SELF_DIAGNOSTICS:
                    Answer(message.Payload);
                    break;
                case MsgIds.SD_TOUCH_START:
                    Receive(new SelfDiagnosticsTouchDecoder(Message(MsgIds.TOUCH_ON_BUDS, [message.Payload[0], 0xFE, 0], _model)));
                    break;
                case MsgIds.SD_SPEAKER_START:
                    Receive(new SelfDiagnosticsSpeakerDecoder(Message(MsgIds.SD_SPEAKER_RES, message.Payload, _model)));
                    break;
                case MsgIds.SD_CABLE_CHARGING:
                    Receive(new SelfDiagnosticsWiredChargingDecoder(Message(MsgIds.SD_CABLE_CHARGING, [ChargingResult], _model)));
                    break;
                case MsgIds.SD_WIRELESS_CHARGING:
                    Receive(new SelfDiagnosticsWirelessChargingDecoder(Message(MsgIds.SD_WIRELESS_CHARGING, [ChargingResult], _model)));
                    break;
            }
            return Task.CompletedTask;
        }

        private void Answer(byte[] request)
        {
            var side = request[3];
            switch ((SelfDiagnosticsCommands)BitConverter.ToUInt16(request))
            {
                case SelfDiagnosticsCommands.PinchStart when side == 1 || PinchesRight:
                    Receive(new SelfDiagnosticsDecoder(Message(MsgIds.SELF_DIAGNOSTICS, [0x01, 0x03, 1, side])));
                    break;
                case SelfDiagnosticsCommands.TouchStart:
                    Receive(new SelfDiagnosticsDecoder(Message(MsgIds.SELF_DIAGNOSTICS, [0x06, 0x03, 1, side])));
                    break;
                case SelfDiagnosticsCommands.SpeakerStart:
                    Receive(new SelfDiagnosticsDecoder(Message(MsgIds.SELF_DIAGNOSTICS, [0x01, 0x04, 1, side])));
                    break;
                case SelfDiagnosticsCommands.WiredCharging or SelfDiagnosticsCommands.WirelessCharging:
                    Receive(new SelfDiagnosticsDecoder(Message(MsgIds.SELF_DIAGNOSTICS, [request[0], request[1], 1, ChargingResult])));
                    break;
            }
        }

        private async Task Later(int seconds, Func<bool> isValid, Action action)
        {
            await Task.Delay(TimeSpan.FromSeconds(seconds), _time);
            if (isValid())
                action();
        }

        private static SppMessage AllData(double left, double right)
        {
            var payload = new byte[125];
            BinaryPrimitives.WriteInt16LittleEndian(payload.AsSpan(55), (short)Math.Round(left * 10));
            BinaryPrimitives.WriteInt16LittleEndian(payload.AsSpan(57), (short)Math.Round(right * 10));
            return Message(MsgIds.DEBUG_GET_ALL_DATA, payload);
        }
    }

    private class ManualTimeProvider : TimeProvider
    {
        private readonly List<ManualTimer> _timers = [];
        private DateTimeOffset _now = DateTimeOffset.UnixEpoch;

        public override DateTimeOffset GetUtcNow() => _now;

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = new ManualTimer(this, () => callback(state));
            timer.Change(dueTime, period);
            _timers.Add(timer);
            return timer;
        }

        public void Advance(TimeSpan time)
        {
            _now += time;
            foreach (var timer in _timers.ToArray().Where(x => x.Due <= _now))
            {
                timer.Due = null;
                timer.Callback();
            }
        }

        private class ManualTimer(ManualTimeProvider owner, Action callback) : ITimer
        {
            public Action Callback { get; } = callback;
            public DateTimeOffset? Due { get; set; }

            public bool Change(TimeSpan dueTime, TimeSpan period)
            {
                Due = dueTime == Timeout.InfiniteTimeSpan ? null : owner._now + dueTime;
                return true;
            }

            public void Dispose() => owner._timers.Remove(this);

            public ValueTask DisposeAsync()
            {
                Dispose();
                return ValueTask.CompletedTask;
            }
        }
    }
}
