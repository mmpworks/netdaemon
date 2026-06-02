using System.Reflection;
using LocalApps;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using NetDaemon.AppModel.Internal;

namespace NetDaemon.AppModel.Tests.Config;

public class ConfigTests
{
    [Fact]
    public void TestAddJsonConfigGetsSettingsCorrectly()
    {
        // ARRANGE

        var configRoot = GetConfigurationRootForJson("Config/Fixtures");

        // ACT
        var settings = configRoot.GetSection("TestConfig").Get<TestSettings>();

        // CHECK
        settings!.AString
            .Should()
            .Be("Hello test!");
    }

    [Fact]
    public void TestAddYamlConfigGetsSettingsCorrectly()
    {
        // ARRANGE
        var configRoot = GetConfigurationRootForYaml("Config/Fixtures");

        // ACT
        var settings = configRoot.GetSection("TestConfig").Get<TestSettings>();

        // CHECK
        settings!.AString
            .Should()
            .Be("Hello test!");
    }

    [Fact]
    public void TestDuplicateKeyShouldThrowInvalidDataException()
    {
        // ARRANGE
        var configurationBuilder = new ConfigurationBuilder() as IConfigurationBuilder;

        configurationBuilder.AddYamlFile(Path.Combine(AppContext.BaseDirectory,
            "Config/FailedConfig", "Fail.yaml"), false, false);

        // ACT
        // CHECK
        Assert.Throws<InvalidDataException>(() => configurationBuilder.Build());
    }

    // Regression: a YAML file whose ROOT is a sequence (Home Assistant !include
    // targets like automations.yaml hold "[]") must not crash config-build. The
    // parser previously cast the root unconditionally to YamlMappingNode and threw
    // InvalidCastException at host-config time, before the log pipeline could emit.
    // A non-mapping root carries no key/value config, so it must contribute no data.
    [Fact]
    public void TestSequenceRootedYamlContributesNoDataInsteadOfThrowing()
    {
        // ARRANGE
        var yamlPath = Path.Combine(Path.GetTempPath(), $"nd-seq-root-{Guid.NewGuid():N}.yaml");
        File.WriteAllText(yamlPath, "[]");
        try
        {
            var configurationBuilder = new ConfigurationBuilder() as IConfigurationBuilder;
            configurationBuilder.AddYamlFile(yamlPath, false, false);

            // ACT
            var root = configurationBuilder.Build();

            // CHECK
            root.AsEnumerable().Should().BeEmpty();
        }
        finally
        {
            File.Delete(yamlPath);
        }
    }

    // Regression: an empty YAML file (no documents) likewise contributes no data.
    [Fact]
    public void TestEmptyYamlContributesNoDataInsteadOfThrowing()
    {
        // ARRANGE
        var yamlPath = Path.Combine(Path.GetTempPath(), $"nd-empty-{Guid.NewGuid():N}.yaml");
        File.WriteAllText(yamlPath, string.Empty);
        try
        {
            var configurationBuilder = new ConfigurationBuilder() as IConfigurationBuilder;
            configurationBuilder.AddYamlFile(yamlPath, false, false);

            // ACT
            var root = configurationBuilder.Build();

            // CHECK
            root.AsEnumerable().Should().BeEmpty();
        }
        finally
        {
            File.Delete(yamlPath);
        }
    }

    [Fact]
    public void TestAppGetCorrectJsonConfigInjected()
    {
        // ARRANGE
        var builder = Host.CreateDefaultBuilder()
            .ConfigureServices((_, services) =>
            {
                // get apps from test project
                services.AddAppsFromAssembly(Assembly.GetCallingAssembly());
                services.AddTransient<InjectMeWithConfigPlease>();
            })
            .ConfigureAppConfiguration((_, config) =>
            {
                config.AddJsonAppConfig(
                    Path.Combine(AppContext.BaseDirectory,
                        "Config/Fixtures"));
            })
            .Build();

        // ACT
        var cfgClass = builder.Services.CreateScope().ServiceProvider.GetService<InjectMeWithConfigPlease>();

        // CHECK
        cfgClass!.Settings.Value.AString.Should().Be("Hello test!");
    }

    [Fact]
    public void TestAppGetCorrectYamlConfigInjected()
    {
        // ARRANGE
        var builder = Host.CreateDefaultBuilder()
            .ConfigureServices((_, services) =>
            {
                // get apps from test project
                services.AddAppsFromAssembly(Assembly.GetCallingAssembly());
                services.AddScoped<InjectMeWithConfigPlease>();
            })
            .ConfigureAppConfiguration((_, config) =>
            {
                config.AddYamlAppConfig(
                    Path.Combine(AppContext.BaseDirectory,
                        "Config/Fixtures"));
            })
            .Build();


        // ACT
        var cfgClass = builder.Services.CreateScope().ServiceProvider.GetService<InjectMeWithConfigPlease>();

        // CHECK
        cfgClass!.Settings.Value.AString.Should().Be("Hello test yaml!");
    }

    [Fact]
    public async Task TestAddYamlConfigWithTypeConverterGetsSettingsCorrectly2()
    {
        // ARRANGE
        var builder = Host.CreateDefaultBuilder()
            .ConfigureServices((_, services) =>
            {
                // get apps from test project
                services.AddAppsFromAssembly(Assembly.GetExecutingAssembly());
                services.AddScoped<IInjectMePlease, InjectMeImplementation>();

            })
            .ConfigureAppConfiguration((_, config) =>
            {
                config.AddYamlAppConfig(
                    Path.Combine(AppContext.BaseDirectory,
                        "Fixtures/Local"));
            })
            .Build();

        var scope = builder.Services.CreateScope();

        var appModel = scope.ServiceProvider.GetService<IAppModel>();

        // ACT
        var loadApps = (await appModel!.LoadNewApplicationContext(CancellationToken.None)).Applications;
        var application = (Application)loadApps.First(n => n.Id == "LocalApps.MyAppLocalApp");
        var app = (MyAppLocalApp?)application?.ApplicationContext?.Instance;
        // CHECK
        app!.Settings.Entity!.EntityId.Should().Be("light.test");
        app.Settings.Entity!.ServiceProvider.Should().NotBeNull();
        // Check special from derived class
        app.Settings.Entity2!.EntityId.Should().Be("light.test2");
        app.Settings.Entity2!.ServiceProvider.Should().NotBeNull();
    }

    private static IConfigurationRoot GetConfigurationRootForYaml(string path)
    {
        return GetConfigurationRoot(path);
    }

    private static IConfigurationRoot GetConfigurationRootForJson(string path)
    {
        return GetConfigurationRoot(path, false);
    }

    private static IConfigurationRoot GetConfigurationRoot(string path, bool yaml = true)
    {
        var configurationBuilder = new ConfigurationBuilder() as IConfigurationBuilder;

        if (yaml)
            configurationBuilder.AddYamlAppConfig(
                Path.Combine(AppContext.BaseDirectory,
                    path));
        else
            configurationBuilder.AddJsonAppConfig(
                Path.Combine(AppContext.BaseDirectory,
                    path));
        return configurationBuilder.Build();
    }
}

#region -- Test classes --

internal sealed class InjectMeWithConfigPlease
{
    public InjectMeWithConfigPlease(IAppConfig<TestSettings> settings)
    {
        Settings = settings;
    }

    public IAppConfig<TestSettings> Settings { get; }
}

internal sealed class TestSettings
{
    public string AString { get; set; } = string.Empty;
}

#endregion
