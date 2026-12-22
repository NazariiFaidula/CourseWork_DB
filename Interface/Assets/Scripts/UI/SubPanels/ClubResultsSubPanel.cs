using DTO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class ClubResultsSubPanel : SubPanel<ClubDTO>
	{
		private PanelsContainer panelsContainer;
		private ScrollView resultsScrollView;
		private Label emptyResultsLabel;

		private readonly List<LeagueMatchItemController> _activeControllers = new List<LeagueMatchItemController>();
		private IVisualElementScheduledItem _ticker;

		[UxmlAttribute] public VisualTreeAsset MatchContainer { get; set; }
		[UxmlAttribute] public Texture2D DefaultImage { get; set; }

		protected override void InitializeOnce()
		{
			TabButton = this.parent?.Q<Button>("ResultsTabButton");

			panelsContainer = this.panel?.visualTree.Q<PanelsContainer>();
			resultsScrollView = this.Q<ScrollView>("ResultsScrollView");
			emptyResultsLabel = this.Q<Label>("EmptyResultsLabel");

			_ticker = this.schedule.Execute(OnTick).Every(60000);
			_ticker?.Pause();
		}

		public override void SetData(ClubDTO data)
		{
			Utils.PopulateClubMatchList(
				resultsScrollView,
				emptyResultsLabel,
				data?.MatchPreviewsResults,
				MatchContainer,
				DefaultImage,
				panelsContainer,
				_activeControllers,
				_ticker);
		}

		private void OnTick()
		{
			_activeControllers.RemoveAll(c => c.Root == null || c.Root.panel == null);

			foreach (LeagueMatchItemController controller in _activeControllers)
			{
				controller.UpdateUI();
			}
		}

		protected override void InitializeStateChildren() { }

		protected override void ClearStateChildren()
		{
			_ticker?.Pause();
			_activeControllers.Clear();
			resultsScrollView?.Clear();

			if (emptyResultsLabel != null)
			{
				emptyResultsLabel.style.display = DisplayStyle.None;
			}
		}
	}
}
