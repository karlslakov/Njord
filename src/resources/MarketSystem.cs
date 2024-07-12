using Godot;
using Unicorn;

namespace Njord
{
    public class MarketSystem : NjordSystem
    {
        public override void Start(NjordGame game)
        {
            var resources = game.Assets.FindAssetsOfType<NjordResource>().Where(x => x.IsTradable);

            foreach (var resource in resources)
            {
                EntityId marketEntity = game.Registry.CreateEntity();
                game.Registry.AddComponent<ResourceMarketComponent>(marketEntity, new ResourceMarketComponent
                {
                    Resource = resource.AssetNameID,
                    Price = (Fix64)40
                });
            }
        }
    }
}
