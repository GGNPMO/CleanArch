using CleanArch.Application.Common.Exceptions;

namespace CleanArch.Application.Orders.Commands.CreateOrder;

/// <summary>
/// Checks the input format before the use case runs (required fields, ranges).
/// Business rules stay in the Domain. A library like FluentValidation is often used here.
/// </summary>
public sealed class CreateOrderCommandValidator
{
    public void ValidateAndThrow(CreateOrderCommand command)
    {
        var errors = new Dictionary<string, List<string>>();
        void Add(string field, string message)
        {
            if (!errors.TryGetValue(field, out var list)) errors[field] = list = [];
            list.Add(message);
        }

        if (string.IsNullOrWhiteSpace(command.CustomerEmail))
            Add(nameof(command.CustomerEmail), "Customer email is required.");
        else if (!command.CustomerEmail.Contains('@'))
            Add(nameof(command.CustomerEmail), "Customer email is not valid.");

        if (string.IsNullOrWhiteSpace(command.Currency) || command.Currency.Length != 3)
            Add(nameof(command.Currency), "Currency must be a 3-letter ISO code.");

        if (command.Items is null || command.Items.Count == 0)
            Add(nameof(command.Items), "At least one item is required.");
        else
        {
            for (var i = 0; i < command.Items.Count; i++)
            {
                var item = command.Items[i];
                if (string.IsNullOrWhiteSpace(item.ProductName)) Add($"Items[{i}].ProductName", "Product name is required.");
                if (item.Quantity <= 0) Add($"Items[{i}].Quantity", "Quantity must be greater than zero.");
                if (item.UnitPrice < 0) Add($"Items[{i}].UnitPrice", "Unit price cannot be negative.");
            }
        }

        if (errors.Count > 0)
            throw new ValidationException(errors.ToDictionary(e => e.Key, e => e.Value.ToArray()));
    }
}
