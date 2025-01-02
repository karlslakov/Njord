using Unicorn;

namespace Njord
{
    public struct PlaceBuildingCommand : ICommand
    {
        public StringID Building;
        public MapPosition Position;

        public PlaceBuildingCommand(StringID building, MapPosition position)
        {
            Building = building;
            Position = position;
        }

        public unsafe void Execute(NjordGame game, PlayerID asPlayer)
        {
            EntityId playerEntity = game.Dependencies.Get<PlayerSystem>().GetPlayer(asPlayer);
            PlayerComponent* player = game.Registry.GetComponentPtr<PlayerComponent>(playerEntity);

            BuildingData buildingData = game.Assets.GetAsset<BuildingData>(Building);
            /* Predicate predicate = game.Assets.GetAsset<Predicate>(faction.StartLocationPredicate);

            if (!predicate.Passes(game, Position, asPlayer))
            {
                Godot.GD.Print("FAILED PRED");
                return;
            }*/

            EntityId buildingEntity = game.Registry.CreateEntity();
            game.Registry.AddComponent(buildingEntity, new BuildingComponent { Owner = asPlayer, Position = Position });
            game.Registry.AddComponent(buildingEntity, new BuildingAttributes { BuildingData = Building });
            game.Registry.AddComponent(buildingEntity, new BlueprintComponent { BlueprintName = Building }); // hack

            ResourceUtils.RemoveResources(game, player->ResourceEntity, buildingData.Cost);

            game.SetDirty();
        }
    }
}
