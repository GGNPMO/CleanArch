using CleanArch.Api.Contracts;
using CleanArch.Application.Common.Messaging;
using CleanArch.Application.Orders.Commands.CancelOrder;
using CleanArch.Application.Orders.Commands.CreateOrder;
using CleanArch.Application.Orders.Commands.UpdateOrder;
using CleanArch.Application.Orders.Dtos;
using CleanArch.Application.Orders.Queries.GetOrderById;
using CleanArch.Application.Orders.Queries.GetOrders;
using Microsoft.AspNetCore.Mvc;

namespace CleanArch.Api.Controllers;

/// <summary>
/// Kept thin on purpose: turn HTTP into a command/query, call the handler, turn the result into HTTP.
/// There is no business logic and no database access here.
/// </summary>
[ApiController]
[Route("api/orders")]
public sealed class OrdersController : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<Guid>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(
        CreateOrderRequest request,
        [FromServices] IRequestHandler<CreateOrderCommand, Guid> handler,
        CancellationToken cancellationToken)
    {
        var command = new CreateOrderCommand(
            request.CustomerEmail,
            request.Currency,
            (request.Items ?? []).Select(i => new CreateOrderItem(i.ProductName, i.Quantity, i.UnitPrice)).ToList());

        var id = await handler.Handle(command, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, id);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<OrderDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<OrderDto>> GetById(
        Guid id,
        [FromServices] IRequestHandler<GetOrderByIdQuery, OrderDto> handler,
        CancellationToken cancellationToken) =>
        Ok(await handler.Handle(new GetOrderByIdQuery(id), cancellationToken));

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<OrderDto>>> GetAll(
        [FromServices] IRequestHandler<GetOrdersQuery, IReadOnlyList<OrderDto>> handler,
        CancellationToken cancellationToken) =>
        Ok(await handler.Handle(new GetOrdersQuery(), cancellationToken));

    /// <summary>
    /// Replaces the order's items. Presentation only does HTTP work here: it takes the id from the URL
    /// and the version and items from the body, builds the command, and returns 200 with the updated order.
    /// It does not check any rules. Errors from inner layers are turned into 400/404/409/422 by GlobalExceptionHandler.
    /// </summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<OrderDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<OrderDto>> Update(
        Guid id,
        UpdateOrderRequest request,
        [FromServices] IRequestHandler<UpdateOrderCommand, OrderDto> handler,
        CancellationToken cancellationToken)
    {
        var command = new UpdateOrderCommand(
            id,
            request.Version,
            (request.Items ?? []).Select(i => new UpdateOrderItem(i.ProductName, i.Quantity, i.UnitPrice)).ToList());

        return Ok(await handler.Handle(command, cancellationToken));
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(
        Guid id,
        [FromServices] IRequestHandler<CancelOrderCommand, bool> handler,
        CancellationToken cancellationToken)
    {
        await handler.Handle(new CancelOrderCommand(id), cancellationToken);
        return NoContent();
    }
}
