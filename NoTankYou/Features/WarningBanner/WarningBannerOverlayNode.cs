using System.Linq;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Primitives;
using KamiToolKit.Services.Timelines;
using KamiToolKit.UI.Overlays.UiOverlay;
using KamiToolKit.UI.Nodes.Layout;
using NoTankYou.Enums;

namespace NoTankYou.Features.WarningBanner;

public unsafe class WarningBannerOverlayNode : OverlayNode {
    public override OverlayLayer OverlayLayer => OverlayLayer.Background;

    private readonly VerticalListNode bannerListNode;
    private readonly WarningBannerListItemNode[] bannerNodes;
    private Vector2 lastBannerListSize;
    private bool hasInitializedPosition;

    public required WarningBannerConfig Config { get; init; }

    public WarningBannerOverlayNode() {
        bannerListNode = new VerticalListNode {
            ItemSpacing = 8.0f,
            FitContents = true,
            StretchWidth = true,
        };
        bannerListNode.AttachNode(this);
        bannerListNode.RemoveNodeFlags(NodeFlags.HasCollision);

        bannerNodes = [
            .. Enumerable.Range(0, 8)
                .Select(_ => new WarningBannerListItemNode {
                    Height = WarningBannerListItemNode.ItemHeight,
                    IsVisible = false,
                }),
        ];
        bannerListNode.AddNode(bannerNodes);

        bannerListNode.AddTimeline(new TimelineBuilder()
            .BeginFrameSet(1, 60)
            .AddLabel(1, 1, AtkTimelineJumpBehavior.Start, 0) // Label 1: Pulsing Animation
            .AddLabel(30, 0, AtkTimelineJumpBehavior.LoopForever, 1)
            .AddLabel(31, 2, AtkTimelineJumpBehavior.Start, 0) // Label 2: No Animation
            .AddLabel(60, 0, AtkTimelineJumpBehavior.LoopForever, 2)
            .EndFrameSet()
            .Build());

        bannerListNode.OnEditComplete += UpdatePosition;
    }

    protected override void OnUpdate() {
        if (System.ModuleManager.IsUnloading) return;

        if (!hasInitializedPosition) {
            bannerListNode.Position = Config.Position;
            hasInitializedPosition = true;
        }

        bannerListNode.Width = Config.Width;
        bannerListNode.Scale = new Vector2(Config.Scale, Config.Scale);

        var filteredWarnings = System.WarningController.ActiveWarnings
            .Where(warning => !Config.DisabledModules.Contains(warning.SourceModule))
            .Where(warning => !Config.SoloMode || warning.SourceCharacter->ObjectIndex is 0)
            .ToList();

        var warningsByPlayer = filteredWarnings
            .GroupBy(warning => warning.SourceCharacter->ObjectIndex)
            .Select(playerWarnings => playerWarnings.OrderByDescending(warning => warning.Priority).First())
            .OrderByDescending(warning => warning.Priority)
            .ToList();

        var warningsToDisplay = Config.DisplayMode switch {
            BannerDisplayMode.TopPriority => warningsByPlayer.Take(1).ToArray(),
            BannerDisplayMode.List when System.WarningController.SampleModeEnabled => filteredWarnings.Take(8).ToArray(),
            BannerDisplayMode.List => warningsByPlayer.Take(8).ToArray(),
            _ => [],
        };

        for (var index = 0; index < bannerNodes.Length; index++) {
            var warning = index < warningsToDisplay.Length ? warningsToDisplay[index] : null;
            bannerNodes[index].ItemData = warning;
            if (warning is not null) {
                bannerNodes[index].Refresh();
            }
        }

        bannerListNode.UpdateLayout();
        UpdateMovingBounds();
        bannerListNode.Timeline?.PlayAnimation(Config.EnableAnimation ? 1 : 2);
    }

    private void UpdateMovingBounds() {
        if (bannerListNode.Size != lastBannerListSize && bannerListNode.EnableMoving) {
            bannerListNode.EnableMoving = false;
        }

        lastBannerListSize = bannerListNode.Size;

        if (bannerListNode.EnableMoving != Config.EnableMoving) {
            bannerListNode.EnableMoving = Config.EnableMoving;
        }
    }

    private void UpdatePosition(NodeBase nodeBase) {
        Config.Position = bannerListNode.Position;
        Config.MarkDirty();
    }
}
