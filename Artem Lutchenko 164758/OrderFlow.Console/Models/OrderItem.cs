using System.Text.Json.Serialization;
using System.Xml.Serialization;

namespace OrderFlow.ConsoleApp.Models;

public class OrderItem
{
    public int ProductId { get; set; }

    public Product Product { get; set; } = new();

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    [JsonIgnore]
    [XmlIgnore]
    public decimal TotalPrice => UnitPrice * Quantity;

    public override string ToString() => $"{Product.Name} x {Quantity} = {TotalPrice:C}";
}
