using Unicorn;

namespace Njord
{
    public partial struct Modifiers
    {
        public static Modifiers New()
        {
            return new Modifiers
            {
                AddMod = Fix64.Zero,
                MulMod = Fix64.One
            };
        }

        public static Modifiers operator +(Modifiers a, Modifiers b)
        {
            return new Modifiers { AddMod = a.AddMod + b.AddMod, MulMod = a.MulMod + b.MulMod };
        }

        public Fix64 GetModified(Fix64 f)
        {
            return (f + AddMod) * MulMod;
        }
        public int GetModified(int i)
        {
            return (int)GetModified((Fix64)i);
        }
    }

    public class PerResourceMods : Dictionary<AssetID, Modifiers>, IFreeable
    {
        public void Free()
        {
            Clear();
        }
    }
}
