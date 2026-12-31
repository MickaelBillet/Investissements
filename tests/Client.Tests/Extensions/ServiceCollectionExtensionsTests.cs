using InvestissementsDashboard.Client.Extensions;
using InvestissementsDashboard.Client.Services;
using InvestissementsDashboard.Client.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace InvestissementsDashboard.Client.Tests.Extensions;

public class ServiceCollectionExtensionsTests
{
    private static ServiceProvider BuildProvider(Uri apiBase)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(new Mock<IKeyValueStore>().Object);
        services.AddInvestissementsClient(apiBase);
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = false });
    }

    [Fact]
    public void AddInvestissementsClient_ResolvesSingletonServices()
    {
        using var provider = BuildProvider(new Uri("https://example.test/"));

        Assert.NotNull(provider.GetRequiredService<ISessionService>());
        Assert.NotNull(provider.GetRequiredService<IPrivacyModeService>());
        Assert.NotNull(provider.GetRequiredService<ILocalizationService>());
        Assert.NotNull(provider.GetRequiredService<IPortfolioService>());
        Assert.NotNull(provider.GetRequiredService<ISyncService>());
        Assert.NotNull(provider.GetRequiredService<IEvaluationService>());
        Assert.NotNull(provider.GetRequiredService<IReportService>());
    }

    [Fact]
    public void AddInvestissementsClient_ResolvesViewModelsInScope()
    {
        using var provider = BuildProvider(new Uri("https://example.test/"));
        using var scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IPanelDistributionService>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<DashboardViewModel>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<PerformanceViewModel>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<BondScheduleViewModel>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ReportHistoryViewModel>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<LoginGateViewModel>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<AppViewModel>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<MainViewModel>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<AssetViewModel>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<AgentViewModel>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<EvaluationsViewModel>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<EvaluationDetailViewModel>());
    }

    [Fact]
    public void AddInvestissementsClient_RefreshableViewModels_AreThePagesInstances()
    {
        using var provider = BuildProvider(new Uri("https://example.test/"));
        using var scope = provider.CreateScope();

        var refreshable = scope.ServiceProvider.GetServices<IRefreshableViewModel>().ToList();

        Assert.Contains(scope.ServiceProvider.GetRequiredService<DashboardViewModel>(), refreshable);
        Assert.Contains(scope.ServiceProvider.GetRequiredService<PerformanceViewModel>(), refreshable);
        Assert.Contains(scope.ServiceProvider.GetRequiredService<BondScheduleViewModel>(), refreshable);
        Assert.Contains(scope.ServiceProvider.GetRequiredService<ReportHistoryViewModel>(), refreshable);
        Assert.Contains(scope.ServiceProvider.GetRequiredService<EvaluationsViewModel>(), refreshable);
    }

    [Fact]
    public void AddInvestissementsClient_ExposesDocumentationUriRelativeToApiBase()
    {
        using var provider = BuildProvider(new Uri("https://example.test/"));

        var options = provider.GetRequiredService<ClientOptions>();

        Assert.Equal("https://example.test/docs/presentation.pdf", options.DocumentationUri.ToString());
    }
}
