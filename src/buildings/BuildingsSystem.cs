using Unicorn;

namespace Njord
{
    public class BuildingsSystem : NjordSystem
    {
        private Dictionary<AssetID, EntityId> _dummyBuildings;

        public override void Start(NjordGame game)
        {
            _dummyBuildings = new Dictionary<AssetID, EntityId>();

            var blueprints = game.Assets.FindAssetsOfType<EntityBlueprint>();
            foreach (var blueprint in blueprints)
            {
                if (blueprint.TryFindSchema<BuildingComponentBlueprint>(out _))
                {
                    _dummyBuildings.Add(blueprint.AssetID, blueprint.CreateEntity(game));
                }
            }
        }

        private static void AccumulateResourcesWithMods<TBase, TGlobalMods, TPerResourceMods>(NjordGame game, EntityId entity, MapPosition position, PlayerID player, ResourceDict accumulateTo)
            where TBase : unmanaged, IHaveResourcesComponent
            where TGlobalMods : unmanaged, IModificationComponent
            where TPerResourceMods : unmanaged, IPerResourceModificationComponent
        {
            if (!game.Registry.HasComponent<TBase>(entity))
                return;


            using (Pool<PerResourceMods>.Use(out var perResourceMods))
            {
                var query = game.QueryMods().ByPlayer(player).ByPosition(position);

                query.AggregateByResource<TPerResourceMods>(perResourceMods);

                foreach (var kvp in perResourceMods)
                {
                    accumulateTo[kvp.Key] = kvp.Value.AddMod;
                }

                Modifiers globalMods = query.Aggregate<TGlobalMods>(); // don't care about a "global additive" +1 to every resource? too insane
                TBase baseComponent = game.Registry.GetComponent<TBase>(entity);
                var iter = game.IterateEntityList<ResourceStoreChildComponent>(baseComponent.ResourceEntity);

                while (iter.NextC(out _, out ResourceStoreChildComponent storeComponent))
                {
                    if (!accumulateTo.TryGetValue(storeComponent.Resource, out Fix64 val))
                    {
                        val = Fix64.Zero;
                    }

                    if (!perResourceMods.TryGetValue(storeComponent.Resource, out Modifiers mods))
                    {
                        accumulateTo[storeComponent.Resource] = val + storeComponent.Amount * globalMods.MulMod;
                        continue;
                    }

                    // global mods and per resource mod stack additively or multiplicatively?
                    accumulateTo[storeComponent.Resource] = val + storeComponent.Amount * (mods.MulMod * globalMods.MulMod); // add mods were done earlier
                }
            }
        }

        public static void ProjectIncomeUpkeep(NjordGame game, AssetID building, MapPosition position, PlayerID player, ResourceDict outIncome, ResourceDict outUpkeep)
        {
            EntityId buildingEntity = game.GetService<BuildingsSystem>()._dummyBuildings[building];

            AccumulateResourcesWithMods<IncomeComponent, IncomeModifierComponent, IncomeModifierByResourceComponent>(game, buildingEntity, position, player, outIncome);
        }

    }
}
