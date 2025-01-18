using Unicorn;

namespace Njord
{
    public class SellResourcesCommand : ICommand, IEasyInit<SellResourcesCommand, (AssetID, int)>
    {
        public AssetID Resource;
        public int Amount;

        public unsafe void Execute(NjordGame game, PlayerID asPlayer)
        {
            EntityId playerEntity = PlayerSystem.GetPlayerEntity(game, asPlayer);
            PlayerComponent playerComponent = game.Registry.GetComponent<PlayerComponent>(playerEntity);            
            Fix64 earned = MarketSystem.Sell(game, Resource, Amount);

            ResourceUtils.AddResource(game, playerComponent.ResourceEntity, ResourceConstants.Money, earned);
            ResourceUtils.RemoveResource(game, playerComponent.ResourceEntity, ResourceConstants.Sells, (Fix64)Amount);
            ResourceUtils.RemoveResource(game, playerComponent.ResourceEntity, Resource, (Fix64)Amount);

            game.SetDirty();
        }

        public void Free()
        {
            
        }

        public SellResourcesCommand Init((AssetID, int) val)
        {
            (Resource, Amount) = val;
            return this;
        }

        public void Serialize(ISerializer serializer)
        {
            Resource.Serialize(serializer);
            serializer.Serialize(ref Amount);
        }

        public bool Validate(NjordGame game, PlayerID asPlayer)
        {
            EntityId playerEntity = PlayerSystem.GetPlayerEntity(game, asPlayer);
            PlayerComponent playerComponent = game.Registry.GetComponent<PlayerComponent>(playerEntity);

            if (!ResourceUtils.HasResource(game, playerComponent.ResourceEntity, ResourceConstants.Sells, (Fix64)Amount))
                return false;

            if (!ResourceUtils.HasResource(game, playerComponent.ResourceEntity, Resource, (Fix64)Amount))
                return false;

            return true;
        }
    }
}
