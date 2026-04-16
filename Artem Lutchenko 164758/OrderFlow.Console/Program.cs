using System.Diagnostics;
using OrderFlow.ConsoleApp.Data;
using OrderFlow.ConsoleApp.Models;
using OrderFlow.ConsoleApp.Persistence;
using OrderFlow.ConsoleApp.Services;
using OrderFlow.ConsoleApp.Watchers;

Console.OutputEncoding = System.Text.Encoding.UTF8;

List<Order> orders = SampleData.Orders;
List<Customer> customers = SampleData.Customers;

OrderValidator validator = new();
OrderProcessor processor = new(orders);
OrderStatistics statistics = new();
ExternalServiceSimulator externalService = new();
OrderPipeline pipeline = new(validator, externalService, statistics);
OrderRepository repository = new();
XmlReportBuilder reportBuilder = new();

RegisterSubscribers(pipeline);

Console.WriteLine("ORDERFLOW - advanced programming labs 1-3\n");

RunLab1Demo(orders, customers, validator, processor);
await RunLab2Demo(pipeline, statistics);
await RunLab3Demo(repository, reportBuilder, pipeline);

Console.WriteLine("\nDemo finished.");

static void RunLab1Demo(List<Order> orders, List<Customer> customers, OrderValidator validator, OrderProcessor processor)
{
    Console.WriteLine("=== LAB 1: model, delegates and LINQ ===");

    Order validOrder = orders.First();
    Order invalidOrder = SampleData.CreateInvalidOrder();

    PrintValidation("Valid order", validator.ValidateAll(validOrder));
    PrintValidation("Invalid order", validator.ValidateAll(invalidOrder));

    Predicate<Order> vipOrders = order => order.Customer.IsVip;
    Predicate<Order> highValueOrders = order => order.TotalAmount > 1_000m;
    Predicate<Order> newOrders = order => order.Status == OrderStatus.New;

    Action<Order> printOrder = order => Console.WriteLine($"  {order}");
    Action<Order> markAsProcessing = order => order.Status = OrderStatus.Processing;

    Console.WriteLine("\nVIP orders:");
    processor.ForEachOrder(processor.FilterOrders(vipOrders), printOrder);

    Console.WriteLine("\nNew orders marked as processing:");
    List<Order> newOrdersList = processor.FilterOrders(newOrders).ToList();
    processor.ForEachOrder(newOrdersList, markAsProcessing);
    processor.ForEachOrder(newOrdersList, printOrder);

    Console.WriteLine("\nAnonymous projection with Func<Order, T>:");
    var projection = processor.ProjectOrders(orders, order => new
    {
        order.Id,
        Customer = order.Customer.Name,
        order.Status,
        Total = order.TotalAmount
    });
    foreach (var row in projection)
    {
        Console.WriteLine($"  {row}");
    }

    Console.WriteLine("\nAggregators:");
    Console.WriteLine($"  Sum: {processor.AggregateOrders(rows => rows.Sum(order => order.TotalAmount)):C}");
    Console.WriteLine($"  Average: {processor.AggregateOrders(rows => rows.Average(order => order.TotalAmount)):C}");
    Console.WriteLine($"  Max: {processor.AggregateOrders(rows => rows.Max(order => order.TotalAmount)):C}");

    Console.WriteLine("\nFlow: filter -> sort -> top N -> action");
    IEnumerable<Order> topOrders = processor.TopOrders(highValueOrders, order => order.TotalAmount, 3);
    processor.ForEachOrder(topOrders, printOrder);

    LinqReports.PrintAll(orders, customers);
}

static async Task RunLab2Demo(OrderPipeline pipeline, OrderStatistics statistics)
{
    Console.WriteLine("\n=== LAB 2: events, async and thread safety ===");

    List<Order> syncOrders = PrepareOrdersForProcessing(SampleData.Orders.Take(3), 200);
    foreach (Order order in syncOrders)
    {
        pipeline.ProcessOrder(order);
    }

    List<Order> sequentialOrders = PrepareOrdersForProcessing(SampleData.Orders.Take(3), 300);
    Stopwatch sequential = Stopwatch.StartNew();
    foreach (Order order in sequentialOrders)
    {
        await pipeline.ProcessOrderAsync(order);
    }
    sequential.Stop();

    List<Order> parallelOrders = PrepareOrdersForProcessing(SampleData.Orders, 400);
    Stopwatch parallel = Stopwatch.StartNew();
    await pipeline.ProcessMultipleOrdersAsync(parallelOrders);
    parallel.Stop();

    Console.WriteLine($"Sequential time: {sequential.ElapsedMilliseconds} ms");
    Console.WriteLine($"Parallel time with SemaphoreSlim(max 3): {parallel.ElapsedMilliseconds} ms");

    Console.WriteLine("\nUnsafe statistics demo:");
    for (int i = 1; i <= 3; i++)
    {
        var unsafeStats = OrderStatistics.CalculateUnsafeDemo(SampleData.Orders);
        Console.WriteLine($"  Run {i}: processed={unsafeStats.TotalProcessed}, revenue={unsafeStats.TotalRevenue:C}");
    }

    Console.WriteLine("\nSafe statistics demo:");
    OrderStatistics safeStats = OrderStatistics.CalculateSafeDemo(SampleData.Orders);
    safeStats.PrintSummary();

    Console.WriteLine("\nPipeline statistics collected from events and async processing:");
    statistics.PrintSummary();
}

