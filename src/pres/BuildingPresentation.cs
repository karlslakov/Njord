using Godot;
using Unicorn;

namespace Njord
{
    public partial class BuildingAsset : Node2D
    {
        public string Text;
        public override void _Draw()
        {
            DrawCircle(Vector2.Zero, 20, Colors.White);
            Font font = ThemeDB.FallbackFont;
            int fontSize = 10;
            Vector2 size = font.GetStringSize(Text, fontSize: fontSize);
            DrawString(ThemeDB.FallbackFont, new Vector2(-size.X / 2, 0), Text, HorizontalAlignment.Center, modulate: Colors.Black, fontSize: fontSize);
        }
    }
    public partial class BuildingPresentation : Node
    {
        private Dictionary<EntityId, BuildingAsset> _buildings = new Dictionary<EntityId, BuildingAsset>();
        private List<EntityId> _destroyedBuildingsScratchpad = new List<EntityId>();

        private MapPresentation _mapPresentation;

        public override void _Ready()
        {
            _mapPresentation = GetNode<MapPresentation>("/root/Main/TileMap");
            NjordGame.Instance.Dirty += OnGameDirty;
        }

        private void OnGameDirty(NjordGame game)
        {
            var view = game.Registry.View<BuildingComponent, BlueprintComponent>();
            _destroyedBuildingsScratchpad.AddRange(_buildings.Keys);

            while (view.NextC(out EntityId entity, out BuildingComponent component, out BlueprintComponent blueprint))
            {
                if (_buildings.ContainsKey(entity))
                {
                    _destroyedBuildingsScratchpad.Remove(entity);
                    continue;
                }
                BuildingAsset building = new BuildingAsset();
                building.Text = game.StringRegistry.GetString(blueprint.BlueprintName);
                building.Position = _mapPresentation.MapToLocal(new Vector2I(component.Position.X, component.Position.Y));
                AddChild(building);
                _buildings.Add(entity, building);
            }

            foreach (var destroyedBuilding in _destroyedBuildingsScratchpad)
            {
                _buildings[destroyedBuilding].QueueFree();
                _buildings.Remove(destroyedBuilding);
            }
            _destroyedBuildingsScratchpad.Clear();
        }
    }
}
