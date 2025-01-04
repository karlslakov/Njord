using Unicorn;

namespace Njord
{
    public static class MapTagConstants
    {
        public static TagID WaterTag;
        public static TagID RiverTag;
        public static TagID CoastalTag;

        public static void Init(ILoadtimeDependencyHolder deps)
        {
            WaterTag = deps.TagRegistry.GetId("water");
            RiverTag = deps.TagRegistry.GetId("river");
            CoastalTag = deps.TagRegistry.GetId("coastal");
        }
    }
}
