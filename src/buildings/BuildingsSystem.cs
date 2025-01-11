using Unicorn;

namespace Njord
{
    public class BuildingsSystem : NjordSystem
    {
        private Dictionary<AssetID, EntityId> _dummyBuildings;
        private Dictionary<MapPosition, EntityId> _buildingMap = new Dictionary<MapPosition, EntityId>();

        public override void SetupGame(NjordGame game)
        {
            var blueprints = game.Assets.FindAssetsOfType<EntityBlueprint>();
            foreach (var blueprint in blueprints)
            {
                if (blueprint.TryFindSchema<BuildingComponentBlueprint>(out _))
                {
                    EntityId entity = blueprint.CreateEntity(game);
                    game.Registry.AddComponent<DummyEntityFlagComponent>(entity);
                }
            }
        }

        public override void Start(NjordGame game)
        {
            _dummyBuildings = new Dictionary<AssetID, EntityId>();

            var view = game.Registry.View<DummyEntityFlagComponent, BlueprintComponent>();
            while (view.NextC(out EntityId entity, out _, out BlueprintComponent blueprintComponent))
            {
                _dummyBuildings.Add(blueprintComponent.BlueprintID, entity);
            }
        }

        public override void OnDirty(NjordGame game)
        {
            _buildingMap.Clear();

            var view = game.Registry.View<BuildingComponent, MapPositionComponent>();
            while (view.NextC(out EntityId entity, out var _, out var positionComponent))
            {
                _buildingMap.Add(positionComponent.Position, entity);
            }
        }

        public override unsafe void RoundEnd(NjordGame game)
        {
            var resetResouresView = game.Registry.View<ResetOnRoundEndComponent, ResourceStoreChildComponent>();
            while (resetResouresView.Next(out EntityId entity, out _, out var component))
            {
                component->Amount = Fix64.Zero;
            }

            var buildingsView = game.Registry.View<BuildingComponent, MapPositionComponent, OwnedByPlayerComponent>();
            while (buildingsView.NextC(out EntityId entity, out var buildingComponent, out var mapPositionComponent, out var ownershipComponent))
            {
                EntityId ownerEntity = PlayerSystem.GetPlayerEntity(game, ownershipComponent.Owner);
                PlayerComponent ownerPlayerComponent = game.Registry.GetComponent<PlayerComponent>(ownerEntity);

                if (game.Registry.HasComponent<UpkeepComponent>(entity))
                {
                    using (Pool<ResourceDict>.Use(out var upkeep))
                    {
                        AccumulateResourcesWithMods<UpkeepComponent, UpkeepModfierComponent, UpkeepModifierByResourceComponent>(game, entity, mapPositionComponent.Position, ownershipComponent.Owner, upkeep);

                        if (!ResourceUtils.HasResources(game, ownerPlayerComponent.ResourceEntity, upkeep))
                            continue;

                        ResourceUtils.RemoveResources(game, ownerPlayerComponent.ResourceEntity, upkeep);
                    }
                }

                if (game.Registry.HasComponent<IncomeComponent>(entity))
                {
                    using (Pool<ResourceDict>.Use(out var income))
                    {
                        AccumulateResourcesWithMods<IncomeComponent, IncomeModifierComponent, IncomeModifierByResourceComponent>(game, entity, mapPositionComponent.Position, ownershipComponent.Owner, income);

                        ResourceUtils.AddResources(game, ownerPlayerComponent.ResourceEntity, income);
                    }
                }
            }
        }

        public static EntityId GetBuilding(NjordGame game, MapPosition pos)
        {
            BuildingsSystem buildingSystem = game.GetService<BuildingsSystem>();

            if (buildingSystem._buildingMap.TryGetValue(pos, out var entity))
            {
                return entity;
            }

            return EntityId.None;
        }

        public static OccupationFlags GetOccupation(NjordGame game, PlayerID player, MapPosition pos)
        {
            EntityId buildingEntity = GetBuilding(game, pos);
            if (buildingEntity == EntityId.None)
                return OccupationFlags.Empty;
            OwnedByPlayerComponent ownershipComponent = game.Registry.GetComponent<OwnedByPlayerComponent>(buildingEntity);
            if (ownershipComponent.Owner == player)
                return OccupationFlags.Allied;

            return OccupationFlags.Enemy;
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
