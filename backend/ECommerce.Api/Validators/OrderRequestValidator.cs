using ECommerce.Api.Contracts;
using FluentValidation;

namespace ECommerce.Api.Validators;

public sealed class OrderRequestValidator : AbstractValidator<OrderRequest>
{
    public OrderRequestValidator()
    {
        RuleFor(request => request.CustomerId)
            .NotEmpty()
            .WithMessage("Müşteri kimliği boş Guid olamaz.");

        RuleFor(request => request.Description)
            .Must(description => !string.IsNullOrWhiteSpace(description))
            .WithMessage("Sipariş açıklaması boş olamaz.")
            .MaximumLength(1000)
            .WithMessage("Sipariş açıklaması en fazla 1000 karakter olabilir.");

        RuleFor(request => request.Address)
            .Must(address => !string.IsNullOrWhiteSpace(address))
            .WithMessage("Adres boş olamaz.")
            .MaximumLength(500)
            .WithMessage("Adres en fazla 500 karakter olabilir.");

        RuleFor(request => request.ProductIds)
            .NotNull()
            .WithMessage("Ürün kimlikleri listesi boş olamaz.");

        RuleForEach(request => request.ProductIds)
            .NotEmpty()
            .WithMessage("Ürün kimliği boş Guid olamaz.");
    }
}
