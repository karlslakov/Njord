using Unicorn;

namespace Njord
{
    public static class ResourceConstants
    {
        public static AssetID Money;
        public static AssetID Debt;
        public static AssetID Buys;
        public static AssetID Sells;

        public static void Init(ILoadtimeDependencyHolder deps)
        {
            Money = deps.Assets.GetId("resource_money");
            Debt = deps.Assets.GetId("resource_debt");
            Buys = deps.Assets.GetId("resource_buys");
            Sells = deps.Assets.GetId("resource_sells");
        }
    }
}
