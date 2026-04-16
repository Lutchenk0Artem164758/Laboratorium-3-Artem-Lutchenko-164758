using OrderFlow.ConsoleApp.Models;

namespace OrderFlow.ConsoleApp.Services;

public static class LinqReports
{
    public static void PrintAll(IEnumerable<Order> orders, IEnumerable<Customer> customers)
    {
        List<Order> orderList = orders.ToList();
        List<Customer> customerList = customers.ToList();

        Console.WriteLine("\n--- LINQ reports ---");

        // Method syntax: simple Join + GroupBy chain gives compact city revenue summary.
        var ordersByCityMethod = orderList
            .Join(customerList, order => order.CustomerId, customer => customer.Id, (order, customer) => new { order, customer })
            .GroupBy(row => row.customer.City)
            .Select(group => new { City = group.Key, Count = group.Count(), Revenue = group.Sum(row => row.order.TotalAmount) });

        PrintRows("Orders grouped by customer city (method syntax)", ordersByCityMethod);

        // Query syntax: join reads close to SQL when combining orders and customers.
        var ordersByCityQuery =
            from order in orderList
            join customer in customerList on order.CustomerId equals customer.Id
            group order by customer.City
            into cityGroup
            select new { City = cityGroup.Key, Count = cityGroup.Count(), Revenue = cityGroup.Sum(order => order.TotalAmount) };

        PrintRows("Orders grouped by customer city (query syntax)", ordersByCityQuery);

        // Method syntax: SelectMany clearly flattens Order -> Items -> Product rows.
        var productsFromOrders = orderList
            .SelectMany(order => order.Items, (order, item) => new
            {
                OrderId = order.Id,
                Product = item.Product.Name,
                item.Product.Category,
                item.Quantity,
                item.TotalPrice
            })
            .OrderBy(row => row.Category);

        PrintRows("Flattened order items with products (SelectMany)", productsFromOrders);

        // Query syntax: grouping customers by spending is readable with the group ... by clause.
        var topCustomers =
            from order in orderList
            group order by new { order.Customer.Id, order.Customer.Name }
            into customerGroup
            orderby customerGroup.Sum(order => order.TotalAmount) descending
            select new
            {
                Customer = customerGroup.Key.Name,
                Orders = customerGroup.Count(),
                Total = customerGroup.Sum(order => order.TotalAmount)
            };

        PrintRows("Top customers by revenue (query syntax)", topCustomers);

        // Method syntax: category average starts from flattened items and then aggregates.
        var averageByCategory = orderList
            .SelectMany(order => order.Items)
            .GroupBy(item => item.Product.Category)
            .Select(group => new
            {
                Category = group.Key,
                AverageLineValue = group.Average(item => item.TotalPrice)
            });

        PrintRows("Average order line value per category (method syntax)", averageByCategory);

        // Method syntax: GroupJoin expresses left join, keeping customers with no orders.
        var customersWithOrders = customerList
            .GroupJoin(
                orderList,
                customer => customer.Id,
                order => order.CustomerId,
                (customer, customerOrders) => new
                {
                    Customer = customer.Name,
                    Orders = customerOrders.Count(),
                    Total = customerOrders.Sum(order => order.TotalAmount)
                });

        PrintRows("Customers with optional orders (GroupJoin left join)", customersWithOrders);

        // Mixed syntax: query syntax creates per-customer rows, method syntax finds the favourite category.
        var favouriteCategoryReport =
            from customer in customerList
            join order in orderList on customer.Id equals order.CustomerId into customerOrders
            let items = customerOrders.SelectMany(order => order.Items)
            select new
            {
                Customer = customer.Name,
                FavouriteCategory = items
                    .GroupBy(item => item.Product.Category)
                    .OrderByDescending(group => group.Sum(item => item.Quantity))
                    .Select(group => group.Key)
                    .FirstOrDefault() ?? "none",
                TotalSpent = customerOrders.Sum(order => order.TotalAmount)
            };

        PrintRows("Favourite category per customer (mixed syntax)", favouriteCategoryReport);
    }

    private static void PrintRows<T>(string title, IEnumerable<T> rows)
    {
        Console.WriteLine($"\n{title}");

        foreach (T row in rows)
        {
            Console.WriteLine($"  {row}");
        }
    }
}
