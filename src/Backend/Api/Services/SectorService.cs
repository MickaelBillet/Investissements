using InvestissementsDashboard.Shared;
using InvestissementsDashboard.Shared.Models;

namespace InvestissementsDashboard.Api.Services;

internal sealed class SectorService(IAssetsService assetsService) : ISectorService
{
    public async Task<IReadOnlyList<DistributionDto>> GetDistributionAsync(
        string assetClass, CancellationToken ct = default)
    {
        var assetsTask   = assetsService.GetAllAsync(ct);
        var typeRefTask  = assetsService.GetAssetTypeReferenceAsync(ct);
        await Task.WhenAll(assetsTask, typeRefTask);

        var assets = await assetsTask;
        var eligibleAssetTypes = (await typeRefTask)
            .Where(t => t.GeoSectorEligible)
            .Select(t => t.Name)
            .ToHashSet();

        var sectorMap = new Dictionary<string, decimal>();

        foreach (var asset in assets)
        {
            if (asset.AssetClass != assetClass) continue;
            if (!eligibleAssetTypes.Contains(asset.AssetType)) continue;
            if (asset.CurrentTotal is not > 0m) continue;

            // A fund lists several sectors ("Technology : 27% - Financial : 27%"): its value is split
            // across them; a single-sector asset counts for 100 % of its value.
            foreach (var (sector, pct) in SectorParser.Parse(asset.Sector))
            {
                sectorMap.TryAdd(sector, 0m);
                sectorMap[sector] += asset.CurrentTotal.Value * pct;
            }
        }

        var total = sectorMap.Values.Sum();

        return sectorMap
            .Select(kv => new DistributionDto(
                Id               : null,
                Name             : kv.Key,
                CurrentTotal     : Math.Round(kv.Value, 2),
                WeightInPortfolio: total > 0m
                    ? Math.Round(kv.Value / total * 100m, 2)
                    : 0m))
            .OrderByDescending(d => d.CurrentTotal)
            .ToArray();
    }
}
