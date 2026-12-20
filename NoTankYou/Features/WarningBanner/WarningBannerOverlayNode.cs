using System.Linq;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Primitives;
using KamiToolKit.Services.Timelines;
using KamiToolKit.UI.Overlays.UiOverlay;
using KamiToolKit.UI.Nodes.Layout;
using NoTankYou.Classes;
using NoTankYou.Enums;

namespace NoTankYou.Features.WarningBanner;

public unsafe class WarningBannerOverlayNode : OverlayNode {
    public override OverlayLayer OverlayLayer => OverlayLayer.Background;

    private readonly ListNode<WarningInfo, WarningBannerListItemNode> bannerListNode;

    public required WarningBannerConfig Config { get; init; }

    public WarningBannerOverlayNode() {
        bannerListNode = new ListNode<WarningInfo, WarningBannerListItemNode> {
            ItemSpacing = 8.0f,
            Options = [],
            ScrollBarNode = {
                IsVisible = false,
            },
            ShowPlaceholderString = false,
        };
        bannerListNode.AttachNode(this);
        bannerListNode.RemoveNodeFlags(NodeFlags.HasCollision);

        bannerListNode.AddTimeline(new TimelineBuilder()
            .BeginFrameSet(1, 60)
            .AddLabel(1, 1, AtkTimelineJumpBehavior.Start, 0) // Label 1: Pulsing Animation
            .AddLabel(30, 0, AtkTimelineJumpBehavior.LoopForever, 1)
            .AddLabel(31, 2, AtkTimelineJumpBehavior.Start, 0) // Label 2: No Animation
            .AddLabel(60, 0, AtkTimelineJumpBehavior.LoopForever, 2)
            .EndFrameSet()
            .Build());

        OnEditComplete += UpdateSizePosition;
    }

    protected override void OnSizeChanged() {
        base.OnSizeChanged();

        bannerListNode.Size = Size;
    }

    protected override void OnUpdate() {
        if (System.ModuleManager.IsUnloading) return;

        EnableMoving = Config.EnableMoving;
        EnableResizing = Config.EnableResizing;

        Scale = new Vector2(Config.Scale, Config.Scale);

        var filteredWarning = System.WarningController.ActiveWarnings
            .Where(warning => !Config.DisabledModules.Contains(warning.SourceModule))
            .Where(warning => !Config.SoloMode || warning.SourceCharacter->ObjectIndex is 0)
            .ToList();

        switch (Config.DisplayMode) {
            case BannerDisplayMode.TopPriority when filteredWarning.Count is not 0:
                bannerListNode.Options = [filteredWarning.First()];
                break;

            case BannerDisplayMode.TopPriority when filteredWarning.Count is 0:
                bannerListNode.Options = [];
                break;

            case BannerDisplayMode.List:
                bannerListNode.Options = filteredWarning;
                break;
        }

        bannerListNode.Timeline?.PlayAnimation(Config.EnableAnimation ? 1 : 2);
    }

    private void UpdateSizePosition(NodeBase nodeBase) {
        Config.Position = Position;
        Config.Size = Size;
        Config.MarkDirty();
    }
}
