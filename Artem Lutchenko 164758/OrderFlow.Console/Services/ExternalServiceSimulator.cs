using OrderFlow.ConsoleApp.Models;

namespace OrderFlow.ConsoleApp.Services;

public class ExternalServiceSimulator
{
    public async Task<bool> CheckInventoryAsync(Product product)
    {
        await Task.Delay(Random.Shared.Next(500, 1_501));
        return product.UnitsInStock > 0;
    }

    public async Task<bool> ValidatePaymentAsync(Order order)
    {
        await Task.Delay(Random.Shared.Next(1_000, 2_001));
        return order.TotalAmount > 0m && order.TotalAmount <= 10_000m;
    }

    public async Task<decimal> CalculateShippingAsync(Order order)
    {
        await Task.Delay(Random.Shared.Next(300, 801));
        return order.TotalAmount >= 2_000m ? 0m : 24.99m;
    }
}
