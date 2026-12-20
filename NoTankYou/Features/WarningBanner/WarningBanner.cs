using System;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using KamiToolKit.UI.Overlays.UiOverlay;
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

    private OverlayController? overlayController;

    public WarningBannerConfig Config = null!;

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

    protected override async Task OnFeatureEnable() {
        var controller = new OverlayController();
        overlayController = controller;

        await IFramework.Get().Run(() => {
            controller.AddNode(new WarningBannerOverlayNode {
                Position = Config.Position,
                Size = Config.Size,
                Config = Config,
            });
        });

        await controller.EnableAsync();
    }

    protected override async Task OnFeatureDisable() {
        if (overlayController is not null) {
            await overlayController.DisposeAsync();
            overlayController = null;
        }
    }

    protected override void OnFeatureUpdate() {
        if (Config.SavePending) {
            IPluginLog.Get().Debug($"Saving {ModuleInfo.DisplayName} config");
            Task.Run(Config.Save);
        }
    }
}
