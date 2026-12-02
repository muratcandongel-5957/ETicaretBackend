using ECommerce.Api.Contracts;
using FluentValidation;

namespace ECommerce.Api.Validators;

public sealed class ProductRequestValidator : AbstractValidator<ProductRequest>
{
    public ProductRequestValidator()
    {
        RuleFor(request => request.Name)
            .Must(name => !string.IsNullOrWhiteSpace(name))
            .WithMessage("Ürün adı boş olamaz.")
            .MaximumLength(200)
            .WithMessage("Ürün adı en fazla 200 karakter olabilir.");

        RuleFor(request => request.Stock)
            .GreaterThanOrEqualTo(0)
            .WithMessage("Stok sıfırdan küçük olamaz.");

        RuleFor(request => request.Price)
            .GreaterThanOrEqualTo(0)
            .WithMessage("Fiyat sıfırdan küçük olamaz.");
    }
}
