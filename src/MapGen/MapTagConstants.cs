using Unicorn;

namespace Njord
{
    public static class MapTagConstants
    {
        public static StringID WaterTag;
        public static StringID RiverTag;
        public static StringID CoastalTag;

        public static void Init(StringRegistry registry)
        {
            WaterTag = registry.GetId("water");
            RiverTag = registry.GetId("river");
            CoastalTag = registry.GetId("coastal");
        }
    }
}
