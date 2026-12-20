using System;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Layout;
using KamiToolKit.Core.Primitives;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Layout;
using NoTankYou.Classes;
using NoTankYou.Features.PartyList;
using NoTankYou.Features.WarningBanner;

namespace NoTankYou.CustomNodes;

public sealed class ModuleInfoNode : ResNode, ILayoutFiller {
    private const float HeaderSpacing = 4.0f;
    private const float ScrollAreaSpacing = 10.0f;

    public LayoutFill LayoutFill { get; set; } = LayoutFill.Both;

    private readonly TextNode selectOptionLabelNode;
    private readonly CenteredIconNode backgroundImageNode;
    private readonly CategoryTextNode moduleNameLabelNode;
    private readonly HorizontalLineNode headerSeparatorNode;
    private LoadedModule? currentModule;
    private NodeBase? currentNode;

    public ModuleInfoNode() {
        backgroundImageNode = new CenteredIconNode {
            Alpha = 0.075f,
            IsVisible = false,
        };
        backgroundImageNode.AttachNode(this);

        moduleNameLabelNode = new CategoryTextNode {
            AlignmentType = AlignmentType.Center,
            FontSize = 18,
            IsVisible = false,
        };
        moduleNameLabelNode.AttachNode(this);

        headerSeparatorNode = new HorizontalLineNode {
            Height = 4.0f,
            IsVisible = false,
        };
        headerSeparatorNode.AttachNode(this);

        selectOptionLabelNode = new TextNode {
            AlignmentType = AlignmentType.Center,
            LayoutFill = LayoutFill.Both,
            String = "Please select an option on the left",
        };
        selectOptionLabelNode.AttachNode(this);
    }

    protected override void OnSizeChanged() {
        base.OnSizeChanged();

        selectOptionLabelNode.Size = Size;
        backgroundImageNode.Size = Size;
        moduleNameLabelNode.Width = Width;
        headerSeparatorNode.Width = Width;
        UpdateCurrentNodeBounds();
    }

    public void SetModule(LoadedModule? module) {
        if (currentModule == module) return;

        currentNode?.Dispose();
        currentNode = null;
        currentModule = module;
        selectOptionLabelNode.IsVisible = module is null;
        moduleNameLabelNode.IsVisible = module is not null;
        headerSeparatorNode.IsVisible = module is not null;
        backgroundImageNode.IsVisible = module is not null && module.FeatureBase.ModuleInfo.IconId is not 0;

        if (module is null) return;

        moduleNameLabelNode.String = module.FeatureBase.ModuleInfo.DisplayName;
        backgroundImageNode.IconId = module.FeatureBase.ModuleInfo.IconId;
        currentNode = module.FeatureBase switch {
            ModuleBase moduleBase => CreateModuleConfigNode(moduleBase),
            PartyList partyList => new PartyListConfigNode(partyList),
            WarningBanner warningBanner => new WarningBannerConfigNode(warningBanner),
            _ => null,
        };
        if (currentNode is null) return;

        UpdateCurrentNodeBounds();
        currentNode.AttachNode(this);
    }

    private static NodeBase CreateModuleConfigNode(ModuleBase module) {
        var contentBuilder = new NodeBuilder<VerticalListNode>();
        module.BuildConfigurationUi(contentBuilder);

        var contentNode = contentBuilder.Build();
        contentNode.ItemSpacing = 2.0f;
        contentNode.FitContents = true;

        return new ScrollingNode<VerticalListNode>(contentNode) {
            AutoHideScrollBar = true,
        };
    }

    private void UpdateCurrentNodeBounds() {
        if (currentNode is null) return;

        var contentOffset = moduleNameLabelNode.Height + HeaderSpacing;
        headerSeparatorNode.Position = new Vector2(0.0f, contentOffset - headerSeparatorNode.Height);
        currentNode.Position = new Vector2(0.0f, contentOffset + ScrollAreaSpacing);
        currentNode.Size = new Vector2(Width, Math.Max(0.0f, Height - contentOffset - ScrollAreaSpacing));
    }

    public void Update() {
        if (currentNode is UpdatableNode { IsVisible: true } updatableNode) {
            updatableNode.Update();
        }
    }
}
