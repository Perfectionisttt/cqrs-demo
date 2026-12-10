using FluentValidation;

namespace CqrsDemo.Application.Products.Commands.AdjustStock;

public sealed class AdjustStockCommandValidator : AbstractValidator<AdjustStockCommand>
{
    public AdjustStockCommandValidator()
    {
        RuleFor(command => command.Id)
            .NotEmpty();

        RuleFor(command => command.Delta)
            .NotEqual(0).WithMessage("Delta must not be zero.")
            .InclusiveBetween(-100000, 100000);

        RuleFor(command => command.Reason)
            .MaximumLength(200);
    }
}
