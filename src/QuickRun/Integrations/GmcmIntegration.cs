using StardewModdingAPI;

namespace QuickRun.Integrations;

// ----------------------------
// Generic Mod Config Menu 連携
// ----------------------------
internal sealed class GmcmIntegration
{
    private const string GmcmId = "spacechase0.GenericModConfigMenu";

    private readonly IModHelper helper;
    private readonly IManifest manifest;
    private readonly ITranslationHelper translation;
    private readonly Func<ModConfig> getConfig;
    private readonly Action<ModConfig> setConfig;
    private readonly Action resetAllSettings;
    private readonly Action saveAllSettings;

    public GmcmIntegration(
        IModHelper helper,
        IManifest manifest,
        ITranslationHelper translation,
        Func<ModConfig> getConfig,
        Action<ModConfig> setConfig,
        Action resetAllSettings,
        Action saveAllSettings)
    {
        this.helper = helper;
        this.manifest = manifest;
        this.translation = translation;
        this.getConfig = getConfig;
        this.setConfig = setConfig;
        this.resetAllSettings = resetAllSettings;
        this.saveAllSettings = saveAllSettings;
    }

    public void RegisterOrReload()
    {
        if (!this.helper.ModRegistry.IsLoaded(GmcmId))
        {
            return;
        }

        IGenericModConfigMenuApi? api = this.helper.ModRegistry.GetApi<IGenericModConfigMenuApi>(GmcmId);
        if (api is null)
        {
            return;
        }

        api.Unregister(this.manifest);
        api.Register(
            this.manifest,
            reset: this.resetAllSettings,
            save: this.saveAllSettings
        );

        this.AddGeneralOptions(api);
    }

    // ----------------------------
    // 通常設定を登録する
    // ----------------------------
    private void AddGeneralOptions(IGenericModConfigMenuApi api)
    {
        api.AddBoolOption(this.manifest, () => this.getConfig().ModEnabled, value => this.getConfig().ModEnabled = value, () => this.T("config.enabled.name"), () => this.T("config.enabled.description"));
        api.AddBoolOption(this.manifest, () => this.getConfig().EnableHorseDash, value => this.getConfig().EnableHorseDash = value, () => this.T("config.horse_dash.name"), () => this.T("config.horse_dash.description"));
        api.AddBoolOption(this.manifest, () => this.getConfig().DisableDashIndoors, value => this.getConfig().DisableDashIndoors = value, () => this.T("config.disable_indoors.name"), () => this.T("config.disable_indoors.description"));
        api.AddBoolOption(this.manifest, () => this.getConfig().EnableDashStartEffect, value => this.getConfig().EnableDashStartEffect = value, () => this.T("config.start_effect.name"), () => this.T("config.start_effect.description"));
        api.AddBoolOption(this.manifest, () => this.getConfig().BreakGrassWhileDashing, value => this.getConfig().BreakGrassWhileDashing = value, () => this.T("config.break_grass.name"), () => this.T("config.break_grass.description"));
        api.AddBoolOption(this.manifest, () => this.getConfig().EnableCrashStun, value => this.getConfig().EnableCrashStun = value, () => this.T("config.crash_stun.name"), () => this.T("config.crash_stun.description"));
        api.AddBoolOption(this.manifest, () => this.getConfig().EnableCrashShake, value => this.getConfig().EnableCrashShake = value, () => this.T("config.crash_shake.name"), () => this.T("config.crash_shake.description"));
        api.AddBoolOption(this.manifest, () => this.getConfig().EnableHoldDash, value => this.getConfig().EnableHoldDash = value, () => this.T("config.hold_dash.name"), () => this.T("config.hold_dash.description"));
        api.AddBoolOption(this.manifest, () => this.getConfig().EnableDoubleTapDash, value => this.getConfig().EnableDoubleTapDash = value, () => this.T("config.double_tap.name"), () => this.T("config.double_tap.description"));
        api.AddNumberOption(this.manifest, () => this.getConfig().DashChargeSeconds, value => this.getConfig().DashChargeSeconds = value, () => this.T("config.charge_seconds.name"), () => this.T("config.charge_seconds.description"), 0.10f, 3.00f, 0.05f);
        api.AddNumberOption(this.manifest, () => this.getConfig().DoubleTapWindowSeconds, value => this.getConfig().DoubleTapWindowSeconds = value, () => this.T("config.double_tap_window.name"), () => this.T("config.double_tap_window.description"), 0.08f, 0.60f, 0.01f);
        api.AddNumberOption(this.manifest, () => this.getConfig().DashSpeedMultiplier, value => this.getConfig().DashSpeedMultiplier = value, () => this.T("config.dash_speed.name"), () => this.T("config.dash_speed.description"), 1.00f, 4.00f, 0.05f);
        api.AddNumberOption(this.manifest, () => this.getConfig().HorseDashSpeedMultiplier, value => this.getConfig().HorseDashSpeedMultiplier = value, () => this.T("config.horse_speed.name"), () => this.T("config.horse_speed.description"), 1.00f, 4.00f, 0.05f);
        api.AddNumberOption(this.manifest, () => this.getConfig().CrashStunSeconds, value => this.getConfig().CrashStunSeconds = value, () => this.T("config.stun_seconds.name"), () => this.T("config.stun_seconds.description"), 0.10f, 2.00f, 0.05f);
        api.AddNumberOption(this.manifest, () => this.getConfig().CrashShakeSeconds, value => this.getConfig().CrashShakeSeconds = value, () => this.T("config.shake_seconds.name"), () => this.T("config.shake_seconds.description"), 0.00f, 1.00f, 0.02f);
    }

    private string T(string key)
    {
        return this.translation.Get(key).ToString();
    }
}
