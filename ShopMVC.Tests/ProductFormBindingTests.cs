using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using ShopMVC.Controllers;
using ShopMVC.Extensions;
using ShopMVC.Models.Shared;
using ShopMVC.ViewModels;

namespace ShopMVC.Tests;

public class ProductFormBindingTests
{
    [Theory]
    [InlineData("Create")]
    [InlineData("Edit")]
    public void ProductActions_BindImageUrl(string actionName)
    {
        var action = typeof(ProductController)
            .GetMethods()
            .Single(method =>
                method.Name == actionName &&
                method.GetParameters().Any(parameter =>
                    parameter.ParameterType == typeof(CreateUpdateProductFormDTO)));

        var parameter = action.GetParameters()
            .Single(p => p.ParameterType == typeof(CreateUpdateProductFormDTO));
        var bind = parameter.GetCustomAttribute<BindAttribute>();

        Assert.NotNull(bind);
        Assert.Contains("ImageUrl", bind.Include!);
    }

    [Fact]
    public void MapToProduct_CopiesImageUrl()
    {
        var form = new CreateUpdateProductFormDTO
        {
            Name = "Name",
            Description = "Description",
            Category = Category.Clothes,
            Price = 10m,
            AvailableQuantity = 1,
            ImageUrl = "https://example.com/product.jpg",
        };

        var product = form.MapToProduct();

        Assert.Equal("https://example.com/product.jpg", product.ImageUrl);
    }
}
