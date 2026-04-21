using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Buffs;

namespace QuickRun.Services;

// ----------------------------
// 自動ダッシュの状態管理本体
// - 直進チャージ
// - 同方向連打での即時ダッシュ
// - ダッシュ開始 / 停止
// - 壁衝突スタン
// - 草破壊と演出呼び出し
// ----------------------------
internal sealed class DashManager
{
    private const string DashBuffId = "kaniclub.QuickRun/Dash";

    private readonly Func<ModConfig> getConfig;
    private readonly DashEffectService dashEffectService;
    private readonly DashCollisionService dashCollisionService;
    private readonly DashGrassService dashGrassService;

    private DashPhase phase = DashPhase.Idle;
    private int chargingDirection = -1;
    private float chargingMs;
    private float stunRemainingMs;
    private int blockedDashTicks;
    private float appliedDashBuffSpeed;

    private Vector2 preUpdatePosition;
    private int attemptedDirection = -1;
    private bool attemptedDashMovement;

    private int previousSingleDirection = -1;
    private int lastReleasedDirection = -1;
    private float doubleTapRemainingMs;

    public DashManager(
        Func<ModConfig> getConfig,
        DashEffectService dashEffectService,
        DashCollisionService dashCollisionService,
        DashGrassService dashGrassService)
    {
        this.getConfig = getConfig;
        this.dashEffectService = dashEffectService;
        this.dashCollisionService = dashCollisionService;
        this.dashGrassService = dashGrassService;
    }

    // ----------------------------
    // 更新前の処理を行う
    // ----------------------------
    public void OnUpdateTicking()
    {
        if (!Context.IsWorldReady)
        {
            return;
        }

        ModConfig config = this.getConfig();
        Farmer player = Game1.player;
        float elapsedMs = this.GetElapsedMs();

        if (!config.ModEnabled || !this.CanRun(config, player))
        {
            this.ClearState(player);
            return;
        }

        int currentSingleDirection = this.GetCurrentSingleDirection(player);
        bool immediateDashTriggered = this.UpdateDoubleTapState(config, currentSingleDirection, elapsedMs);

        this.attemptedDashMovement = false;
        this.attemptedDirection = -1;

        if (this.phase == DashPhase.CrashStun)
        {
            this.ApplyCrashStun(player, elapsedMs);
            this.previousSingleDirection = currentSingleDirection;
            return;
        }

        if (this.phase == DashPhase.Dashing)
        {
            if (player.movementDirections.Count <= 0)
            {
                this.StopDash(player);
                this.previousSingleDirection = currentSingleDirection;
                return;
            }

            if (player.isRidingHorse() && !config.EnableHorseDash)
            {
                this.StopDash(player);
                this.previousSingleDirection = currentSingleDirection;
                return;
            }

            this.preUpdatePosition = player.Position;
            this.attemptedDirection = this.ResolveDashDirection(player);
            this.attemptedDashMovement = true;
            this.ApplyDashSpeedBuff(config, player);
            this.previousSingleDirection = currentSingleDirection;
            return;
        }

        if (!this.TryGetChargeDirection(player, out int direction))
        {
            this.ResetCharge();
            this.previousSingleDirection = currentSingleDirection;
            return;
        }

        if (player.isRidingHorse() && !config.EnableHorseDash)
        {
            this.ResetCharge();
            this.previousSingleDirection = currentSingleDirection;
            return;
        }

        if (config.EnableDoubleTapDash && immediateDashTriggered)
        {
            this.StartDash(player);
            this.preUpdatePosition = player.Position;
            this.attemptedDirection = direction;
            this.attemptedDashMovement = true;
            this.ApplyDashSpeedBuff(config, player);
            this.previousSingleDirection = currentSingleDirection;
            return;
        }

        if (!config.EnableHoldDash)
        {
            this.ResetCharge();
            this.previousSingleDirection = currentSingleDirection;
            return;
        }

        if (this.chargingDirection != direction)
        {
            this.chargingDirection = direction;
            this.chargingMs = 0f;
        }

        this.phase = DashPhase.Charging;
        this.chargingMs += elapsedMs;

        if (this.chargingMs >= config.DashChargeSeconds * 1000f)
        {
            this.StartDash(player);
            this.preUpdatePosition = player.Position;
            this.attemptedDirection = direction;
            this.attemptedDashMovement = true;
            this.ApplyDashSpeedBuff(config, player);
        }

        this.previousSingleDirection = currentSingleDirection;
    }

