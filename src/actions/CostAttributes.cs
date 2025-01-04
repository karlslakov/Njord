using System.Text.Json;
using Unicorn;

namespace Njord
{
    public partial class CostComponentBlueprint
    {
        private ResourceDict _cost;
        public override void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _cost = json.GetResourceDict(deps);
        }

        public override void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            EntityId resourceEntity = ResourceUtils.CreateStore(deps.Registry, entity, _cost);
            deps.Registry.AddComponent(entity, new CostComponent { ResourceEntity = resourceEntity });
        }
    }
}
