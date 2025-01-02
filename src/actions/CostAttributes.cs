using System.Text.Json;
using Unicorn;

namespace Njord
{
    public partial class CostComponentBlueprint
    {
        private ResourceDict _cost;
        public override void Parse(JsonElement json, StringRegistry stringRegistry)
        {
            _cost = json.GetResourceDict(stringRegistry);
        }

        public override void ApplyToEntity(Entity entity)
        {
            EntityId resourceEntity = ResourceUtils.CreateStore(NjordGame.Instance, entity.Id, _cost); // using NjordGame.Instance here is oof
            entity.Add(new CostComponent { ResourceEntity = resourceEntity });
        }
    }
}
