using Unicorn;

namespace Njord
{
    public static class ResourceConstants
    {
        public static AssetID Money;
        public static AssetID Debt;
        public static AssetID Buys;
        public static AssetID Sells;
        public static AssetID MaxBuys;
        public static AssetID MaxSells;
        public static AssetID Actions;
        public static AssetID MaxActions;

        public static void Init(ILoadtimeDependencyHolder deps)
        {
            Money = deps.Assets.GetId("resource_money");
            Debt = deps.Assets.GetId("resource_debt");
            Buys = deps.Assets.GetId("resource_buys");
            Sells = deps.Assets.GetId("resource_sells");
            MaxBuys = deps.Assets.GetId("resource_buys_max");
            MaxSells = deps.Assets.GetId("resource_sells_max"); 
            Actions = deps.Assets.GetId("resource_actions");
            MaxActions = deps.Assets.GetId("resource_actions_max");
        }
    }
}
