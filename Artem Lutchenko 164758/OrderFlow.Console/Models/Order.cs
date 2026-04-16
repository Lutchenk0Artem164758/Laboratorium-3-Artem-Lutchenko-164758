using System.Text.Json.Serialization;
using System.Xml.Serialization;

namespace OrderFlow.ConsoleApp.Models;

public class Order
{
    [XmlAttribute("id")]
    public int Id { get; set; }

    public int CustomerId { get; set; }

    public Customer Customer { get; set; } = new();

    public DateTime CreatedAt { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.New;

    public List<OrderItem> Items { get; set; } = [];

    [JsonIgnore]
    [XmlIgnore]
    public decimal TotalAmount => Items.Sum(item => item.TotalPrice);

    public override string ToString()
    {
        return $"Order #{Id} | {Customer.Name} | {Status} | {TotalAmount:C}";
    }
}
