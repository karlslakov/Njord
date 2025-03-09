using Unicorn;

namespace Njord
{
    public struct BuyResourcesCommand : ICommand
    {
        public AssetID Resource;
        public int Amount;

        public void Execute(NjordGame game, PlayerID asPlayer)
        {
            EntityId playerEntity = PlayerSystem.GetPlayerEntity(game, asPlayer);
            PlayerComponent playerComponent = game.Registry.GetComponent<PlayerComponent>(playerEntity);

            Fix64 price = MarketSystem.GetPrice(game, Resource, Amount);

            MarketSystem.Buy(game, Resource, (Fix64)Amount);

            ResourceUtils.RemoveResource(game, playerComponent.ResourceEntity, ResourceConstants.Money, price);
            ResourceUtils.AddResource(game, playerComponent.ResourceEntity, ResourceConstants.Buys, (Fix64)Amount);
            ResourceUtils.AddResource(game, playerComponent.ResourceEntity, Resource, (Fix64)Amount);

            game.SetDirty();
        }

        public ValidationResult Validate(NjordGame game, PlayerID asPlayer)
        {
            EntityId playerEntity = PlayerSystem.GetPlayerEntity(game, asPlayer);
            PlayerComponent playerComponent = game.Registry.GetComponent<PlayerComponent>(playerEntity);

            if (ResourceUtils.GetResource(game, playerComponent.ResourceEntity, ResourceConstants.Buys)
                + (Fix64)Amount
                > ResourceUtils.GetResource(game, playerComponent.ResourceEntity, ResourceConstants.MaxBuys))
                return ValidationResult.InsufficientFunds;

            Fix64 price = MarketSystem.GetPrice(game, Resource, Amount);

            if (!ResourceUtils.HasResource(game, playerComponent.ResourceEntity, ResourceConstants.Money, price))
                return ValidationResult.InsufficientFunds;

            return ValidationResult.Success;
        }
      
        public void Serialize(ISerializer serializer)
        {
            Resource.Serialize(serializer);
            serializer.Serialize(ref Amount);
        }
    }
}
