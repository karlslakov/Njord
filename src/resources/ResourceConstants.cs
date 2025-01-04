using Unicorn;

namespace Njord
{
    public static class ResourceConstants
    {
        public static AssetID Money;
        public static AssetID Debt;

        public static void Init(ILoadtimeDependencyHolder deps)
        {
            Money = deps.Assets.GetId("resource_money");
            Debt = deps.Assets.GetId("resource_debt");
        }
    }
}
