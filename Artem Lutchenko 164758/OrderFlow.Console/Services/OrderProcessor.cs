using OrderFlow.ConsoleApp.Models;

namespace OrderFlow.ConsoleApp.Services;

public class OrderProcessor
{
    private readonly List<Order> _orders;

    public OrderProcessor(IEnumerable<Order> orders)
    {
        _orders = orders.ToList();
    }

    public IEnumerable<Order> FilterOrders(Predicate<Order> predicate)
    {
        return _orders.Where(order => predicate(order));
    }

    public void ForEachOrder(IEnumerable<Order> orders, Action<Order> action)
    {
        foreach (Order order in orders)
        {
            action(order);
        }
    }

    public IEnumerable<T> ProjectOrders<T>(IEnumerable<Order> orders, Func<Order, T> projector)
    {
        return orders.Select(projector);
    }

    public decimal AggregateOrders(Func<IEnumerable<Order>, decimal> aggregator)
    {
        return aggregator(_orders);
    }

    public IEnumerable<Order> TopOrders(Predicate<Order> predicate, Func<Order, decimal> sortKey, int top)
    {
        return _orders
            .Where(order => predicate(order))
            .OrderByDescending(sortKey)
            .Take(top);
    }
}