static async Task RunLab3Demo(OrderRepository repository, XmlReportBuilder reportBuilder, OrderPipeline pipeline)
{
    Console.WriteLine("\n=== LAB 3: persistence and file monitoring ===");

    string dataDirectory = Path.Combine(AppContext.BaseDirectory, "data");
    string inboxDirectory = Path.Combine(AppContext.BaseDirectory, "inbox");
    string jsonPath = Path.Combine(dataDirectory, "orders.json");
    string xmlPath = Path.Combine(dataDirectory, "orders.xml");
    string reportPath = Path.Combine(dataDirectory, "report.xml");

    List<Order> sourceOrders = SampleData.Orders;
    await repository.SaveToJsonAsync(sourceOrders, jsonPath);
    await repository.SaveToXmlAsync(sourceOrders, xmlPath);

    List<Order> jsonOrders = await repository.LoadFromJsonAsync(jsonPath);
    List<Order> xmlOrders = await repository.LoadFromXmlAsync(xmlPath);

    Console.WriteLine($"JSON round-trip: {jsonOrders.Count} orders, total {jsonOrders.Sum(order => order.TotalAmount):C}");
    Console.WriteLine($"XML round-trip: {xmlOrders.Count} orders, total {xmlOrders.Sum(order => order.TotalAmount):C}");

    var report = reportBuilder.BuildReport(sourceOrders);
    await reportBuilder.SaveReportAsync(report, reportPath);

    IEnumerable<int> highValueOrderIds = await reportBuilder.FindHighValueOrderIdsAsync(reportPath, 1_000m);
    Console.WriteLine($"High value orders from XML report: {string.Join(", ", highValueOrderIds)}");

    using InboxWatcher watcher = new(inboxDirectory, pipeline, repository);
    watcher.Start();

    List<Order> importedOrders = PrepareOrdersForProcessing(SampleData.Orders.Take(3), 800);
    string importPath = Path.Combine(inboxDirectory, $"orders-import-{DateTime.Now:yyyyMMddHHmmssfff}.json");

    await repository.SaveToJsonAsync(importedOrders, importPath);
    Console.WriteLine($"Demo import file created: {importPath}");
    await Task.Delay(4_000);
}

static void RegisterSubscribers(OrderPipeline pipeline)
{
    pipeline.StatusChanged += (_, args) =>
        Console.WriteLine($"[logger] Order #{args.Order.Id}: {args.OldStatus} -> {args.NewStatus} at {args.Timestamp:T}");

    pipeline.StatusChanged += (_, args) =>
    {
        if (args.NewStatus == OrderStatus.Completed)
        {
            Console.WriteLine($"[email] Confirmation sent to {args.Order.Customer.Name}.");
        }
    };

    pipeline.ValidationCompleted += (_, args) =>
    {
        string result = args.IsValid ? "valid" : $"invalid: {string.Join("; ", args.Errors)}";
        Console.WriteLine($"[audit] Validation for order #{args.Order.Id}: {result}");
    };
}

static List<Order> PrepareOrdersForProcessing(IEnumerable<Order> orders, int idOffset)
{
    List<Order> clones = SampleData.CloneOrders(orders);

    foreach (Order order in clones)
    {
        order.Id += idOffset;
        order.Status = OrderStatus.New;
        order.CreatedAt = DateTime.Now.AddMinutes(-order.Id);
    }

    return clones;
}

static void PrintValidation(string title, ValidationResult result)
{
    Console.WriteLine($"\n{title}: {(result.IsValid ? "OK" : "FAILED")}");

    foreach (string error in result.Errors)
    {
        Console.WriteLine($"  - {error}");
    }
}
