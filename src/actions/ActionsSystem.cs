using Unicorn;

namespace Njord
{
    public class ActionsSystem : NjordSystem
    {
        public override void Start(NjordGame game)
        {
            var blueprints = game.Assets.FindAssetsOfType<EntityBlueprint>();

            foreach (var blueprint in blueprints)
            {
                if (blueprint.TryFindSchema<BuildingAttributesBlueprint>(out var _))
                {
                    EntityId actionEntity = game.Registry.CreateEntity();
                    game.Registry.AddComponent(actionEntity, new ActionComponent { });
                    
                    if (blueprint.TryFindSchema<CostComponentBlueprint>(out var costSchema))
                    {
                        costSchema.ApplyToEntity(game.Registry.Get(actionEntity));
                    }
                }
            }
        }
    }
}
