using InvestissementsDashboard.Client.Services;
using InvestissementsDashboard.Client.Tests.Helpers;
using InvestissementsDashboard.Client.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace InvestissementsDashboard.Client.Tests.ViewModels;

public class EvaluationDetailViewModelTests
{
    private readonly Mock<IEvaluationService> _service = new();

    private EvaluationDetailViewModel CreateVm(IAgentRunner? runner = null)
    {
        var loc = new Mock<ILocalizationService>();
        loc.Setup(l => l.Translate(It.IsAny<string>())).Returns<string>(k => k + " {0}");
        return new(_service.Object, loc.Object, NullLogger<EvaluationDetailViewModel>.Instance, runner);
    }

    [Fact]
    public async Task LoadAsync_History_SortsMostRecentFirst()
    {
        _service.Setup(s => s.GetHistoryAsync("XX0000000001", It.IsAny<CancellationToken>())).ReturnsAsync([
            TestData.Evaluation(score: 60, date: new DateOnly(2026, 1, 1)),
            TestData.Evaluation(score: 72, date: new DateOnly(2026, 6, 1))]);
        var vm = CreateVm();

        await vm.LoadAsync("XX0000000001");

        Assert.Equal(72, vm.Latest!.Score);
        Assert.Equal([72, 60], vm.History.Select(e => e.Score));
        Assert.False(vm.IsLoading);
        Assert.False(vm.NotFound);
    }

