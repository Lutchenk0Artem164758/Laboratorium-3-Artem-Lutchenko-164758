using OrderFlow.ConsoleApp.Models;

namespace OrderFlow.ConsoleApp.Data;

public static class SampleData
{
    public static List<Product> Products { get; } =
    [
        new() { Id = 1, Name = "Laptop Lenovo ThinkBook", Category = "Electronics", UnitPrice = 3499.99m, UnitsInStock = 12 },
        new() { Id = 2, Name = "Office Chair Ergonomic", Category = "Office", UnitPrice = 799.00m, UnitsInStock = 7 },
        new() { Id = 3, Name = "Coffee Premium Beans", Category = "Food", UnitPrice = 59.90m, UnitsInStock = 120 },
        new() { Id = 4, Name = "USB-C Docking Station", Category = "Electronics", UnitPrice = 549.50m, UnitsInStock = 20 },
        new() { Id = 5, Name = "Notebook A5 Set", Category = "Stationery", UnitPrice = 24.99m, UnitsInStock = 80 },
        new() { Id = 6, Name = "Noise Cancelling Headphones", Category = "Electronics", UnitPrice = 899.99m, UnitsInStock = 5 }
    ];

    public static List<Customer> Customers { get; } =
    [
        new() { Id = 1, Name = "Jan Kowalski", City = "Warszawa", IsVip = true },
        new() { Id = 2, Name = "Anna Nowak", City = "Krakow", IsVip = false },
        new() { Id = 3, Name = "Piotr Zielinski", City = "Warszawa", IsVip = false },
        new() { Id = 4, Name = "Maria Wisniewska", City = "Gdansk", IsVip = true }
    ];

    public static List<Order> Orders => CreateOrders();

    public static Order CreateInvalidOrder()
    {
        return new Order
        {
            Id = 999,
            CustomerId = 2,
            Customer = Customers[1],
            CreatedAt = DateTime.Today.AddDays(3),
            Status = OrderStatus.Cancelled,
            Items =
            [
                new()
                {
                    ProductId = Products[0].Id,
                    Product = Products[0],
                    Quantity = -2,
                    UnitPrice = Products[0].UnitPrice
                }
            ]
        };
    }

    public static List<Order> CloneOrders(IEnumerable<Order> orders)
    {
        return orders.Select(order => new Order
        {
            Id = order.Id,
            CustomerId = order.CustomerId,
            Customer = CloneCustomer(order.Customer),
            CreatedAt = order.CreatedAt,
            Status = order.Status,
            Items = order.Items.Select(item => new OrderItem
            {
                ProductId = item.ProductId,
                Product = CloneProduct(item.Product),
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice
            }).ToList()
        }).ToList();
    }

    private static List<Order> CreateOrders()
    {
        return
        [
            CreateOrder(101, 1, DateTime.Today.AddDays(-12), OrderStatus.Completed, (1, 1), (4, 2)),
            CreateOrder(102, 2, DateTime.Today.AddDays(-8), OrderStatus.New, (2, 1), (3, 5)),
            CreateOrder(103, 3, DateTime.Today.AddDays(-6), OrderStatus.Processing, (6, 1), (5, 10)),
            CreateOrder(104, 1, DateTime.Today.AddDays(-4), OrderStatus.Validated, (3, 20), (5, 15)),
            CreateOrder(105, 4, DateTime.Today.AddDays(-2), OrderStatus.Completed, (1, 2), (6, 2)),
            CreateOrder(106, 4, DateTime.Today.AddDays(-1), OrderStatus.New, (2, 3), (4, 1), (3, 12))
        ];
    }

    private static Order CreateOrder(int id, int customerId, DateTime createdAt, OrderStatus status, params (int productId, int quantity)[] lines)
    {
        Customer customer = Customers.Single(c => c.Id == customerId);

        return new Order
        {
            Id = id,
            CustomerId = customerId,
            Customer = CloneCustomer(customer),
            CreatedAt = createdAt,
            Status = status,
            Items = lines.Select(line =>
            {
                Product product = Products.Single(p => p.Id == line.productId);

                return new OrderItem
                {
                    ProductId = product.Id,
                    Product = CloneProduct(product),
                    Quantity = line.quantity,
                    UnitPrice = product.UnitPrice
                };
            }).ToList()
        };
    }

    private static Product CloneProduct(Product product)
    {
        return new Product
        {
            Id = product.Id,
            Name = product.Name,
            Category = product.Category,
            UnitPrice = product.UnitPrice,
            UnitsInStock = product.UnitsInStock
        };
    }

    private static Customer CloneCustomer(Customer customer)
    {
        return new Customer
        {
            Id = customer.Id,
            Name = customer.Name,
            City = customer.City,
            IsVip = customer.IsVip
        };
    }
}
