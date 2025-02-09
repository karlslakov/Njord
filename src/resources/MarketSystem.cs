using Unicorn;

namespace Njord
{
    public class MarketSystem : NjordSystem
    {
        private Dictionary<AssetID, EntityId> _entitiesByResource;

        public override void SetupGame(NjordGame game)
        {
            var resources = game.Assets.FindAssetsOfType<NjordResource>().Where(x => (x.Flags & ResourceFlags.Tradable) != 0);

            foreach (var resource in resources)
            {
                EntityId marketEntity = game.Registry.CreateEntity();
                game.Registry.AddComponent(marketEntity, new ResourceMarketComponent
                {
                    Resource = resource.AssetID,
                    Price = (Fix64)resource.StartPrice,
                    Volatility = resource.Volatility
                });
            }
        }

        public override void Start(NjordGame game)
        {
            _entitiesByResource = new Dictionary<AssetID, EntityId>();
            var view = game.Registry.View<ResourceMarketComponent>();
            while (view.NextC(out EntityId entity, out var component))
            {
                _entitiesByResource.Add(component.Resource, entity);
            }
        }

        public override unsafe void RoundEnd(NjordGame game)
        {
            var view = game.Registry.View<ResourceMarketComponent>();
            while (view.Next(out EntityId entity, out var marketComponent))
            {
                if (marketComponent->RoundDelta == 0)
                    continue;
                Fix64 absDiff = Fix64.FastAbs((Fix64)(marketComponent->RoundDelta));
                Fix64 priceDelta = Fix64.One + marketComponent->Volatility * absDiff;
                if (marketComponent->RoundDelta > 0)
                    marketComponent->Price *= priceDelta;
                else
                    marketComponent->Price /= priceDelta;
                marketComponent->RoundDelta = 0;
            }
        }

        public static Fix64 GetPrice(NjordGame game, AssetID resource, int amount)
        {
            MarketSystem marketSystem = game.GetService<MarketSystem>();
            EntityId marketEntity = marketSystem._entitiesByResource[resource];

            ResourceMarketComponent component = game.Registry.GetComponent<ResourceMarketComponent>(marketEntity);
            return component.Price * (Fix64)amount;
        }

        public static unsafe Fix64 Buy(NjordGame game, AssetID resource, int amount)
        {
            MarketSystem marketSystem = game.GetService<MarketSystem>();
            EntityId marketEntity = marketSystem._entitiesByResource[resource];

            ResourceMarketComponent* component = game.Registry.GetComponentPtr<ResourceMarketComponent>(marketEntity);
            component->RoundDelta += amount;
            return component->Price * (Fix64)amount;
        }
        public static unsafe Fix64 Sell(NjordGame game, AssetID resource, int amount)
        {
            MarketSystem marketSystem = game.GetService<MarketSystem>();
            EntityId marketEntity = marketSystem._entitiesByResource[resource];

            ResourceMarketComponent* component = game.Registry.GetComponentPtr<ResourceMarketComponent>(marketEntity);
            component->RoundDelta -= amount;
            return component->Price * (Fix64)amount;
        }
    }
}
