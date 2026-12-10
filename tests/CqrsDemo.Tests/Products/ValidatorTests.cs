using CqrsDemo.Application.Products.Commands.AdjustStock;
using CqrsDemo.Application.Products.Commands.CreateProduct;
using Xunit;

namespace CqrsDemo.Tests.Products;

/// <summary>
/// Validators are plain classes, so they can be tested on their own without a database.
/// </summary>
public sealed class ValidatorTests
{
    [Fact]
    public void CreateProduct_validator_rejects_an_empty_name_and_a_bad_sku()
    {
        var validator = new CreateProductCommandValidator();

        var result = validator.Validate(
            new CreateProductCommand(string.Empty, "bad sku!", 0m, -1, Guid.Empty));

        Assert.False(result.IsValid);
        var fields = result.Errors.Select(error => error.PropertyName).Distinct().ToList();
        Assert.Contains(nameof(CreateProductCommand.Name), fields);
        Assert.Contains(nameof(CreateProductCommand.Sku), fields);
        Assert.Contains(nameof(CreateProductCommand.Price), fields);
        Assert.Contains(nameof(CreateProductCommand.InitialStock), fields);
        Assert.Contains(nameof(CreateProductCommand.CategoryId), fields);
    }

    [Fact]
    public void CreateProduct_validator_accepts_a_good_command()
    {
        var validator = new CreateProductCommandValidator();

        var result = validator.Validate(
            new CreateProductCommand("Wireless Mouse", "MOU-001", 24.99m, 10, Guid.NewGuid()));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void AdjustStock_validator_rejects_a_zero_delta()
    {
        var validator = new AdjustStockCommandValidator();

        var result = validator.Validate(new AdjustStockCommand(Guid.NewGuid(), 0, null));

        Assert.False(result.IsValid);
    }
}
