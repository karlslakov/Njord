using System.Text.Json;
using Unicorn;

namespace Njord
{
    public partial class IncomeComponentBlueprint
    {
        private ResourceDict _income;
        public override void Parse(JsonElement json, StringRegistry stringRegistry)
        {
            _income = json.GetResourceDict(stringRegistry);
        }

        public override void ApplyToEntity(Entity entity)
        {
            EntityId resourceEntity = ResourceUtils.CreateStore(NjordGame.Instance, entity.Id, _income); // using NjordGame.Instance here is oof
            entity.Add(new IncomeComponent { ResourceEntity = resourceEntity });
        }
    }
    public partial class UpkeepComponentBlueprint
    {
        private ResourceDict _upkeep;
        public override void Parse(JsonElement json, StringRegistry stringRegistry)
        {
            _upkeep = json.GetResourceDict(stringRegistry);
        }

        public override void ApplyToEntity(Entity entity)
        {
            EntityId resourceEntity = ResourceUtils.CreateStore(NjordGame.Instance, entity.Id, _upkeep); // using NjordGame.Instance here is oof
            entity.Add(new UpkeepComponent { ResourceEntity = resourceEntity });
        }
    }
}
