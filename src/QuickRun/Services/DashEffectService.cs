using Microsoft.Xna.Framework;
using StardewValley;

namespace QuickRun.Services;

// ----------------------------
// ダッシュ演出 / 衝突演出
// ----------------------------
internal sealed class DashEffectService
{
    private readonly Func<ModConfig> getConfig;
    private float shakeRemainingMs;

    public DashEffectService(Func<ModConfig> getConfig)
    {
        this.getConfig = getConfig;
    }

    // ----------------------------
    // ダッシュ開始演出を再生する
    // ----------------------------
    public void PlayDashStartEffect(Farmer player)
    {
        if (!this.getConfig().EnableDashStartEffect || player.currentLocation is null)
        {
            return;
        }

        Vector2 origin = player.getStandingPosition() + new Vector2(-32f, -64f);
        float layerDepth = this.GetPlayerLayerDepth(player, 8);

        player.currentLocation.localSound("daggerswipe");

        TemporaryAnimatedSprite spriteA = new(6, origin, Color.White * 0.75f, 8, Game1.random.Next(2) == 0, 40f)
        {
            motion = new Vector2(0f, -0.25f),
            scale = 0.75f,
            scaleChange = 0.02f,
            layerDepth = layerDepth,
        };

        TemporaryAnimatedSprite spriteB = new(6, origin + new Vector2(12f, 12f), Color.White * 0.45f, 8, Game1.random.Next(2) == 0, 50f)
        {
            motion = new Vector2(0f, -0.15f),
            scale = 0.55f,
            scaleChange = 0.02f,
            layerDepth = layerDepth,
        };

        player.currentLocation.temporarySprites.Add(spriteA);
        player.currentLocation.temporarySprites.Add(spriteB);
    }

    // ----------------------------
    // 壁衝突演出を再生する
    // ----------------------------
    public void PlayCrashEffect(Farmer player)
    {
        if (player.currentLocation is null)
        {
            return;
        }

        Vector2 head = player.getStandingPosition() + new Vector2(-24f, -96f);
        float layerDepth = this.GetPlayerLayerDepth(player, 12);

        player.currentLocation.playSound("thudStep");
        Rumble.rumbleAndFade(0.35f, 120f);

        for (int i = 0; i < 3; i++)
        {
            TemporaryAnimatedSprite star = new(10, head + new Vector2(Game1.random.Next(-16, 17), Game1.random.Next(-8, 9)), Color.Yellow * 0.9f, 8, Game1.random.Next(2) == 0, 45f)
            {
                motion = new Vector2(Game1.random.Next(-10, 11) * 0.05f, -0.20f - i * 0.03f),
                acceleration = new Vector2(0f, 0.01f),
                scale = 0.45f,
                scaleChange = 0.01f,
                layerDepth = layerDepth,
            };

            player.currentLocation.temporarySprites.Add(star);
        }

        if (this.getConfig().EnableCrashShake)
        {
            this.shakeRemainingMs = this.getConfig().CrashShakeSeconds * 1000f;
        }
    }

    // ----------------------------
    // 画面揺れを更新する
    // ----------------------------
    public void OnUpdateTicked(float elapsedMs)
    {
        if (this.shakeRemainingMs <= 0f)
        {
            return;
        }

        this.shakeRemainingMs -= elapsedMs;
        Game1.viewport.X += Game1.random.Next(-3, 4);
        Game1.viewport.Y += Game1.random.Next(-3, 4);
    }

    // ----------------------------
    // 内部状態を戻す
    // ----------------------------
    public void Reset()
    {
        this.shakeRemainingMs = 0f;
    }

    // ----------------------------
    // プレイヤー基準の描画奥行きを返す
    // ----------------------------
    private float GetPlayerLayerDepth(Farmer player, int offsetY)
    {
        return (player.StandingPixel.Y + offsetY) / 10000f;
    }
}
