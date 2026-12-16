using MaNoir.Core.AdminUi.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Security.Claims;

namespace MaNoir.Core.UnitTests.AdminUi;

[TestClass]
public sealed class DomainAuthenticationModuleTests
{
    private sealed class FakeEnvironment(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "test";
        public string ContentRootPath { get; set; } = ".";
        public IFileProvider ContentRootFileProvider { get; set; }
    }

    private static IConfiguration Config(params (string Key, string Value)[] values)
    {
        Dictionary<string, string> data = new();
        foreach ((string key, string value) in values)
            data[key] = value;
        return new ConfigurationBuilder().AddInMemoryCollection(data).Build();
    }

    [TestMethod]
    public void Resolve_ShouldReadTheSameSectionAsTheCoreApi()
    {
        IConfiguration configuration = Config(
            ("MaNoir:Authentication:UsersJwt:SigningKey", new string('k', 40)),
            ("MaNoir:Authentication:UsersJwt:Issuer", "custom.issuer"));

        DomainAuthenticationOptions options = DomainAuthenticationModule.Resolve(configuration, new FakeEnvironment("Production"));

        Assert.AreEqual(new string('k', 40), options.SigningKey);
        Assert.AreEqual("custom.issuer", options.Issuer);
        Assert.AreEqual("manoir.core.users", options.Audience);
        Assert.AreEqual("manoir_users_access_token", options.CookieName);
    }

    [TestMethod]
    public void Resolve_ShouldFallBackToTheDevelopmentKeyOnlyInDevelopment()
    {
        if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(DomainAuthenticationOptions.SigningKeyEnvironmentVariable)))
            Assert.Inconclusive("The signing key environment variable is set.");

        DomainAuthenticationOptions options = DomainAuthenticationModule.Resolve(Config(), new FakeEnvironment("Development"));
        Assert.AreEqual(DomainAuthenticationOptions.DevelopmentSigningKey, options.SigningKey);

        Assert.ThrowsException<InvalidOperationException>(() => DomainAuthenticationModule.Resolve(Config(), new FakeEnvironment("Production")));
    }

    [TestMethod]
    public void Resolve_ShouldRejectShortSigningKeys()
    {
        IConfiguration configuration = Config(("MaNoir:Authentication:UsersJwt:SigningKey", "short"));

        Assert.ThrowsException<InvalidOperationException>(() => DomainAuthenticationModule.Resolve(configuration, new FakeEnvironment("Development")));
    }

    [TestMethod]
    public void GetUserId_ShouldReadSubThenNameIdentifier()
    {
        ClaimsPrincipal bySub = new(new ClaimsIdentity([new Claim("sub", "michael")]));
        ClaimsPrincipal byName = new(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "clara")]));

        Assert.AreEqual("michael", bySub.GetUserId());
        Assert.AreEqual("clara", byName.GetUserId());
        Assert.IsNull(new ClaimsPrincipal(new ClaimsIdentity()).GetUserId());
    }
}
