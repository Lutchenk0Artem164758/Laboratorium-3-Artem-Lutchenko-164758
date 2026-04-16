using OrderFlow.ConsoleApp.Models;

namespace OrderFlow.ConsoleApp.Events;

public sealed class OrderValidationEventArgs : EventArgs
{
    public required Order Order { get; init; }

    public required bool IsValid { get; init; }

    public IReadOnlyList<string> Errors { get; init; } = [];
}
