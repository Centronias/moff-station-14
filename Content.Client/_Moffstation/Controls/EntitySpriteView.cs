using Content.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._Moffstation.Controls;

/// A <see cref="SpriteView"/> which tells the UI which entity it's showing.
public sealed partial class EntitySpriteView : SpriteView, IEntityControl
{
    public EntityUid? UiEntity
    {
        get;
        set
        {
            field = value;
            SetEntity(value);
        }
    }
}
