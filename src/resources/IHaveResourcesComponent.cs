using Unicorn;

namespace Njord
{
    public interface IHaveResourcesComponent : IComponent
    {
        EntityId ResourceEntity { get; }
    }
}
