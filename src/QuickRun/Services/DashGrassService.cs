using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.TerrainFeatures;
using SObject = StardewValley.Object;

namespace QuickRun.Services;

// ----------------------------
// ダッシュ中の草破壊処理
// ----------------------------
internal sealed class DashGrassService
{
    private readonly BreakableWeedIdSet breakableWeedIdSet;

    public DashGrassService(BreakableWeedIdSet breakableWeedIdSet)
    {
        this.breakableWeedIdSet = breakableWeedIdSet;
    }

    // ----------------------------
    // 移動で通過した範囲の草を破壊する
    // ----------------------------
    public void BreakGrassAlongMovement(Farmer player, Vector2 previousPosition, int direction)
    {
        if (player.currentLocation is null)
        {
            return;
        }

        if (player.Position == previousPosition)
        {
            return;
        }

        GameLocation location = player.currentLocation;
        Rectangle sweep = this.GetSweepProbe(player, previousPosition, direction);
        int startX = sweep.Left / 64;
        int endX = (sweep.Right - 1) / 64;
        int startY = sweep.Top / 64;
        int endY = (sweep.Bottom - 1) / 64;

        for (int y = startY; y <= endY; y++)
        {
            for (int x = startX; x <= endX; x++)
            {
                Vector2 tile = new(x, y);
                this.TryBreakTerrainGrass(location, tile);
                this.TryBreakWeedObject(location, player, tile);
            }
        }
    }

    // ----------------------------
    // TerrainFeature の草を破壊する
    // ----------------------------
    private void TryBreakTerrainGrass(GameLocation location, Vector2 tile)
    {
        if (!location.terrainFeatures.TryGetValue(tile, out TerrainFeature? terrainFeature))
        {
            return;
        }

        if (terrainFeature is not Grass grass)
        {
            return;
        }

        bool removed = grass.reduceBy(1, showDebris: true);
        if (removed || grass.numberOfWeeds.Value <= 0)
        {
            location.terrainFeatures.Remove(tile);
        }
    }

    // ----------------------------
    // objects に置かれた雑草オブジェクトを破壊する
    // ----------------------------
    private void TryBreakWeedObject(GameLocation location, Farmer player, Vector2 tile)
    {
        if (!location.objects.TryGetValue(tile, out SObject? obj))
        {
            return;
        }

        if (!this.breakableWeedIdSet.Contains(obj.QualifiedItemId))
        {
            return;
        }

        obj.cutWeed(player);

        if (obj.IsSpawnedObject)
        {
            location.numberOfSpawnedObjectsOnMap--;
        }

        location.objects.Remove(tile);
        Game1.stats.WeedsEliminated++;
    }

    // ----------------------------
    // 移動で通過した範囲を少し前方へ伸ばした矩形を返す
    // ----------------------------
    private Rectangle GetSweepProbe(Farmer player, Vector2 previousPosition, int direction)
    {
        Rectangle currentBox = player.GetBoundingBox();
        Vector2 delta = player.Position - previousPosition;
        Rectangle previousBox = new(
            currentBox.X - (int)delta.X,
            currentBox.Y - (int)delta.Y,
            currentBox.Width,
            currentBox.Height);

        Rectangle sweep = Rectangle.Union(previousBox, currentBox);
        int forwardPadding = player.isRidingHorse() ? 20 : 12;
        int sidePadding = player.isRidingHorse() ? 10 : 6;
        sweep.Inflate(sidePadding, sidePadding);

        return direction switch
        {
            0 => new Rectangle(sweep.X, sweep.Y - forwardPadding, sweep.Width, sweep.Height + forwardPadding),
            1 => new Rectangle(sweep.X, sweep.Y, sweep.Width + forwardPadding, sweep.Height),
            2 => new Rectangle(sweep.X, sweep.Y, sweep.Width, sweep.Height + forwardPadding),
            3 => new Rectangle(sweep.X - forwardPadding, sweep.Y, sweep.Width + forwardPadding, sweep.Height),
            _ => sweep,
        };
    }
}
