using CleanArch.Application.Common.Exceptions;

namespace CleanArch.Application.Orders.Commands.UpdateOrder;

/// <summary>
/// WHY HERE (Application): these checks only look at the request itself, not at the stored order.
/// They run before anything is loaded from the database, so bad input fails fast and cheaply,
/// and the client gets one 400 response listing every problem by field name.
///
/// Rules that depend on the order's state (status, edit window, total limit, duplicates)
/// are NOT here. They belong to the Domain, which is the only place that knows the order.
/// </summary>
public sealed class UpdateOrderCommandValidator
{
    public const int MaxLines = 20;
    public const int MaxProductNameLength = 200;

    public void ValidateAndThrow(UpdateOrderCommand command)
    {
        var errors = new Dictionary<string, List<string>>();
        void Add(string field, string message)
        {
            if (!errors.TryGetValue(field, out var list)) errors[field] = list = [];
            list.Add(message);
        }

        if (command.OrderId == Guid.Empty)
            Add(nameof(command.OrderId), "Order id is required.");

        if (command.ExpectedVersion <= 0)
            Add("Version", "Version is required. Send the version you got from GET /api/orders/{id}.");

        if (command.Items is null || command.Items.Count == 0)
            Add(nameof(command.Items), "At least one item is required.");
        else if (command.Items.Count > MaxLines)
            Add(nameof(command.Items), $"An update can contain at most {MaxLines} items.");
        else
        {
            for (var i = 0; i < command.Items.Count; i++)
            {
                var item = command.Items[i];
                if (string.IsNullOrWhiteSpace(item.ProductName))
                    Add($"Items[{i}].ProductName", "Product name is required.");
                else if (item.ProductName.Length > MaxProductNameLength)
                    Add($"Items[{i}].ProductName", $"Product name must be at most {MaxProductNameLength} characters.");
                if (item.Quantity <= 0)
                    Add($"Items[{i}].Quantity", "Quantity must be greater than zero.");
                if (item.UnitPrice <= 0)
                    Add($"Items[{i}].UnitPrice", "Unit price must be greater than zero.");
            }
        }

        if (errors.Count > 0)
            throw new ValidationException(errors.ToDictionary(e => e.Key, e => e.Value.ToArray()));
    }
}
