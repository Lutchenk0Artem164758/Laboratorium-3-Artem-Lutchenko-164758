using System.Collections.Concurrent;
using OrderFlow.ConsoleApp.Models;

namespace OrderFlow.ConsoleApp.Services;

public class OrderStatistics
{
    private readonly object _syncRoot = new();
    private decimal _totalRevenue;
    private int _totalProcessed;

    public int TotalProcessed => _totalProcessed;

    public decimal TotalRevenue
    {
        get
        {
            lock (_syncRoot)
            {
                return _totalRevenue;
            }
        }
    }

    public ConcurrentDictionary<OrderStatus, int> OrdersPerStatus { get; } = new();

    public List<string> ProcessingErrors { get; } = [];

    public void RecordProcessed(Order order)
    {
        Interlocked.Increment(ref _totalProcessed);

        lock (_syncRoot)
        {
            _totalRevenue += order.TotalAmount;
        }

        OrdersPerStatus.AddOrUpdate(order.Status, 1, (_, current) => current + 1);
    }

    public void RecordError(Order order, IEnumerable<string> errors)
    {
        lock (_syncRoot)
        {
            ProcessingErrors.Add($"Order #{order.Id}: {string.Join("; ", errors)}");
        }
    }

    public static (int TotalProcessed, decimal TotalRevenue) CalculateUnsafeDemo(IEnumerable<Order> orders)
    {
        int totalProcessed = 0;
        decimal totalRevenue = 0m;

        Parallel.ForEach(Enumerable.Range(0, 200), _ =>
        {
            foreach (Order order in orders)
            {
                totalProcessed++;
                totalRevenue += order.TotalAmount;
            }
        });

        return (totalProcessed, totalRevenue);
    }

    public static OrderStatistics CalculateSafeDemo(IEnumerable<Order> orders)
    {
        OrderStatistics statistics = new();

        Parallel.ForEach(Enumerable.Range(0, 200), _ =>
        {
            foreach (Order order in orders)
            {
                statistics.RecordProcessed(order);
            }
        });

        return statistics;
    }

    public void PrintSummary()
    {
        Console.WriteLine($"Processed: {TotalProcessed}, revenue: {TotalRevenue:C}");

        foreach (KeyValuePair<OrderStatus, int> status in OrdersPerStatus.OrderBy(pair => pair.Key))
        {
            Console.WriteLine($"  {status.Key}: {status.Value}");
        }

        foreach (string error in ProcessingErrors)
        {
            Console.WriteLine($"  Error: {error}");
        }
    }
}