    // ----------------------------
    // 更新後の処理を行う
    // ----------------------------
    public void OnUpdateTicked()
    {
        if (!Context.IsWorldReady)
        {
            return;
        }

        ModConfig config = this.getConfig();
        Farmer player = Game1.player;
        float elapsedMs = this.GetElapsedMs();

        if (this.phase == DashPhase.Dashing && this.attemptedDashMovement)
        {
            if (this.dashCollisionService.IsCrash(player, this.preUpdatePosition, this.attemptedDirection))
            {
                this.blockedDashTicks++;
            }
            else
            {
                this.blockedDashTicks = 0;
            }

            if (this.blockedDashTicks >= 2)
            {
                this.HandleCrash(config, player);
                return;
            }

            if (config.BreakGrassWhileDashing)
            {
                this.dashGrassService.BreakGrassAlongMovement(player, this.preUpdatePosition, this.attemptedDirection);
            }
        }

        this.dashEffectService.OnUpdateTicked(elapsedMs);
    }

    // ----------------------------
    // 状態をすべて戻す
    // ----------------------------
    public void Reset()
    {
        if (Context.IsWorldReady)
        {
            this.ClearState(Game1.player);
            return;
        }

        this.phase = DashPhase.Idle;
        this.chargingDirection = -1;
        this.chargingMs = 0f;
        this.stunRemainingMs = 0f;
        this.blockedDashTicks = 0;
        this.preUpdatePosition = Vector2.Zero;
        this.attemptedDirection = -1;
        this.attemptedDashMovement = false;
        this.previousSingleDirection = -1;
        this.lastReleasedDirection = -1;
        this.doubleTapRemainingMs = 0f;
        this.appliedDashBuffSpeed = 0f;
        this.dashEffectService.Reset();
    }

    // ----------------------------
    // ダッシュを開始する
    // ----------------------------
    private void StartDash(Farmer player)
    {
        this.phase = DashPhase.Dashing;
        this.chargingDirection = -1;
        this.chargingMs = 0f;
        this.blockedDashTicks = 0;
        this.lastReleasedDirection = -1;
        this.doubleTapRemainingMs = 0f;
        this.dashEffectService.PlayDashStartEffect(player);
    }

    // ----------------------------
    // ダッシュを終了する
    // ----------------------------
    private void StopDash(Farmer player)
    {
        this.RemoveDashBuff(player);
        this.phase = DashPhase.Idle;
        this.chargingDirection = -1;
        this.chargingMs = 0f;
        this.blockedDashTicks = 0;
        this.attemptedDirection = -1;
        this.attemptedDashMovement = false;
    }

    // ----------------------------
    // 壁衝突時の処理を行う
    // ----------------------------
    private void HandleCrash(ModConfig config, Farmer player)
    {
        this.RemoveDashBuff(player);

        if (!config.EnableCrashStun)
        {
            this.StopDash(player);
            return;
        }

        this.phase = DashPhase.CrashStun;
        this.stunRemainingMs = config.CrashStunSeconds * 1000f;
        this.blockedDashTicks = 0;
        this.attemptedDirection = -1;
        this.attemptedDashMovement = false;

        player.movementDirections.Clear();
        player.Halt();

        this.dashEffectService.PlayCrashEffect(player);
    }

    // ----------------------------
    // スタン中の移動停止を適用する
    // ----------------------------
    private void ApplyCrashStun(Farmer player, float elapsedMs)
    {
        this.RemoveDashBuff(player);
        player.movementDirections.Clear();
        player.Halt();

        this.stunRemainingMs -= elapsedMs;
        if (this.stunRemainingMs <= 0f)
        {
            this.phase = DashPhase.Idle;
            this.stunRemainingMs = 0f;
        }
    }

