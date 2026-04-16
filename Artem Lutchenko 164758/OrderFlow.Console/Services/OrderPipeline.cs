using System.Diagnostics;
using OrderFlow.ConsoleApp.Events;
using OrderFlow.ConsoleApp.Models;

namespace OrderFlow.ConsoleApp.Services;

public class OrderPipeline
{
    private readonly ExternalServiceSimulator _externalService;
    private readonly OrderStatistics _statistics;
    private readonly OrderValidator _validator;
    private readonly SemaphoreSlim _orderSemaphore = new(3);

    public OrderPipeline(OrderValidator validator, ExternalServiceSimulator externalService, OrderStatistics statistics)
    {
        _validator = validator;
        _externalService = externalService;
        _statistics = statistics;
    }

    public event EventHandler<OrderStatusChangedEventArgs>? StatusChanged;

    public event EventHandler<OrderValidationEventArgs>? ValidationCompleted;

    public void ProcessOrder(Order order)
    {
        ValidationResult validation = _validator.ValidateAll(order);
        OnValidationCompleted(order, validation);

        if (!validation.IsValid)
        {
            _statistics.RecordError(order, validation.Errors);
            ChangeStatus(order, OrderStatus.Cancelled);
            return;
        }

        ChangeStatus(order, OrderStatus.Validated);
        ChangeStatus(order, OrderStatus.Processing);
        ChangeStatus(order, OrderStatus.Completed);
        _statistics.RecordProcessed(order);
    }

    public async Task ProcessOrderAsync(Order order)
    {
        Stopwatch stopwatch = Stopwatch.StartNew();

        ValidationResult validation = _validator.ValidateAll(order);
        OnValidationCompleted(order, validation);

        if (!validation.IsValid)
        {
            _statistics.RecordError(order, validation.Errors);
            ChangeStatus(order, OrderStatus.Cancelled);
            return;
        }

        ChangeStatus(order, OrderStatus.Validated);

        Task<bool[]> inventoryTask = Task.WhenAll(order.Items.Select(item => _externalService.CheckInventoryAsync(item.Product)));
        Task<bool> paymentTask = _externalService.ValidatePaymentAsync(order);
        Task<decimal> shippingTask = _externalService.CalculateShippingAsync(order);

        await Task.WhenAll(inventoryTask, paymentTask, shippingTask);

        if (inventoryTask.Result.Any(isAvailable => !isAvailable) || !paymentTask.Result)
        {
            _statistics.RecordError(order, ["External validation failed."]);
            ChangeStatus(order, OrderStatus.Cancelled);
            return;
        }

        ChangeStatus(order, OrderStatus.Processing);
        await Task.Delay(150);
        ChangeStatus(order, OrderStatus.Completed);
        _statistics.RecordProcessed(order);

        stopwatch.Stop();
        Console.WriteLine($"Order #{order.Id} processed async in {stopwatch.ElapsedMilliseconds} ms, shipping {shippingTask.Result:C}.");
    }

    public async Task ProcessMultipleOrdersAsync(List<Order> orders)
    {
        int completed = 0;

        IEnumerable<Task> tasks = orders.Select(async order =>
        {
            await _orderSemaphore.WaitAsync();

            try
            {
                await ProcessOrderAsync(order);
                int done = Interlocked.Increment(ref completed);
                Console.WriteLine($"Progress: processed {done}/{orders.Count} orders.");
            }
            finally
            {
                _orderSemaphore.Release();
            }
        });

        await Task.WhenAll(tasks);
    }

    private void ChangeStatus(Order order, OrderStatus newStatus)
    {
        if (order.Status == newStatus)
        {
            return;
        }

        OrderStatus oldStatus = order.Status;
        order.Status = newStatus;

        StatusChanged?.Invoke(this, new OrderStatusChangedEventArgs
        {
            Order = order,
            OldStatus = oldStatus,
            NewStatus = newStatus,
            Timestamp = DateTime.Now
        });
    }

    private void OnValidationCompleted(Order order, ValidationResult validation)
    {
        ValidationCompleted?.Invoke(this, new OrderValidationEventArgs
        {
            Order = order,
            IsValid = validation.IsValid,
            Errors = validation.Errors
        });
    }
}