    [Fact]
    public async Task LoadAsync_ArchivedStock_SetsNotFound()
    {
        _service.Setup(s => s.GetHistoryAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([TestData.Evaluation(isArchived: true)]);
        var vm = CreateVm();

        await vm.LoadAsync("XX0000000001");

        Assert.True(vm.NotFound);
        Assert.Null(vm.Latest);
    }

    [Fact]
    public async Task LoadAsync_SomeArchivedEvaluations_KeepsOnlyTheOthers()
    {
        _service.Setup(s => s.GetHistoryAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync([
            TestData.Evaluation(score: 80, date: new DateOnly(2026, 9, 1), isArchived: true),
            TestData.Evaluation(score: 72, date: new DateOnly(2026, 6, 1))]);
        var vm = CreateVm();

        await vm.LoadAsync("XX0000000001");

        Assert.Equal([72], vm.History.Select(e => e.Score));
        Assert.False(vm.NotFound);
    }

    [Fact]
    public async Task LoadAsync_UnknownIsin_SetsNotFound()
    {
        _service.Setup(s => s.GetHistoryAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var vm = CreateVm();

        await vm.LoadAsync("XX0000000001");

        Assert.True(vm.NotFound);
        Assert.Null(vm.Latest);
    }

    [Fact]
    public async Task LoadAsync_WhenServiceFails_SetsErrorAndClearsPreviousStock()
    {
        _service.SetupSequence(s => s.GetHistoryAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([TestData.Evaluation()])
            .ThrowsAsync(new HttpRequestException("panne"));
        var vm = CreateVm();
        await vm.LoadAsync("XX0000000001");

        await vm.LoadAsync("XX0000000002");

        Assert.Contains("panne", vm.Error);
        Assert.Empty(vm.History);
        Assert.Equal("XX0000000002", vm.Isin);
        Assert.False(vm.IsLoading);
    }

    // ── News ──────────────────────────────────────────────────────────────────

    private async Task<EvaluationDetailViewModel> LoadedVm(Mock<IAgentRunner>? runner)
    {
        _service.Setup(s => s.GetHistoryAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string isin, CancellationToken _) => [TestData.Evaluation(isin: isin, name: $"Société {isin}")]);
        var vm = CreateVm(runner?.Object);
        await vm.LoadAsync("XX0000000001");
        return vm;
    }

    [Fact]
    public async Task IsNewsAvailable_WithoutRunner_IsFalseAndLaunchDoesNothing()
    {
        var vm = await LoadedVm(null);

        await vm.LaunchNewsAsync();

        Assert.False(vm.IsNewsAvailable);
        Assert.Null(vm.NewsResponse);
    }

    [Fact]
    public async Task LaunchNewsAsync_WithRunner_RunsNewsAgentWithNameAndIsin()
    {
        var runner = new Mock<IAgentRunner>();
        runner.Setup(r => r.RunAsync(AgentChoice.News, "Société XX0000000001", "XX0000000001", It.IsAny<CancellationToken>()))
            .ReturnsAsync("- Nouvelle 1");
        var vm = await LoadedVm(runner);

        await vm.LaunchNewsAsync();

        Assert.True(vm.IsNewsAvailable);
        Assert.Equal("- Nouvelle 1", vm.NewsResponse);
        Assert.False(vm.IsNewsRunning);
        Assert.Null(vm.NewsError);
    }

    [Fact]
    public async Task LaunchNewsAsync_WhenAgentFails_SetsError()
    {
        var runner = new Mock<IAgentRunner>();
        runner.Setup(r => r.RunAsync(It.IsAny<AgentChoice>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("quota"));
        var vm = await LoadedVm(runner);

        await vm.LaunchNewsAsync();

        Assert.Contains("quota", vm.NewsError);
        Assert.False(vm.IsNewsRunning);
    }

    [Fact]
    public async Task CancelNews_WhileRunning_MarksCancelledWithoutError()
    {
        var runner = new Mock<IAgentRunner>();
        runner.Setup(r => r.RunAsync(It.IsAny<AgentChoice>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .Returns((AgentChoice _, string _, string? _, CancellationToken ct) => Task.Delay(Timeout.Infinite, ct).ContinueWith<string>(_ => throw new OperationCanceledException(ct), TaskScheduler.Default));
        var vm = await LoadedVm(runner);

        var running = vm.LaunchNewsAsync();
        Assert.True(vm.IsNewsRunning);
        vm.CancelNews();
        await running;

        Assert.True(vm.IsNewsCancelled);
        Assert.Null(vm.NewsError);
        Assert.False(vm.IsNewsRunning);
    }

    [Fact]
    public async Task LoadAsync_AnotherStock_DropsThePreviousNews()
    {
        var runner = new Mock<IAgentRunner>();
        runner.Setup(r => r.RunAsync(It.IsAny<AgentChoice>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("- Nouvelle");
        var vm = await LoadedVm(runner);
        await vm.LaunchNewsAsync();

        await vm.LoadAsync("XX0000000002");

        Assert.Null(vm.NewsResponse);
    }

    [Fact]
    public async Task LoadAsync_BackToAStockWithNews_RestoresTheResponseWithoutRunningAgain()
    {
        var runner = new Mock<IAgentRunner>();
        runner.Setup(r => r.RunAsync(It.IsAny<AgentChoice>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("- Nouvelle");
        var vm = await LoadedVm(runner);
        await vm.LaunchNewsAsync();
        await vm.LoadAsync("XX0000000002");

        await vm.LoadAsync("xx0000000001");

        Assert.Equal("- Nouvelle", vm.NewsResponse);
        runner.Verify(r => r.RunAsync(It.IsAny<AgentChoice>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task LaunchNewsAsync_FailureAfterASuccess_KeepsTheStoredResponseForTheNextVisit()
    {
        var runner = new Mock<IAgentRunner>();
        runner.SetupSequence(r => r.RunAsync(It.IsAny<AgentChoice>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("- Nouvelle")
            .ThrowsAsync(new InvalidOperationException("quota"));
        var vm = await LoadedVm(runner);
        await vm.LaunchNewsAsync();

        await vm.LaunchNewsAsync();
        Assert.Contains("quota", vm.NewsError);
        await vm.LoadAsync("XX0000000001");

        Assert.Equal("- Nouvelle", vm.NewsResponse);
        Assert.Null(vm.NewsError);
    }

    [Fact]
    public async Task LoadAsync_WhileNewsRunning_CancelsAndKeepsNothing()
    {
        var runner = new Mock<IAgentRunner>();
        runner.Setup(r => r.RunAsync(It.IsAny<AgentChoice>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .Returns((AgentChoice _, string _, string? _, CancellationToken ct) => Task.Delay(Timeout.Infinite, ct).ContinueWith<string>(_ => throw new OperationCanceledException(ct), TaskScheduler.Default));
        var vm = await LoadedVm(runner);
        var running = vm.LaunchNewsAsync();

        await vm.LoadAsync("XX0000000002");
        await running;
        await vm.LoadAsync("XX0000000001");

        Assert.Null(vm.NewsResponse);
        Assert.False(vm.IsNewsRunning);
    }
}
