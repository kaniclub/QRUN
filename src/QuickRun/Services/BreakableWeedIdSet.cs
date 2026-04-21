using StardewModdingAPI;

namespace QuickRun.Services;

// ----------------------------
// ダッシュ中に破壊してよい雑草オブジェクトID一覧
// ----------------------------
internal sealed class BreakableWeedIdSet
{
    private readonly HashSet<string> qualifiedItemIds;

    public BreakableWeedIdSet(IModHelper helper)
    {
        BreakableWeedIdData? data = helper.Data.ReadJsonFile<BreakableWeedIdData>("assets/breakable-weed-ids.json");
        this.qualifiedItemIds = data?.QualifiedItemIds?
            .Where(static id => !string.IsNullOrWhiteSpace(id))
            .Select(static id => id.Trim())
            .ToHashSet(StringComparer.Ordinal)
            ?? new HashSet<string>(StringComparer.Ordinal);
    }

    // ----------------------------
    // 破壊対象の雑草オブジェクトIDかを返す
    // ----------------------------
    public bool Contains(string? qualifiedItemId)
    {
        return qualifiedItemId is not null && this.qualifiedItemIds.Contains(qualifiedItemId);
    }

    private sealed class BreakableWeedIdData
    {
        public List<string>? QualifiedItemIds { get; set; }
    }
}
