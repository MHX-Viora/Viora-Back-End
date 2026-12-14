using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Viora.Domain.Developers;
using Viora.Infrastructure.Developers;
using Viora.Infrastructure.Persistence;
using Xunit;

public sealed class MiniAppPermanentDomainVerificationTests
{
    [Theory]
    [InlineData("pending")]
    [InlineData("failed")]
    [InlineData("revoked-status")]
    [InlineData("revoked-at")]
    [InlineData("wrong-host")]
    public async Task CatalogStillRejectsUnverifiedRevokedAndWrongHostDomains(string change)
    {
        await using var f = await SandboxFixture.Create();
        var app = await MiniAppProductionCatalogTests.AddUnitPublication(f, 'p');
        var proof = await f.Db.MiniAppDomainVerifications.SingleAsync(x => x.MiniAppId == app.Id);
        switch (change)
        {
            case "pending": proof.Status = MiniAppDomainStatus.Pending; break;
            case "failed": proof.Status = MiniAppDomainStatus.Failed; break;
            case "revoked-status": proof.Status = MiniAppDomainStatus.Revoked; break;
            case "revoked-at": proof.RevokedAt = f.Clock.Now.UtcDateTime; break;
            case "wrong-host": proof.Hostname = "other.example.com"; break;
        }
        await f.Db.SaveChangesAsync();
        var catalog = MiniAppProductionCatalogTests.Service(f);
        Assert.Empty((await catalog.ListAsync(new(), default)).Items);
        await Assert.ThrowsAsync<Viora.Application.Developers.DeveloperAuthException>(() => catalog.DetailAsync(app.AppId, default));
    }

    [Fact]
    public async Task CatalogDetailAndProductionPolicyAcceptLegacyExpiredVerifiedDomain()
    {
        await using var f = await SandboxFixture.Create();
        var app = await MiniAppProductionCatalogTests.AddUnitPublication(f, 'p');
        await f.Db.MiniAppDomainVerifications.Where(x => x.MiniAppId == app.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.ExpiresAt, f.Clock.Now.UtcDateTime.AddYears(-1)));
        var catalog = MiniAppProductionCatalogTests.Service(f);
        Assert.Equal(app.AppId, Assert.Single((await catalog.ListAsync(new(), default)).Items).Id);
        Assert.True((await catalog.DetailAsync(app.AppId, default)).CanOpen);
        var options = new MiniAppProductionOptions { Enabled = true, HostOrigin = "https://host.example.com" };
        Assert.Equal(app.AppId, (await new MiniAppProductionPolicy(f.Db, f.Clock, options).ReadAsync(app.Id, default)).AppId);
    }

    [Fact]
    public async Task SandboxAcceptsLegacyExpiredVerifiedDomain()
    {
        await using var f = await SandboxFixture.Create();
        f.Proof.ExpiresAt = f.Clock.Now.UtcDateTime.AddYears(-1); await f.Db.SaveChangesAsync();
        var session = await f.Service().CreateAsync(f.Actor, f.App.AppId, default);
        Assert.NotEqual(Guid.Empty, session.Id);
    }

    [Fact]
    public async Task BridgeLaunchAndExchangeAcceptLegacyExpiredVerifiedDomain()
    {
        await using var host = await MiniAppAuthBridgeTests.Host.Create();
        await host.Scope(async services =>
        {
            await services.GetRequiredService<AppDbContext>().MiniAppDomainVerifications
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.ExpiresAt, DateTime.UtcNow.AddYears(-1)));
            return true;
        });
        Assert.True((await host.Me(await host.Exchange(await host.Launch()))).IsSandbox);
    }
}
