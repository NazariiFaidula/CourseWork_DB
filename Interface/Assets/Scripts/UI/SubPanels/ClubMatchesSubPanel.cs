using DTO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class ClubMatchesSubPanel : SubPanel<ClubDTO>
	{
		private PanelsContainer panelsContainer;
		private ScrollView matchesScrollView;
		private Label emptyMatchesLabel;

		private readonly List<LeagueMatchItemController> _activeControllers = new List<LeagueMatchItemController>();
		private IVisualElementScheduledItem _ticker;

		[UxmlAttribute] public VisualTreeAsset MatchContainer { get; set; }
		[UxmlAttribute] public Texture2D DefaultImage { get; set; }

		protected override void InitializeOnce()
		{
			TabButton = this.parent?.Q<Button>("MatchesTabButton");

			panelsContainer = this.panel?.visualTree.Q<PanelsContainer>();
			matchesScrollView = this.Q<ScrollView>("MatchesScrollView");
			emptyMatchesLabel = this.Q<Label>("EmptyMatchesLabel");

			_ticker = this.schedule.Execute(OnTick).Every(60000);
			_ticker?.Pause();
		}

		public override void SetData(ClubDTO data)
		{
			Utils.PopulateClubMatchList(
				matchesScrollView,
				emptyMatchesLabel,
				data?.MatchPreviewsFuture,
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
			matchesScrollView?.Clear();

			if (emptyMatchesLabel != null)
			{
				emptyMatchesLabel.style.display = DisplayStyle.None;
			}
		}
	}
}
