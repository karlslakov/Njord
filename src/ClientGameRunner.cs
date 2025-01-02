using Godot;
using Unicorn;

namespace Njord
{
    public partial class ClientGameRunner : Node
    {
        static readonly Fix64 WaitTimeMulti = (Fix64)0.1;

        public NjordGame Game;

        public override void _Ready()
        {
            Game = new NjordGame(new NjordSettings
            {
                MaxEntities = 2000,
                DeltaTime = (Fix64)(1f / (float)Engine.PhysicsTicksPerSecond),

                PreGamePauseDuration = (Fix64)30 * WaitTimeMulti,
                BiddingTimeMax = (Fix64)10 * WaitTimeMulti,
                BiddingTimeMin = (Fix64)2,
                BiddingTimeDeltaPerBid = (Fix64)1,
                RoundTime = (Fix64)180,
                FactionSelectTime = (Fix64)30,
                NumPlayers = 1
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
            Game.RegisterSystem(new ActionsSystem());
            Game.RegisterSystem(new GameStateSystem());
            Game.RegisterSystem(new AuctionSystem());
            Game.RegisterSystem(new PlayerSystem());
            Game.RegisterSystem(new MarketSystem());
            Game.RegisterSystem(new PropertySystem());
        }

        public override void _PhysicsProcess(double delta)
        {
            Game.Tick();
        }
    }
}