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


                EntityId hqEntity = game.CreateEntity(game.Assets.GetAsset<Faction>(Faction).HQArchetpye);
                game.Registry.AddComponent(hqEntity, new BuildingComponent
                {
                    Owner = asPlayer,
                    Position = Position
                });

                game.SetDirty();
            }
        }
    }
}
