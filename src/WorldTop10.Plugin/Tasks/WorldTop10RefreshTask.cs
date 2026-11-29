using MediaBrowser.Model.Tasks;

namespace WorldTop10.Tasks;

public sealed class WorldTop10RefreshTask :
    IScheduledTask,
IConfigurableScheduledTask
{
    private WorldTop10.Services.WorldTop10Service RankingService =>
    Plugin.Instance?.RankingService
    ?? throw new InvalidOperationException(
        "TrendingShelf ainda não foi inicializado.");

    public string Name => "Atualizar rankings TrendingShelf";

    public string Key => "WorldTop10Refresh";

    public string Description =>
    "Atualiza o Top 10 de filmes e séries usando as tendências do TMDB ou os espectadores mensais do Trakt.";

    public string Category => "TrendingShelf";

    public bool IsHidden => false;

    public bool IsEnabled => true;

    public bool IsLogged => true;

    public IEnumerable<TaskTriggerInfo> GetDefaultTriggers()
    {
        int hours = Math.Clamp(
            Plugin.Instance?.Configuration.RefreshIntervalHours ?? 6,
            1,
            168);

        yield return new TaskTriggerInfo
        {
            Type = TaskTriggerInfoType.StartupTrigger
        };

        yield return new TaskTriggerInfo
        {
            Type = TaskTriggerInfoType.IntervalTrigger,
            IntervalTicks = TimeSpan.FromHours(hours).Ticks
        };
    }

    public Task ExecuteAsync(
        IProgress<double> progress,
        CancellationToken cancellationToken)
    {
        return RankingService.RefreshAllUsersAsync(
            progress,
            cancellationToken);
    }
}
