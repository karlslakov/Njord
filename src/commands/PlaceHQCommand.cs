using Unicorn;

namespace Njord
{
    public struct PlaceHQCommand : ICommand
    {
        public StringID Faction;
        public MapPosition Position;

        public PlaceHQCommand(StringID faction, MapPosition position)
        {
            Faction = faction;
            Position = position;
        }

        public unsafe void Execute(NjordGame game, PlayerID asPlayer)
        {
            var view = game.Registry.View<PlayerComponent>();

            while (view.Next(out _, out PlayerComponent* player))
            {
                if (player->ID != asPlayer)
                    continue;

                player->HQPosition = Position;
                player->Faction = Faction;

                Faction faction = game.Assets.GetAsset<Faction>(Faction);
                EntityId hqEntity = game.CreateEntity(faction.HQArchetpye);
                game.Registry.AddComponent(hqEntity, new BuildingComponent
                {
                    Owner = asPlayer,
                    Position = Position
                });

                var neighbours = Position.GetNeighbours();
                while (neighbours.Next(out var neighbour))
                {
                    EntityId property = game.Registry.CreateEntity();
                    game.Registry.AddComponent(property, new OwnedPropertyComponent
                    {
                        Owner = asPlayer,
                        Position = neighbour
                    });
                }
                EntityId sproperty = game.Registry.CreateEntity();
                game.Registry.AddComponent(sproperty, new OwnedPropertyComponent
                {
                    Owner = asPlayer,
                    Position = Position
                });

                ResourceUtils.AddResources(game, player->ResourceEntity, faction.StartingResources);

                game.SetDirty();
            }
        }
    }
}
