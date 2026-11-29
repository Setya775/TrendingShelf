
using Newtonsoft.Json.Linq;
using MediaBrowser.Model.Dto;
using MediaBrowser.Model.Querying;

namespace WorldTop10;

public class ResultsHandler
{
    public QueryResult<BaseItemDto> GetResults(object payload)
    {
        try
        {
            string? userId = null;

            if (payload is JObject json)
            {
                userId = json["UserId"]?.ToString();
            }
            else if (payload != null)
            {
                userId = payload.GetType()
                .GetProperty("UserId")
                ?.GetValue(payload)
                ?.ToString();
            }

            if (!Guid.TryParse(userId, out var userGuid))
            {
                Console.WriteLine(
                    "[TrendingShelf] Não foi possível obter um UserId válido do payload.");

                return EmptyResult();
            }

            Console.WriteLine(
                "[TrendingShelf] Consultando ranking para o usuário.");

            var result = Plugin.Instance?.RankingService.GetResults(userGuid)
            ?? EmptyResult();

            Console.WriteLine(
                $"[TrendingShelf] Ranking entregue: {result.Items.Count} itens; total: {result.TotalRecordCount}");

            return result;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[TrendingShelf] Erro ao entregar ranking: {ex}");
            return EmptyResult();
        }
    }

    private static QueryResult<BaseItemDto> EmptyResult()
    {
        return new QueryResult<BaseItemDto>
        {
            Items = Array.Empty<BaseItemDto>(),
            TotalRecordCount = 0
        };
    }
}
