using System;
using System.Threading;
using System.Threading.Tasks;
using FluentIcons.Common;
using GalaxyBudsClient.Generated.I18N;

namespace GalaxyBudsClient.Interface.ViewModels.Dialogs;

public enum SelfDiagnosisState
{
    Waiting,
    Running,
    Passed,
    Failed,
    Skipped
}

public record SelfDiagnosisResult(SelfDiagnosisState State, string Description);

public partial class SelfDiagnosisItemViewModel : ViewModelBase
{
    public delegate Task<SelfDiagnosisResult> TestDelegate(SelfDiagnosisItemViewModel item, CancellationToken cancel);

    [Reactive] private SelfDiagnosisState _state;
    [Reactive] private Symbol _icon = Symbol.Circle;
    [Reactive] private string _summary = string.Empty;
    [Reactive] private string _description = string.Empty;
    [Reactive] private bool _isBusy;
    [Reactive] private bool _isCompact = true;
    [Reactive] private bool _canRetry;
    [Reactive] private SelfDiagnosisPromptViewModel? _prompt;

    public string Title { get; }
    internal TestDelegate Test { get; }
    /// <summary>
    /// False if the result cannot change, no matter how often it is repeated
    /// </summary>
    internal bool IsRepeatable { get; init; } = true;

    public SelfDiagnosisItemViewModel(string title, TestDelegate test)
    {
        Title = title;
        Test = test;
    }

    internal void Begin()
    {
        State = SelfDiagnosisState.Running;
        Icon = Symbol.ChevronRight;
        Summary = Strings.SelfdiagChecking;
        IsBusy = true;
    }

    /// <summary>
    /// Shows the panel below the item and waits for the user instead of the earbuds
    /// </summary>
    internal SelfDiagnosisPromptViewModel OpenPrompt()
    {
        Summary = Strings.SelfdiagInProgress;
        IsBusy = false;
        return Prompt = new SelfDiagnosisPromptViewModel();
    }

    internal void Apply(SelfDiagnosisResult result)
    {
        Prompt = null;
        IsBusy = false;
        State = result.State;
        Description = result.Description;
        CanRetry = result.State == SelfDiagnosisState.Skipped ||
                   (result.State == SelfDiagnosisState.Failed && IsRepeatable);
        (Icon, Summary) = result.State switch
        {
            SelfDiagnosisState.Passed => (Symbol.Checkmark, Strings.SelftestPass),
            SelfDiagnosisState.Failed => (Symbol.Warning, Strings.SelftestFail),
            SelfDiagnosisState.Skipped => (Symbol.Subtract, Strings.SelfdiagSkipped),
            _ => (Symbol.Circle, string.Empty)
        };
    }
}