    // ----------------------------
    // ダッシュ用の速度バフを適用する
    // ----------------------------
    private void ApplyDashSpeedBuff(ModConfig config, Farmer player)
    {
        float speedBonus = this.CalculateDashBuffSpeed(config, player);
        if (speedBonus <= 0.001f)
        {
            this.RemoveDashBuff(player);
            return;
        }

        if (player.hasBuff(DashBuffId) && Math.Abs(this.appliedDashBuffSpeed - speedBonus) < 0.01f)
        {
            return;
        }

        BuffEffects effects = new();
        effects.Speed.Value = speedBonus;

        Buff buff = new(
            id: DashBuffId,
            source: DashBuffId,
            duration: Buff.ENDLESS,
            effects: effects,
            displayName: "Quick Run")
        {
            visible = false,
        };

        player.applyBuff(buff);
        this.appliedDashBuffSpeed = speedBonus;
    }

    // ----------------------------
    // ダッシュ用の速度バフ量を計算する
    // ----------------------------
    private float CalculateDashBuffSpeed(ModConfig config, Farmer player)
    {
        float speedMultiplier = player.isRidingHorse()
            ? config.HorseDashSpeedMultiplier
            : config.DashSpeedMultiplier;

        if (speedMultiplier <= 1f)
        {
            return 0f;
        }

        float rawBaseSpeed = this.GetRawBaseSpeed(player);
        return Math.Max(0f, rawBaseSpeed * (speedMultiplier - 1f));
    }

    // ----------------------------
    // ダッシュ用の速度バフを外す
    // ----------------------------
    private void RemoveDashBuff(Farmer player)
    {
        if (player.hasBuff(DashBuffId))
        {
            player.buffs.Remove(DashBuffId);
        }

        this.appliedDashBuffSpeed = 0f;
    }

    // ----------------------------
    // 現在の基礎速度値を返す
    // ----------------------------
    private float GetRawBaseSpeed(Farmer player)
    {
        float otherBuffSpeed = player.buffs.Speed - this.appliedDashBuffSpeed;

        if (player.isRidingHorse())
        {
            return player.Speed
                + otherBuffSpeed
                + 4.6f
                + ((player.mount?.ateCarrotToday ?? false) ? 0.4f : 0f)
                + (player.stats.Get("Book_Horse") != 0 ? 0.5f : 0f);
        }

        return player.Speed
            + otherBuffSpeed
            + player.temporarySpeedBuff
            + (player.stats.Get("Book_Speed") != 0 ? 0.25f : 0f)
            + (player.stats.Get("Book_Speed2") != 0 ? 0.25f : 0f);
    }

    // ----------------------------
    // チャージ可能な直進入力かを判定する
    // ----------------------------
    private bool TryGetChargeDirection(Farmer player, out int direction)
    {
        direction = -1;

        if (player.movementDirections.Count != 1)
        {
            return false;
        }

        direction = player.movementDirections[0];
        return direction is >= 0 and <= 3;
    }

    // ----------------------------
    // 現在の単方向入力を返す
    // ----------------------------
    private int GetCurrentSingleDirection(Farmer player)
    {
        return this.TryGetChargeDirection(player, out int direction) ? direction : -1;
    }

