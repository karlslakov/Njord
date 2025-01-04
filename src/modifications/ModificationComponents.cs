using Unicorn;

namespace Njord
{
    public interface IModificationComponent
    {
        Fix64 AddMod { get; }
        Fix64 MulMod { get; }
    }

    public partial struct IncomeModifierComponent : IModificationComponent
    {
        readonly Fix64 IModificationComponent.AddMod => AddMod;

        readonly Fix64 IModificationComponent.MulMod => MulMod;
    }

}
