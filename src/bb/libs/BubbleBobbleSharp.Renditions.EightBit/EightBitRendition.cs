// 'Bubble Bobble - The Sharp Kind' - Andy Hawkins 2026.
// 'rebb64' - github.com/zaidka/rebb64.
// Bubble Bobble (C) Taito 1986. C64 conversion by Software Creations 1987.

using BubbleBobbleSharp.Abstractions.Renditions;
using BubbleBobbleSharp.Abstractions.Views;
using SharpKind.Abstraction.Renditions;

namespace BubbleBobbleSharp.Renditions.EightBit;

/// <summary>The 8-bit tier: the Commodore 64.</summary>
public sealed class EightBitRendition : IBbRendition
{
    public Rendition Rendition
        => Rendition.EightBit;

    public int ScreenWidth
        => 320;

    public int ScreenHeight
        => 200;

    public IReadOnlyList<int> WindowScales
        => [1, 2, 3, 4];

    public int DefaultWindowScale
        => 4;

    public IView<SidebarModel> CreateSidebarView(IViewSurface surface)
        => new SidebarView8Bit(surface);

    public IView<PlayfieldModel> CreatePlayfieldView(IViewSurface surface)
        => new PlayfieldView8Bit(surface);

    public IView<SpriteModel> CreateSpriteView(IViewSurface surface)
        => new SpriteView8Bit(surface);

    public IView<HudModel> CreateHudView(IViewSurface surface)
        => new HudView8Bit(surface);

    public IView<ObjectsModel> CreateObjectView(IViewSurface surface)
        => new ObjectView8Bit(surface);

    public IView<ItemsModel> CreateItemView(IViewSurface surface)
        => new ItemView8Bit(surface);

    public IView<EffectsModel> CreateEffectsView(IViewSurface surface)
        => new EffectsView8Bit(surface);

    public IView<RoomModel> CreateRoomView(IViewSurface surface)
        => new RoomView8Bit(surface);

    public IView<ExtendPicture> CreateExtendView(IViewSurface surface)
        => new ExtendView8Bit(surface);

    public IView<TitleModel> CreateTitleView(IViewSurface surface)
        => new TitleView8Bit(surface);

    public IView<BannerModel> CreateBannerView(IViewSurface surface)
        => new BannerView8Bit(surface);
}
