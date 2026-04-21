using System;

namespace QuickRun;

internal sealed class ModConfig
{
    // ----------------------------
    // Mod 全体の有効 / 無効
    // ----------------------------
    public bool ModEnabled { get; set; } = true;

    // ----------------------------
    // 馬ダッシュ有効 / 無効
    // ----------------------------
    public bool EnableHorseDash { get; set; } = true;

    // ----------------------------
    // ダッシュ開始時の演出
    // ----------------------------
    public bool EnableDashStartEffect { get; set; } = true;

    // ----------------------------
    // 屋内ではダッシュしない
    // ----------------------------
    public bool DisableDashIndoors { get; set; } = true;

    // ----------------------------
    // ダッシュ中に草を破壊する
    // ----------------------------
    public bool BreakGrassWhileDashing { get; set; } = false;

    // ----------------------------
    // 壁衝突時のスタン
    // ----------------------------
    public bool EnableCrashStun { get; set; } = true;

    // ----------------------------
    // 壁衝突時の画面揺れ
    // ----------------------------
    public bool EnableCrashShake { get; set; } = true;

    // ----------------------------
    // 長押しでダッシュする
    // ----------------------------
    public bool EnableHoldDash { get; set; } = true;

    // ----------------------------
    // 同方向連打で即時ダッシュ
    // ----------------------------
    public bool EnableDoubleTapDash { get; set; } = false;

    // ----------------------------
    // ダッシュ発動までの時間（秒）
    // ----------------------------
    public float DashChargeSeconds { get; set; } = 1.00f;

    // ----------------------------
    // 同方向連打の入力猶予時間（秒）
    // ----------------------------
    public float DoubleTapWindowSeconds { get; set; } = 0.05f;

    // ----------------------------
    // 徒歩ダッシュ倍率
    // - 通常速度の何倍で移動するか
    // ----------------------------
    public float DashSpeedMultiplier { get; set; } = 1.75f;

    // ----------------------------
    // 馬ダッシュ倍率
    // - 通常速度の何倍で移動するか
    // ----------------------------
    public float HorseDashSpeedMultiplier { get; set; } = 1.5f;

    // ----------------------------
    // 壁衝突後のスタン時間（秒）
    // ----------------------------
    public float CrashStunSeconds { get; set; } = 0.3f;

    // ----------------------------
    // 壁衝突時の画面揺れ時間（秒）
    // ----------------------------
    public float CrashShakeSeconds { get; set; } = 0.16f;

    // ----------------------------
    // デバッグモード
    // ----------------------------
    public bool DebugMode { get; set; } = false;

    // ----------------------------
    // 想定外値の補正を行う
    // ----------------------------
    public void Normalize()
    {
        this.DashChargeSeconds = Math.Clamp(this.DashChargeSeconds, 0.10f, 3.00f);
        this.DoubleTapWindowSeconds = Math.Clamp(this.DoubleTapWindowSeconds, 0.01f, 0.60f);
        this.DashSpeedMultiplier = Math.Clamp(this.DashSpeedMultiplier, 1.00f, 4.00f);
        this.HorseDashSpeedMultiplier = Math.Clamp(this.HorseDashSpeedMultiplier, 1.00f, 4.00f);
        this.CrashStunSeconds = Math.Clamp(this.CrashStunSeconds, 0.10f, 2.00f);
        this.CrashShakeSeconds = Math.Clamp(this.CrashShakeSeconds, 0.00f, 1.00f);
    }
}
