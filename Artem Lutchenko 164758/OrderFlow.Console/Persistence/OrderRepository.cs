using System.Text.Encodings.Web;
using System.Text.Json;
using System.Xml.Serialization;
using OrderFlow.ConsoleApp.Models;

namespace OrderFlow.ConsoleApp.Persistence;

public class OrderRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public async Task SaveToJsonAsync(IEnumerable<Order> orders, string path)
    {
        EnsureDirectory(path);

        await using FileStream stream = new(path, FileMode.Create, FileAccess.Write, FileShare.None);
        await JsonSerializer.SerializeAsync(stream, orders.ToList(), JsonOptions);
    }

    public async Task<List<Order>> LoadFromJsonAsync(string path)
    {
        if (!File.Exists(path))
        {
            return [];
        }

        await using FileStream stream = new(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        return await JsonSerializer.DeserializeAsync<List<Order>>(stream, JsonOptions) ?? [];
    }

    public async Task SaveToXmlAsync(IEnumerable<Order> orders, string path)
    {
        EnsureDirectory(path);

        XmlSerializer serializer = CreateXmlSerializer();

        await using FileStream stream = new(path, FileMode.Create, FileAccess.Write, FileShare.None);
        serializer.Serialize(stream, orders.ToList());
        await stream.FlushAsync();
    }

    public async Task<List<Order>> LoadFromXmlAsync(string path)
    {
        if (!File.Exists(path))
        {
            return [];
        }

        XmlSerializer serializer = CreateXmlSerializer();

        await using FileStream stream = new(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        return serializer.Deserialize(stream) as List<Order> ?? [];
    }

    private static XmlSerializer CreateXmlSerializer()
    {
        return new XmlSerializer(typeof(List<Order>), new XmlRootAttribute("orders"));
    }

    private static void EnsureDirectory(string path)
    {
        string? directory = Path.GetDirectoryName(path);

        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }
}
