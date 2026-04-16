using OrderFlow.ConsoleApp.Models;

namespace OrderFlow.ConsoleApp.Services;

public class OrderValidator
{
    private readonly List<ValidationRule> _rules;
    private readonly List<(Func<Order, bool> Rule, string ErrorMessage)> _lambdaRules;

    public OrderValidator()
    {
        _rules =
        [
            HasItems,
            TotalDoesNotExceedLimit,
            QuantitiesArePositive
        ];

        _lambdaRules =
        [
            (order => order.CreatedAt <= DateTime.Now, "Order date cannot be in the future."),
            (order => order.Status != OrderStatus.Cancelled, "Cancelled orders cannot be processed.")
        ];
    }

    public ValidationResult ValidateAll(Order order)
    {
        List<string> errors = [];

        foreach (ValidationRule rule in _rules)
        {
            if (!rule(order, out string errorMessage))
            {
                errors.Add(errorMessage);
            }
        }

        foreach ((Func<Order, bool> rule, string errorMessage) in _lambdaRules)
        {
            if (!rule(order))
            {
                errors.Add(errorMessage);
            }
        }

        return new ValidationResult(errors.Count == 0, errors);
    }

    private static bool HasItems(Order order, out string errorMessage)
    {
        bool isValid = order.Items.Count > 0;
        errorMessage = isValid ? string.Empty : "Order must contain at least one item.";
        return isValid;
    }

    private static bool TotalDoesNotExceedLimit(Order order, out string errorMessage)
    {
        const decimal limit = 10_000m;
        bool isValid = order.TotalAmount <= limit;
        errorMessage = isValid ? string.Empty : $"Order total cannot exceed {limit:C}.";
        return isValid;
    }

    private static bool QuantitiesArePositive(Order order, out string errorMessage)
    {
        bool isValid = order.Items.All(item => item.Quantity > 0);
        errorMessage = isValid ? string.Empty : "Every order item quantity must be greater than zero.";
        return isValid;
    }
}

public sealed record ValidationResult(bool IsValid, IReadOnlyList<string> Errors);