    // ----------------------------
    // 同方向連打判定用の状態を更新する
    // - ニュートラルを挟んで同じ方向に入り直した時だけ即時ダッシュ候補にする
    // ----------------------------
    private bool UpdateDoubleTapState(ModConfig config, int currentSingleDirection, float elapsedMs)
    {
        if (!config.EnableDoubleTapDash)
        {
            this.lastReleasedDirection = -1;
            this.doubleTapRemainingMs = 0f;
            return false;
        }

        this.doubleTapRemainingMs = Math.Max(0f, this.doubleTapRemainingMs - elapsedMs);
        if (this.doubleTapRemainingMs <= 0f)
        {
            this.lastReleasedDirection = -1;
        }

        bool startedFromNeutral = this.previousSingleDirection < 0 && currentSingleDirection >= 0;
        bool releasedToNeutral = this.previousSingleDirection >= 0 && currentSingleDirection < 0;

        bool immediateDashTriggered = false;
        if (startedFromNeutral
            && this.doubleTapRemainingMs > 0f
            && this.lastReleasedDirection == currentSingleDirection)
        {
            immediateDashTriggered = true;
            this.lastReleasedDirection = -1;
            this.doubleTapRemainingMs = 0f;
        }

        if (releasedToNeutral)
        {
            this.lastReleasedDirection = this.previousSingleDirection;
            this.doubleTapRemainingMs = config.DoubleTapWindowSeconds * 1000f;
        }

        return immediateDashTriggered;
    }

    // ----------------------------
    // ダッシュ中の移動方向を解決する
    // ----------------------------
    private int ResolveDashDirection(Farmer player)
    {
        if (player.movementDirections.Count > 0)
        {
            int direction = player.movementDirections[0];
            if (direction is >= 0 and <= 3)
            {
                return direction;
            }
        }

        if (player.FacingDirection is >= 0 and <= 3)
        {
            return player.FacingDirection;
        }

        return this.attemptedDirection is >= 0 and <= 3 ? this.attemptedDirection : 2;
    }

    // ----------------------------
    // 現在の状態で処理を進めてよいかを判定する
    // ----------------------------
    private bool CanRun(ModConfig config, Farmer player)
    {
        if (Game1.activeClickableMenu is not null)
        {
            return false;
        }

        if (Game1.eventUp && !(Game1.CurrentEvent?.playerControlSequence ?? false))
        {
            return false;
        }

        if (!player.CanMove)
        {
            return false;
        }

        if (player.UsingTool)
        {
            return false;
        }

        if (player.IsSitting())
        {
            return false;
        }

        if (config.DisableDashIndoors && !(player.currentLocation?.IsOutdoors ?? false))
        {
            return false;
        }

        return true;
    }

    // ----------------------------
    // 必要なときだけ状態をまとめて戻す
    // ----------------------------
    private void ClearState(Farmer player)
    {
        if (this.phase == DashPhase.Idle
            && this.chargingDirection < 0
            && this.chargingMs <= 0f
            && this.stunRemainingMs <= 0f
            && this.blockedDashTicks == 0
            && this.attemptedDirection < 0
            && !this.attemptedDashMovement
            && this.previousSingleDirection < 0
            && this.lastReleasedDirection < 0
            && this.doubleTapRemainingMs <= 0f
            && this.appliedDashBuffSpeed <= 0f)
        {
            return;
        }

        this.RemoveDashBuff(player);
        this.phase = DashPhase.Idle;
        this.chargingDirection = -1;
        this.chargingMs = 0f;
        this.stunRemainingMs = 0f;
        this.blockedDashTicks = 0;
        this.preUpdatePosition = Vector2.Zero;
        this.attemptedDirection = -1;
        this.attemptedDashMovement = false;
        this.previousSingleDirection = -1;
        this.lastReleasedDirection = -1;
        this.doubleTapRemainingMs = 0f;
        this.dashEffectService.Reset();
    }

    // ----------------------------
    // チャージ状態だけを戻す
    // ----------------------------
    private void ResetCharge()
    {
        if (this.phase == DashPhase.Dashing || this.phase == DashPhase.CrashStun)
        {
            return;
        }

        this.phase = DashPhase.Idle;
        this.chargingDirection = -1;
        this.chargingMs = 0f;
    }

    // ----------------------------
    // 経過ミリ秒を返す
    // ----------------------------
    private float GetElapsedMs()
    {
        double ms = Game1.currentGameTime.ElapsedGameTime.TotalMilliseconds;
        if (ms <= 0)
        {
            return 16.6667f;
        }

        return (float)ms;
    }
}
