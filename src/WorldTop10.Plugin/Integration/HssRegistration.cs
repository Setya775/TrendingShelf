using System.Reflection;
using System.Runtime.Loader;
using Newtonsoft.Json.Linq;

namespace WorldTop10.Integration;

public static class HssRegistration
{
    public static void Register()
    {
        Assembly? hssAssembly = AssemblyLoadContext.All
            .SelectMany(context => context.Assemblies)
            .FirstOrDefault(assembly =>
                assembly.FullName?.Contains("HomeScreenSections") == true);

        if (hssAssembly == null)
        {
            Console.WriteLine("[TrendingShelf] HSS não encontrado.");
            return;
        }

        Type? interfaceType = hssAssembly.GetType(
            "Jellyfin.Plugin.HomeScreenSections.PluginInterface");

        MethodInfo? registerMethod = interfaceType?.GetMethod(
            "RegisterSection",
            BindingFlags.Public | BindingFlags.Static);

        if (registerMethod == null)
        {
            Console.WriteLine("[TrendingShelf] RegisterSection não encontrado.");
            return;
        }

        JObject payload = new()
        {
            ["id"] = "a91f3e8a-7b42-4c19-9d65-2f8b6e1a503c",
            ["displayText"] = "TrendingShelf",
            ["limit"] = 1,
            ["route"] = "home",
            ["additionalData"] = "",
            ["resultsAssembly"] = Assembly.GetExecutingAssembly().FullName,
            ["resultsClass"] = "WorldTop10.ResultsHandler",
            ["resultsMethod"] = "GetResults"
        };
    try
    {
        registerMethod.Invoke(null, new object?[] { payload });
        Console.WriteLine("[TrendingShelf] Seção registrada no HSS.");
    }
    catch (Exception ex)
    {
	Console.WriteLine(
	    $"[TrendingShelf] Falha ao registrar seção no HSS: {ex}");
    }
    }
}
