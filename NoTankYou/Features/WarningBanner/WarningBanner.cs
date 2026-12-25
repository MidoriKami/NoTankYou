using System;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using KamiToolKit.Core.Extensions;
using NoTankYou.Classes;
using NoTankYou.Enums;

namespace NoTankYou.Features.WarningBanner;

public class WarningBanner : FeatureBase {
    public override ModuleInfo ModuleInfo => new() {
        DisplayName = "Warning Banner",
        FileName = "BannerDisplay",
        IconId = 0,
        Type = ModuleType.WarningDisplays,
    };

    public WarningBannerConfig Config = null!;
    private WarningBannerOverlayNode? overlayNode;

    public static WarningBannerConfig? WarningBannerConfig { get; private set; }

    protected override async Task OnFeatureLoad() {
        Config = await Utilities.Config.LoadCharacterConfig<WarningBannerConfig>($"{ModuleInfo.FileName}.config.json");
        if (Config is null) throw new Exception("Failed to load config file");

        Config.FileName = ModuleInfo.FileName;
        WarningBannerConfig = Config;
    }

    protected override Task OnFeatureUnload() {
        Config = null!;
        WarningBannerConfig = null;

        return Task.CompletedTask;
    }

    protected override async Task OnFeatureEnable()
        => await INativeOverlayProvider.Get().AddNodeAsync(() => overlayNode = new WarningBannerOverlayNode { Config = Config }, 4);

    protected override async Task OnFeatureDisable()
        => await INativeOverlayProvider.Get().DisposeNodeAsync(overlayNode, 4);

    protected override void OnFeatureUpdate() {
        if (Config.SavePending) {
            IPluginLog.Get().Debug($"Saving {ModuleInfo.DisplayName} config");
            Task.Run(Config.Save);
        }
    }
}
