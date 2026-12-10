using FluentValidation;

namespace CqrsDemo.Application.Products.Commands.CreateProduct;

/// <summary>
/// Shape checks only: is the name there, is the price positive, does the SKU look like a
/// SKU. Business rules that depend on the current state of the data (is this SKU already
/// used, does this category exist) stay in the handler or the entity, because a validator
/// has no database access.
/// </summary>
public sealed class CreateProductCommandValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductCommandValidator()
    {
        RuleFor(command => command.Name)
            .NotEmpty().WithMessage("Name is required.")
            .MaximumLength(100);

        RuleFor(command => command.Sku)
            .NotEmpty().WithMessage("SKU is required.")
            .MaximumLength(20)
            .Matches("^[A-Za-z0-9-]+$")
            .WithMessage("SKU can only contain letters, digits and dashes.");

        RuleFor(command => command.Price)
            .GreaterThan(0).WithMessage("Price must be greater than zero.");

        RuleFor(command => command.InitialStock)
            .GreaterThanOrEqualTo(0).WithMessage("Initial stock cannot be negative.");

        RuleFor(command => command.CategoryId)
            .NotEmpty().WithMessage("CategoryId is required.");
    }
}
