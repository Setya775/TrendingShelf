
using MediaBrowser.Model.Plugins;

namespace WorldTop10.Configuration;

public class PluginConfiguration : BasePluginConfiguration
{
    // Credenciais das APIs
    public string TmdbApiKey { get; set; } = string.Empty;

    public string TraktClientId { get; set; } = string.Empty;

    // Critérios do ranking
    // daily, weekly ou monthly
    public string RankingPeriod { get; set; } = "daily";

    // mixed, movies ou series
    public string MediaType { get; set; } = "mixed";

    // Configurações de atualização
    public int CacheMinutes { get; set; } = 360;

    public int ResultLimit { get; set; } = 10;

    public int RefreshIntervalHours { get; set; } = 6;
}
