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
                if (blueprint.TryFindSchema<BuildingComponentBlueprint>(out var _))
                {
                    EntityId actionEntity = game.Registry.CreateEntity();
                    game.Registry.AddComponent(actionEntity, new ActionComponent { });
                    game.Registry.AddComponent(actionEntity, new BuildBuildingActionComponent { Building = blueprint.AssetNameID });

                    if (blueprint.TryFindSchema<CostComponentBlueprint>(out var costSchema))
                    {
                        costSchema.ApplyToEntity(game.Registry.Get(actionEntity));
                    }
                }
            }
        }

        public static unsafe void ValidateAction(NjordGame game, EntityId actionEntity, PlayerID asPlayer, in ActionTargets targets)
        {


        }
        public static unsafe void ExecuteAction(NjordGame game, EntityId actionEntity, PlayerID asPlayer, in ActionTargets targets)
        {
            EntityId playerEntity = game.Dependencies.Get<PlayerSystem>().GetPlayer(asPlayer);
            PlayerComponent* player = game.Registry.GetComponentPtr<PlayerComponent>(playerEntity);


            if (game.Registry.HasComponent<BuildBuildingActionComponent>(actionEntity))
            {
                BuildBuilding(game, actionEntity, asPlayer, targets);
            }
           
            if (game.Registry.HasComponent<CostComponent>(actionEntity))
            {
                CostComponent costComponent = game.Registry.GetComponent<CostComponent>(actionEntity);
                ResourceUtils.RemoveResources(game, player->ResourceEntity, costComponent.ResourceEntity);
            }

            game.SetDirty();
        }

        private static unsafe void BuildBuilding(NjordGame game, EntityId actionEntity, PlayerID asPlayer, in ActionTargets targets)
        {
            var actionComponent = game.Registry.GetComponent<BuildBuildingActionComponent>(actionEntity);

            EntityId buildingEntity = game.CreateEntity(actionComponent.Building);
            game.Registry.AddComponent(buildingEntity, new OwnedByPlayerComponent { Owner = asPlayer });
            game.Registry.AddComponent(buildingEntity, new MapPositionComponent { Position = targets[0] });
        }
    }
}
