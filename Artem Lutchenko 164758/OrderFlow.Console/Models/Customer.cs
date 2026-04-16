using System.Xml.Serialization;

namespace OrderFlow.ConsoleApp.Models;

public class Customer
{
    [XmlAttribute("id")]
    public int Id { get; set; }

    [XmlElement("fullName")]
    public string Name { get; set; } = string.Empty;

    public string City { get; set; } = string.Empty;

    public bool IsVip { get; set; }

    public override string ToString() => $"{Name} ({City}){(IsVip ? " VIP" : string.Empty)}";
}
