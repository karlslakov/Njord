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
            int round = GameStateSystem.GetRound(game);
            var view = game.Registry.View<ResourceMarketComponent>();
            while (view.Next(out EntityId entity, out var marketComponent))
            {
                Fix64 oldPrice = marketComponent->Price;
                if (marketComponent->RoundDelta != Fix64.Zero)
                {
                    Fix64 absDiff = Fix64.FastAbs(marketComponent->RoundDelta);
                    Fix64 priceDelta = Fix64.One + marketComponent->Volatility * absDiff;
                    if (marketComponent->RoundDelta > Fix64.Zero)
                        marketComponent->Price *= priceDelta;
                    else
                        marketComponent->Price /= priceDelta;
                    marketComponent->RoundDelta = Fix64.Zero;
                }
                else
                {
                    //marketComponent->Price *= (Fix64)(Random.Shared.NextDouble() * 1.5 + 0.25);
                }
                marketComponent->PctChange = (marketComponent->Price / oldPrice) - Fix64.One;

                EntityId historyEntity = game.Registry.CreateEntity();
                game.Registry.AddComponent(historyEntity, new ResourcePriceHistoryComponent
                {
                    Next = marketComponent->PriceHistory,
                    Price = marketComponent->Price,
                    Round = round
                });
                marketComponent->PriceHistory = historyEntity;
            }
        }

        public static Fix64 GetPrice(NjordGame game, AssetID resource, int amount) => GetPrice(game, resource, (Fix64)amount);

        public static Fix64 GetPrice(NjordGame game, AssetID resource, Fix64 amount)
        {
            MarketSystem marketSystem = game.GetService<MarketSystem>();
            EntityId marketEntity = marketSystem._entitiesByResource[resource];

            ResourceMarketComponent component = game.Registry.GetComponent<ResourceMarketComponent>(marketEntity);
            return component.Price * amount;
        }

        public static unsafe Fix64 Buy(NjordGame game, AssetID resource, Fix64 amount)
        {
            MarketSystem marketSystem = game.GetService<MarketSystem>();
            EntityId marketEntity = marketSystem._entitiesByResource[resource];

            ResourceMarketComponent* component = game.Registry.GetComponentPtr<ResourceMarketComponent>(marketEntity);
            component->RoundDelta += amount;
            return component->Price * amount;
        }
        public static unsafe Fix64 Sell(NjordGame game, AssetID resource, Fix64 amount)
        {
            MarketSystem marketSystem = game.GetService<MarketSystem>();
            EntityId marketEntity = marketSystem._entitiesByResource[resource];

            ResourceMarketComponent* component = game.Registry.GetComponentPtr<ResourceMarketComponent>(marketEntity);
            component->RoundDelta -= amount;
            return component->Price * amount;
        }

        public static unsafe void BuyImplcits(NjordGame game)
        {
            var implicitTradesView = game.Registry.View<TradesImplicitlyComponent, ResourceStoreChildComponent>();
            while (implicitTradesView.Next(out EntityId entity, out _, out var component))
            {
                if (component->Amount == Fix64.Zero)
                    continue;

                Fix64 cost = default;
                PlayerComponent playerComponent = game.Registry.GetComponent<PlayerComponent>(component->Owner);

                if (component->Amount < Fix64.Zero)
                {
                    cost = MarketSystem.Buy(game, component->Resource, -component->Amount);
                    Fix64 availableMoney = ResourceUtils.GetResource(game, playerComponent.ResourceEntity, ResourceConstants.Money);
                    Fix64 cash = Fix64.Min(cost, availableMoney);
                    Fix64 debt = cost - cash;
                    if (cash > Fix64.Zero)
                        ResourceUtils.RemoveResource(game, playerComponent.ResourceEntity, ResourceConstants.Money, cash);
                    if (debt > Fix64.Zero)
                        ResourceUtils.AddResource(game, playerComponent.ResourceEntity, ResourceConstants.Debt, debt);
                }
                else
                {
                    cost = MarketSystem.Sell(game, component->Resource, component->Amount);
                    ResourceUtils.AddResource(game, playerComponent.ResourceEntity, ResourceConstants.Money, cost);
                }

                component->Amount = Fix64.Zero;
            }
        }
    }
}
