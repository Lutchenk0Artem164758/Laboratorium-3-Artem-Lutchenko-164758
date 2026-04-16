using System.Globalization;
using System.Xml.Linq;
using OrderFlow.ConsoleApp.Models;

namespace OrderFlow.ConsoleApp.Persistence;

public class XmlReportBuilder
{
    public XDocument BuildReport(IEnumerable<Order> orders)
    {
        List<Order> orderList = orders.ToList();

        XElement byStatus = new(
            "byStatus",
            orderList
                .GroupBy(order => order.Status)
                .OrderBy(group => group.Key)
                .Select(group => new XElement(
                    "status",
                    new XAttribute("name", group.Key),
                    new XAttribute("count", group.Count()),
                    new XAttribute("revenue", Money(group.Sum(order => order.TotalAmount))))));

        XElement byCustomer = new(
            "byCustomer",
            orderList
                .GroupBy(order => new { order.Customer.Id, order.Customer.Name, order.Customer.IsVip })
                .OrderBy(group => group.Key.Name)
                .Select(group => new XElement(
                    "customer",
                    new XAttribute("id", group.Key.Id),
                    new XAttribute("name", group.Key.Name),
                    new XAttribute("isVip", group.Key.IsVip),
                    new XElement("orderCount", group.Count()),
                    new XElement("totalSpent", Money(group.Sum(order => order.TotalAmount))),
                    new XElement(
                        "orders",
                        group.OrderBy(order => order.Id).Select(order => new XElement(
                            "orderRef",
                            new XAttribute("id", order.Id),
                            new XAttribute("total", Money(order.TotalAmount))))))));

        return new XDocument(
            new XElement(
                "report",
                new XAttribute("generated", DateTime.Now.ToString("s", CultureInfo.InvariantCulture)),
                new XElement(
                    "summary",
                    new XAttribute("totalOrders", orderList.Count),
                    new XAttribute("totalRevenue", Money(orderList.Sum(order => order.TotalAmount)))),
                byStatus,
                byCustomer));
    }

    public async Task SaveReportAsync(XDocument report, string path)
    {
        string? directory = Path.GetDirectoryName(path);

        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await using FileStream stream = new(path, FileMode.Create, FileAccess.Write, FileShare.None);
        await report.SaveAsync(stream, SaveOptions.None, CancellationToken.None);
    }

    public async Task<IEnumerable<int>> FindHighValueOrderIdsAsync(string reportPath, decimal threshold)
    {
        await using FileStream stream = new(reportPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        XDocument report = await XDocument.LoadAsync(stream, LoadOptions.None, CancellationToken.None);

        return report
            .Descendants("orderRef")
            .Where(element => decimal.Parse(element.Attribute("total")?.Value ?? "0", CultureInfo.InvariantCulture) > threshold)
            .Select(element => int.Parse(element.Attribute("id")?.Value ?? "0", CultureInfo.InvariantCulture))
            .ToList();
    }

    private static string Money(decimal value)
    {
        return value.ToString("0.00", CultureInfo.InvariantCulture);
    }
}
