using ECommerce.Application.Features;
using ECommerce.Application.Messaging;
using Microsoft.AspNetCore.Authorization;
using ECommerce.Api.Contracts;
using ECommerce.Api.Filters;
using ECommerce.Api.Identity;
using ECommerce.Application.Abstractions.Services;
using ECommerce.Domain.Entities;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.Api.Controllers;

/// <summary>Müşteri oluşturma ve güncelleme isteklerini servise yönlendirir.</summary>
[ApiController]
[Route("api/customers")]
public sealed class CustomersController(IMediator mediator) : ControllerBase
{
    /// <summary>Müşterileri listeler.</summary>
    [HttpGet]
    [RolePermissionFilter(Permissions.CustomerRead)]
    public async Task<ActionResult<IReadOnlyList<CustomerResponse>>> GetCustomers(
        CancellationToken cancellationToken)
    {
        var customers = await mediator.Send(new GetCustomersQuery(), cancellationToken);
        return Ok(customers.Select(ToResponse).ToArray());
    }

    /// <summary>Guid kimliğiyle müşteriyi getirir.</summary>
    [HttpGet("{id:guid}")]
    [RolePermissionFilter(Permissions.CustomerRead)]
    public async Task<ActionResult<CustomerResponse>> GetCustomer(Guid id, CancellationToken cancellationToken)
    {
        var customer = await mediator.Send(new GetCustomerQuery(id), cancellationToken);
        return customer is null ? NotFound() : Ok(ToResponse(customer));
    }
    /// <summary>Yeni bir müşteri oluşturur.</summary>
    [HttpPost]
    [RolePermissionFilter(Permissions.CustomerWrite)]
    [TypeFilter(typeof(ValidationFilter<CustomerRequest>))]
    public async Task<ActionResult<CustomerResponse>> CreateCustomer(
        CustomerRequest request, CancellationToken cancellationToken)
    {
        var customer = await mediator.Send(new CreateCustomerCommand(new Customer { Name = request.Name }), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ToResponse(customer));
    }

    /// <summary>Mevcut müşterinin adını günceller.</summary>
    [HttpPut("{id:guid}")]
    [RolePermissionFilter(Permissions.CustomerWrite)]
    [TypeFilter(typeof(ValidationFilter<CustomerRequest>))]
    public async Task<ActionResult<CustomerResponse>> UpdateCustomer(
        Guid id, CustomerRequest request, CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Müşteri kimliği boş Guid olamaz.");
        }

        var customer = await mediator.Send(new UpdateCustomerCommand(id, new Customer { Name = request.Name }), cancellationToken);
        return customer is null ? NotFound() : Ok(ToResponse(customer));
    }

    private static CustomerResponse ToResponse(Customer customer) =>
        new(customer.Id, customer.Name, customer.CreatedDate, customer.UpdatedDate);
}
