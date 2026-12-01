using System.Reflection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Vetsystem.Controllers;
using Vetsystem.Filters;
using Xunit;

namespace Vetsystem.Tests;

public class CrudSecurityTests
{
    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    [InlineData("Test")]
    [InlineData("")]
    public void NonDevelopmentEnvironmentFailsClosed(string environment)
    {
        var context = FilterContext();
        new DevelopmentOnlyFilter(new EnvironmentStub(environment))
            .OnAuthorization(context);
        Assert.IsType<NotFoundResult>(context.Result);
    }

    [Fact]
    public void DevelopmentEnvironmentAllowsRequest()
    {
        var context = FilterContext();
        new DevelopmentOnlyFilter(new EnvironmentStub("Development"))
            .OnAuthorization(context);
        Assert.Null(context.Result);
    }

    [Theory]
    [InlineData(typeof(HayvanSahipleriController))]
    [InlineData(typeof(EvcilHayvanlarController))]
    public void EveryCrudControllerHasEnvironmentGateAndPostAntiforgery(Type type)
    {
        Assert.NotNull(type.GetCustomAttribute<DevelopmentOnlyAttribute>());
        var posts = type.GetMethods().Where(m =>
            m.GetCustomAttribute<HttpPostAttribute>() is not null).ToList();
        Assert.Equal(3, posts.Count);
        Assert.All(posts, m => Assert.NotNull(
            m.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>()));
    }

    private static AuthorizationFilterContext FilterContext() => new(
        new ActionContext(new DefaultHttpContext(), new RouteData(),
            new ActionDescriptor()), new List<IFilterMetadata>());

    private sealed class EnvironmentStub(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "Vetsystem.Tests";
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; }
            = new NullFileProvider();
    }
}
