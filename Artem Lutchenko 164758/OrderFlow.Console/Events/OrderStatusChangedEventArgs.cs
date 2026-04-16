using OrderFlow.ConsoleApp.Models;

namespace OrderFlow.ConsoleApp.Events;

public sealed class OrderStatusChangedEventArgs : EventArgs
{
    public required Order Order { get; init; }

    public required OrderStatus OldStatus { get; init; }

    public required OrderStatus NewStatus { get; init; }

    public DateTime Timestamp { get; init; } = DateTime.Now;
}
