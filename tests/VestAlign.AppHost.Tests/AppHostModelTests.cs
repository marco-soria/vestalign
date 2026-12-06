using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using Microsoft.Extensions.DependencyInjection;
using VestAlign.Shared;

namespace VestAlign.AppHost.Tests;

// The AppHost model in publish mode: built, never started, nothing published.
public sealed class AppHostModelTests : IAsyncLifetime
{
    private DistributedApplication _app = null!;
    private DistributedApplicationModel _model = null!;

    public async ValueTask InitializeAsync()
    {
        var builder = await DistributedApplicationTestingBuilder.CreateAsync<Projects.VestAlign_AppHost>(
            ["--operation", "publish"], TestContext.Current.CancellationToken);
        _app = await builder.BuildAsync(TestContext.Current.CancellationToken);
        _model = _app.Services.GetRequiredService<DistributedApplicationModel>();
    }

    public async ValueTask DisposeAsync() => await _app.DisposeAsync();

    [Theory]
    [InlineData("postgres")]
    [InlineData("vestalign")]
    [InlineData("api")]
    [InlineData("web")]
    public void Model_Always_HasResource(string name)
    {
        Assert.Contains(_model.Resources, r => r.Name == name);
    }

    [Fact]
    public void Postgres_Image_IsPgvectorPinnedByDigest()
    {
        var image = Assert.Single(Resource("postgres").Annotations.OfType<ContainerImageAnnotation>());

        Assert.Equal(PostgresImage.Image, image.Image);
        Assert.Equal(PostgresImage.Sha256, image.SHA256);
        // WithImageSHA256 clears the tag: the image is pulled as pgvector/pgvector@sha256:<digest>.
        Assert.Null(image.Tag);
    }

    [Fact]
    public void Web_Endpoint_IsHttpOnPort4200()
    {
        var endpoint = Assert.Single(Resource("web").Annotations.OfType<EndpointAnnotation>(), e => e.Name == "http");

        Assert.Equal("http", endpoint.UriScheme);
        Assert.Equal(4200, endpoint.Port);
    }

    [Fact]
    public void Web_References_Api()
    {
        var api = Resource("api");

        Assert.Contains(
            Resource("web").Annotations.OfType<ResourceRelationshipAnnotation>(),
            r => r.Resource == api && r.Type == "Reference");
    }

    private IResource Resource(string name) => _model.Resources.Single(r => r.Name == name);
}
