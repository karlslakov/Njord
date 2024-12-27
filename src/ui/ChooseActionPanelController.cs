using Godot;
using System;
using Unicorn;

namespace Njord
{
	public partial class ChooseActionPanelController : Control
	{
		private SelectedTilePanelController _selectedTilePanelController;
		private Control _buildingsPanel;
		private Control _genericPanel;
		
		public override void _Ready()
		{
			_selectedTilePanelController = GetNode<SelectedTilePanelController>("../../..");
			_buildingsPanel = GetNode<Control>("BuildingsPanel");
			_genericPanel = GetNode<Control>("GenericPanel");

            NjordGame.Instance.Dirty += OnGameDirty;
            OnGameDirty(NjordGame.Instance);
        }


        public void OnGameDirty(NjordGame game)
		{
            var gameState = game.Dependencies.Get<GameStateSystem>().GetGameState();

            switch (gameState)
            {
				case GameState.ActiveRound:
					Visible = true;
					break;
				default: Visible = false;
					break;
            }
        }
	}
}