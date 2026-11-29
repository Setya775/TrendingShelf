
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Controller.Dto;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;
using MediaBrowser.Model.Tasks;
using WorldTop10.Configuration;
using WorldTop10.Integration;
using WorldTop10.Services;
using WorldTop10.Tasks;

namespace WorldTop10;

public sealed class Plugin :
    BasePlugin<PluginConfiguration>,
IHasWebPages
{
    public static Plugin? Instance { get; private set; }

    public WorldTop10Service RankingService { get; }

    public Plugin(
        IApplicationPaths applicationPaths,
        IXmlSerializer xmlSerializer,
        ILibraryManager libraryManager,
        IUserManager userManager,
        IDtoService dtoService,
        ITaskManager taskManager)
    : base(applicationPaths, xmlSerializer)
    {
        Instance = this;

        RankingService = new WorldTop10Service(
            applicationPaths,
            libraryManager,
            userManager,
            dtoService,
            () => Configuration);

        taskManager.AddTasks(new IScheduledTask[]
        {
            new WorldTop10RefreshTask()
        });

        HssRegistration.Register();

        Console.WriteLine("[TrendingShelf] Plugin inicializado.");
    }

    public override string Name => "TrendingShelf";

    public override Guid Id =>
    Guid.Parse("a91f3e8a-7b42-4c19-9d65-2f8b6e1a503c");

    public IEnumerable<PluginPageInfo> GetPages()
    {
        yield return new PluginPageInfo
        {
            Name = Name,
            DisplayName = "TrendingShelf",
            EmbeddedResourcePath =
            "WorldTop10.Configuration.configPage.html",
            EnableInMainMenu = true,
            MenuIcon = "trending_up"
        };
    }
}
