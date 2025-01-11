using Unicorn;

namespace Njord
{
    public struct BuyResourcesCommand : ICommand
    {
        public AssetID Resource;
        public int Amount;

        public BuyResourcesCommand(AssetID resource, int amount)
        {
            Resource = resource;
            Amount = amount;
        }

        public unsafe void Execute(NjordGame game, PlayerID asPlayer)
        {
            EntityId playerEntity = PlayerSystem.GetPlayerEntity(game, asPlayer);
            PlayerComponent playerComponent = game.Registry.GetComponent<PlayerComponent>(playerEntity);

            if (!ResourceUtils.HasResource(game, playerComponent.ResourceEntity, ResourceConstants.Buys, (Fix64)Amount))
                return;

            Fix64 price = MarketSystem.GetPrice(game, Resource, Amount);

            if (!ResourceUtils.HasResource(game, playerComponent.ResourceEntity, ResourceConstants.Money, price))
                return;

            MarketSystem.Buy(game, Resource, Amount);

            ResourceUtils.RemoveResource(game, playerComponent.ResourceEntity, ResourceConstants.Money, price);
            ResourceUtils.RemoveResource(game, playerComponent.ResourceEntity, ResourceConstants.Buys, (Fix64)Amount);
            ResourceUtils.AddResource(game, playerComponent.ResourceEntity, Resource, (Fix64)Amount);

            game.SetDirty();
        }
    }
}
