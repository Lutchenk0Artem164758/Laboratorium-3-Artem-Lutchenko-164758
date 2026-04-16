using System.Text.Json.Serialization;
using System.Xml.Serialization;

namespace OrderFlow.ConsoleApp.Models;

public class Product
{
    [XmlAttribute("id")]
    public int Id { get; set; }

    [JsonPropertyName("productName")]
    [XmlElement("productName")]
    public string Name { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public decimal UnitPrice { get; set; }

    public int UnitsInStock { get; set; }

    public override string ToString() => $"{Name} ({Category}) - {UnitPrice:C}";
}
