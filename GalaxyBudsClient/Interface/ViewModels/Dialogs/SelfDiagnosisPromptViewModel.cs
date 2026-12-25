using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using GalaxyBudsClient.Generated.I18N;
using GalaxyBudsClient.Model;
using GalaxyBudsClient.Model.Constants;

namespace GalaxyBudsClient.Interface.ViewModels.Dialogs;

public enum SelfDiagnosisAnswer
{
    NotDetected,
    TryAgain,
    Yes,
    No,
    PlayAgain,
    Ready,
    Start
}

public record SelfDiagnosisAnswerButton(string Text, bool IsPrimary, ICommand Command);

public partial class SelfDiagnosisSideViewModel : ViewModelBase
{
    [Reactive] private string _status = string.Empty;
    [Reactive] private bool _isActive;
    [Reactive] private bool _isDone;
    [Reactive] private bool _isDimmed;

    internal void Set(string status, bool active = false, bool done = false, bool dimmed = false)
    {
        Status = status;
        IsActive = active;
        IsDone = done;
        IsDimmed = dimmed;
    }
}

public partial class SelfDiagnosisPromptViewModel : ViewModelBase
{
    [Reactive] private string _title = string.Empty;
    [Reactive] private string _hint = string.Empty;
    [Reactive] private bool _hasTimer;
    [Reactive] private double _secondsLeft;
    [Reactive] private string _timer = string.Empty;
    [Reactive] private IReadOnlyList<SelfDiagnosisAnswerButton> _answers = [];

    public SelfDiagnosisSideViewModel Left { get; } = new();
    public SelfDiagnosisSideViewModel Right { get; } = new();

    internal SelfDiagnosisSideViewModel this[Devices side] => side == Devices.L ? Left : Right;

    internal void SetText(string title, string hint)
    {
        Title = title;
        Hint = hint;
    }

    internal async Task<SelfDiagnosisAnswer> AskAsync(CancellationToken cancel, params SelfDiagnosisAnswer[] answers)
    {
        var source = new TaskCompletionSource<SelfDiagnosisAnswer>();
        Answers = answers.Select(answer =>
        {
            var (text, isPrimary) = Describe(answer);
            return new SelfDiagnosisAnswerButton(text, isPrimary, new MiniCommand(_ => source.TrySetResult(answer)));
        }).ToArray();

        return await source.Task.WaitAsync(cancel);
    }

    internal async Task CountDownAsync(TimeSpan duration, TimeProvider time, CancellationToken cancel)
    {
        HasTimer = true;
        try
        {
            for (var left = (int)duration.TotalSeconds; left > 0; left--)
            {
                SecondsLeft = left;
                Timer = string.Format(Strings.SelfdiagSecondsLeft, left);
                await Task.Delay(TimeSpan.FromSeconds(1), time, cancel);
            }
        }
        catch (OperationCanceledException) {}
        finally
        {
            HasTimer = false;
        }
    }

    private static (string Text, bool IsPrimary) Describe(SelfDiagnosisAnswer answer) => answer switch
    {
        SelfDiagnosisAnswer.TryAgain => (Strings.SelfdiagTryAgain, true),
        SelfDiagnosisAnswer.Yes => (Strings.SelfdiagYes, true),
        SelfDiagnosisAnswer.No => (Strings.SelfdiagNo, false),
        SelfDiagnosisAnswer.PlayAgain => (Strings.SelfdiagPlayAgain, false),
        SelfDiagnosisAnswer.Ready => (Strings.SelfdiagReady, true),
        SelfDiagnosisAnswer.Start => (Strings.SelfdiagStart, true),
        _ => (Strings.SelfdiagNotDetectedButton, false)
    };
}
