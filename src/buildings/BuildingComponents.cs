using System.Text.Json;
using Unicorn;

namespace Njord
{
    public partial class IncomeComponentBlueprint
    {
        private ResourceDict _income;
        public override void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _income = json.GetResourceDict(deps);
        }

        public override void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            EntityId resourceEntity = ResourceUtils.CreateStore(deps.Registry, entity, _income);
            deps.Registry.AddComponent(entity, new IncomeComponent { ResourceEntity = resourceEntity });
        }
    }
    public partial class UpkeepComponentBlueprint
    {
        private ResourceDict _upkeep;
        public override void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _upkeep = json.GetResourceDict(deps);
        }

        public override void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            EntityId resourceEntity = ResourceUtils.CreateStore(deps.Registry, entity, _upkeep);
            deps.Registry.AddComponent(entity, new UpkeepComponent { ResourceEntity = resourceEntity });
        }
    }

    public partial struct IncomeComponent : IHaveResourcesComponent
    {
        EntityId IHaveResourcesComponent.ResourceEntity => ResourceEntity;
    }

    public partial struct UpkeepComponent : IHaveResourcesComponent
    {
        EntityId IHaveResourcesComponent.ResourceEntity => ResourceEntity;
    }
}
