using ECommerce.Api.Contracts;
using FluentValidation;

namespace ECommerce.Api.Validators;

public sealed class CustomerRequestValidator : AbstractValidator<CustomerRequest>
{
    public CustomerRequestValidator()
    {
        RuleFor(request => request.Name)
            .Must(name => !string.IsNullOrWhiteSpace(name))
            .WithMessage("Müşteri adı boş olamaz.")
            .MaximumLength(200)
            .WithMessage("Müşteri adı en fazla 200 karakter olabilir.");
    }
}
