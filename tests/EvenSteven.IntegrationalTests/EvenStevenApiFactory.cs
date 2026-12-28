using EvenSteven.Api;
using EvenSteven.Tests.Shared;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EvenSteven.IntegrationalTests;

public sealed class EvenStevenApiFactory : WebApplicationFactory<Program>
{
    public TestDatabase Database { get; }

    public EvenStevenApiFactory()
    {
        Database = TestDatabase.Create(false);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("DB_PATH", Database.DbPath);

        base.ConfigureWebHost(builder);
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();

        await Database.DisposeAsync();
    }
}
