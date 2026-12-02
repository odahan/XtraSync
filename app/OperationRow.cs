using CommunityToolkit.Mvvm.ComponentModel;

namespace XtraSync;

public enum OperationState { Pending, Done, AlreadyAbsent, Skipped, Failed }

/// <summary>Reports the final state of one planned operation as the run applies it.</summary>
public sealed record ActionOutcome(FileAction Action, OperationState State, string Detail);

/// <summary>One planned operation, updated while the run applies it.</summary>
public sealed partial class OperationRow : ObservableObject
{
    public OperationRow(FileAction action, ReviewAction planned)
    {
        Action = action;
        Kind = action.Kind;
        Direction = planned.Direction;
        RelativePath = planned.RelativePath;
        Size = planned.Size;
    }

    public FileAction Action { get; }
    public string Kind { get; }
    public string Direction { get; }
    public string RelativePath { get; }
    public string Size { get; }

    [ObservableProperty] private OperationState state = OperationState.Pending;
    private string detail = "";

    public string Label => State switch
    {
        OperationState.Done => Kind switch
        {
            "Create folder" => "Created",
            "Delete file" or "Delete folder" => "Deleted",
            _ => "Copied"
        },
        OperationState.AlreadyAbsent => "Already absent",
        OperationState.Skipped => "Skipped",
        OperationState.Failed => "Failed",
        _ => Kind
    };

    public string Tooltip => detail.Length == 0 ? $"{Kind} · {Direction}" : $"{Kind} · {Direction}\n{detail}";

    public void Apply(OperationState newState, string newDetail)
    {
        State = newState;
        detail = newDetail;
        OnPropertyChanged(nameof(Label));
        OnPropertyChanged(nameof(Tooltip));
    }
}
