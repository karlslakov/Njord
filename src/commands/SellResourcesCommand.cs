using Unicorn;

namespace Njord
{
    public struct SellResourcesCommand : ICommand
    {
        public AssetID Resource;
        public int Amount;

        public unsafe void Execute(NjordGame game, PlayerID asPlayer)
        {
            EntityId playerEntity = PlayerSystem.GetPlayerEntity(game, asPlayer);
            PlayerComponent playerComponent = game.Registry.GetComponent<PlayerComponent>(playerEntity);            
            Fix64 earned = MarketSystem.Sell(game, Resource, (Fix64)Amount);

            ResourceUtils.AddResource(game, playerComponent.ResourceEntity, ResourceConstants.Money, earned);
            ResourceUtils.AddResource(game, playerComponent.ResourceEntity, ResourceConstants.Sells, (Fix64)Amount);
            ResourceUtils.RemoveResource(game, playerComponent.ResourceEntity, Resource, (Fix64)Amount);

            game.SetDirty();
        }

        public void Serialize(ISerializer serializer)
        {
            Resource.Serialize(serializer);
            serializer.Serialize(ref Amount);
        }

        public ValidationResult Validate(NjordGame game, PlayerID asPlayer)
        {
            EntityId playerEntity = PlayerSystem.GetPlayerEntity(game, asPlayer);
            PlayerComponent playerComponent = game.Registry.GetComponent<PlayerComponent>(playerEntity);

            if (ResourceUtils.GetResource(game, playerComponent.ResourceEntity, ResourceConstants.Sells)
                + (Fix64)Amount 
                > ResourceUtils.GetResource(game, playerComponent.ResourceEntity, ResourceConstants.MaxSells))
                return ValidationResult.InsufficientFunds;

            if (!ResourceUtils.HasResource(game, playerComponent.ResourceEntity, Resource, (Fix64)Amount))
                return ValidationResult.InsufficientFunds;

            return ValidationResult.Success;
        }
    }
}
