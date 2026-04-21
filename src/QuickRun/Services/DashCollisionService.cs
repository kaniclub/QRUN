using Microsoft.Xna.Framework;
using StardewValley;

namespace QuickRun.Services;

// ----------------------------
// ダッシュ中の衝突判定
// ----------------------------
internal sealed class DashCollisionService
{
    // ----------------------------
    // 前方に障害物があるかを調べる
    // ----------------------------
    public bool IsFrontBlocked(Farmer player, int direction, int pixels)
    {
        if (player.currentLocation is null)
        {
            return false;
        }

        Rectangle probe = this.GetShiftedBoundingBox(player.GetBoundingBox(), direction, pixels);
        return player.currentLocation.isCollidingPosition(probe, Game1.viewport, isFarmer: true, 0, glider: false, player);
    }

    // ----------------------------
    // ダッシュ失敗として扱うかを判定する
    // ----------------------------
    public bool IsCrash(Farmer player, Vector2 preUpdatePosition, int direction)
    {
        Vector2 actualDelta = player.Position - preUpdatePosition;
        Vector2 forward = this.DirectionToUnitVector(direction);
        float actualForwardDistance = Vector2.Dot(actualDelta, forward);

        bool barelyMoved = actualForwardDistance <= 2f && actualDelta.LengthSquared() <= 16f;
        if (!barelyMoved)
        {
            return false;
        }

        return this.IsFrontBlocked(player, direction, 8);
    }

    // ----------------------------
    // 指定方向へ矩形をずらす
    // ----------------------------
    private Rectangle GetShiftedBoundingBox(Rectangle box, int direction, int pixels)
    {
        return direction switch
        {
            0 => new Rectangle(box.X, box.Y - pixels, box.Width, box.Height),
            1 => new Rectangle(box.X + pixels, box.Y, box.Width, box.Height),
            2 => new Rectangle(box.X, box.Y + pixels, box.Width, box.Height),
            3 => new Rectangle(box.X - pixels, box.Y, box.Width, box.Height),
            _ => box,
        };
    }

    // ----------------------------
    // 方向を単位ベクトルへ変換する
    // ----------------------------
    private Vector2 DirectionToUnitVector(int direction)
    {
        return direction switch
        {
            0 => new Vector2(0f, -1f),
            1 => new Vector2(1f, 0f),
            2 => new Vector2(0f, 1f),
            3 => new Vector2(-1f, 0f),
            _ => Vector2.Zero,
        };
    }
}
