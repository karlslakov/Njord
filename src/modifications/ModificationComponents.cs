using Unicorn;

namespace Njord
{
    public interface IModificationComponent : IComponent
    {
        Modifiers Mods { get; }
    }

    public interface IPerResourceModificationComponent : IComponent
    {
        EntityId ResourceEntity { get; }
    }

    public partial struct IncomeModifierComponent : IModificationComponent
    {
        readonly Modifiers IModificationComponent.Mods => Mods;
    }

    public partial struct IncomeModifierByResourceComponent : IPerResourceModificationComponent
    {
        EntityId IPerResourceModificationComponent.ResourceEntity => ResourceEntity;
    }

    public partial struct UpkeepModfierComponent : IModificationComponent
    {
        Modifiers IModificationComponent.Mods => Mods;
    }
    public partial struct UpkeepModifierByResourceComponent : IPerResourceModificationComponent
    {
        EntityId IPerResourceModificationComponent.ResourceEntity => ResourceEntity;
    }
    public partial struct ConstructionTimeDistPenaltyModComponent : IModificationComponent
    {
        Modifiers IModificationComponent.Mods => Mods;
    }
    public partial struct ConstructionTimeModComponent : IModificationComponent
    {
        Modifiers IModificationComponent.Mods => Mods;
    }
}
