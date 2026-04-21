using QuickRun.Integrations;
using QuickRun.Services;
using StardewModdingAPI;
using StardewModdingAPI.Events;

namespace QuickRun;

// ----------------------------
// Mod の入口処理
// - 設定読込
// - イベント登録
// - GMCM 登録
// - ダッシュ管理呼び出し
// ----------------------------
public sealed class ModEntry : Mod
{
    private ModConfig config = new();
    private DashManager? dashManager;
    private GmcmIntegration? gmcmIntegration;

    // ----------------------------
    // Mod 起動時の初期化を行う
    // ----------------------------
    public override void Entry(IModHelper helper)
    {
        this.config = helper.ReadConfig<ModConfig>();
        this.config.Normalize();

        DashEffectService dashEffectService = new(() => this.config);
        DashCollisionService dashCollisionService = new();
        BreakableWeedIdSet breakableWeedIdSet = new(helper);
        DashGrassService dashGrassService = new(breakableWeedIdSet);

        this.dashManager = new DashManager(
            () => this.config,
            dashEffectService,
            dashCollisionService,
            dashGrassService
        );

        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.GameLoop.SaveLoaded += this.OnSaveLoaded;
        helper.Events.GameLoop.ReturnedToTitle += this.OnReturnedToTitle;
        helper.Events.GameLoop.UpdateTicking += this.OnUpdateTicking;
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
    }

    // ----------------------------
    // GMCM を登録する
    // ----------------------------
    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        this.gmcmIntegration = new GmcmIntegration(
            this.Helper,
            this.ModManifest,
            this.Helper.Translation,
            () => this.config,
            value =>
            {
                value.Normalize();
                this.config = value;
            },
            this.ResetAllSettings,
            this.SaveAllSettings
        );

        this.gmcmIntegration.RegisterOrReload();
    }

    // ----------------------------
    // セーブ読込後に状態を初期化する
    // ----------------------------
    private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
    {
        this.dashManager?.Reset();
        this.gmcmIntegration?.RegisterOrReload();
    }

    // ----------------------------
    // タイトルへ戻ったときに状態を戻す
    // ----------------------------
    private void OnReturnedToTitle(object? sender, ReturnedToTitleEventArgs e)
    {
        this.dashManager?.Reset();
    }

    // ----------------------------
    // 更新前にダッシュ用の速度やスタンを適用する
    // ----------------------------
    private void OnUpdateTicking(object? sender, UpdateTickingEventArgs e)
    {
        this.dashManager?.OnUpdateTicking();
    }

    // ----------------------------
    // 更新後に衝突判定や演出更新を行う
    // ----------------------------
    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        this.dashManager?.OnUpdateTicked();
    }

    // ----------------------------
    // 設定を初期値へ戻す
    // ----------------------------
    private void ResetAllSettings()
    {
        this.config = new ModConfig();
        this.config.Normalize();
    }

    // ----------------------------
    // 設定を保存する
    // ----------------------------
    private void SaveAllSettings()
    {
        this.config.Normalize();
        this.Helper.WriteConfig(this.config);
    }
}
