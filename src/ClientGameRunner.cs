using Godot;
using Unicorn;

namespace Njord
{
    public partial class ClientGameRunner : Node
    {
        public NjordGame Game;

        public override void _Ready()
        {
            Game = new NjordGame(new NjordSettings
            {
                MaxEntities = 2000
            });

            Game.LoadData("data/");

            /*
            _baseGui = new Control();
            _baseGui.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            _baseGui.Theme = GD.Load<Theme>("res://assets/default.tres");
            CallDeferred("add_child", _baseGui);
            */
            Game.GenerateMap();
            

            RegisterDependencies();
            RegisterSystems();

            Game.Initialize();
            Game.Start();
        }

        private void RegisterDependencies()
        {
            
        }

        private void RegisterSystems()
        {
           
        }

        public override void _Process(double delta)
        {
            Game.Tick((Fix64)delta);
        }
    }
}