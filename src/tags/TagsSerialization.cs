using System.Text.Json;
using Unicorn;

namespace Njord
{
    public partial class TagsComponentBlueprint
    {
        public override void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _tagsComponent = new TagsComponent
            {
                Tags = json.GetTagSet(deps)
            };
        }
    }
}
