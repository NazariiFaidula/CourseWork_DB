using DTO;
using System.Collections.Generic;
using UIElements;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class MatchSquadsSubPanel : SubPanel<MatchDTO>
	{
		private PanelsContainer panelsContainer;
		private VisualElement mainHomeSquadContainer;
		private VisualElement mainAwaySquadContainer;
		private VisualElement subHomeSquadContainer;
		private VisualElement subAwaySquadContainer;
		private Label homeCoachLabel;
		private Label awayCoachLabel;


		private VisualElement mainSquadContainer;
		private VisualElement subSquadContainer;

		[UxmlAttribute]
		public VisualTreeAsset SquadPlayerContainer { get; set; }

		protected override void InitializeOnce()
		{
			panelsContainer = this.panel.visualTree.Q<PanelsContainer>("PanelsContainer");
			mainHomeSquadContainer = this.Q<VisualElement>("MainHomeSquadContainer");
			mainAwaySquadContainer = this.Q<VisualElement>("MainAwaySquadContainer");
			subHomeSquadContainer = this.Q<VisualElement>("SubHomeSquadContainer");
			subAwaySquadContainer = this.Q<VisualElement>("SubAwaySquadContainer");
			homeCoachLabel = this.Q<Label>("HomeCoachLabel");
			awayCoachLabel = this.Q<Label>("AwayCoachLabel");

			AssignTabButton("SquadsTabButton");
		}

		public override void SetData(MatchDTO data)
		{
			ClearState();

			if(data.HomeClubPreview == null || data.AwayClubPreview == null)
			{
				return;
			}

			FillPlayers(mainHomeSquadContainer, data.HomeClubPreview.Value.MainSquadPlayers, true);
			FillPlayers(mainAwaySquadContainer, data.AwayClubPreview.Value.MainSquadPlayers, false);

			FillPlayers(subHomeSquadContainer, data.HomeClubPreview.Value.SubSquadPlayers, true);
			FillPlayers(subAwaySquadContainer, data.AwayClubPreview.Value.SubSquadPlayers, false);

			homeCoachLabel.text = data.HomeClubPreview.Value.CoachName;
			awayCoachLabel.text = data.AwayClubPreview.Value.CoachName;
		}

		private void FillPlayers(VisualElement container, List<MatchPlayerPreview> players, bool isHome)
		{
			if (players == null) return;
			foreach (var player in players)
			{
				VisualElement squadPlayerContainerInstance = SquadPlayerContainer.CloneTree();
				squadPlayerContainerInstance.Q<Label>("NumberLabel").text = player.PlayerNumber.ToString();
				squadPlayerContainerInstance.Q<Label>("PlayerLabel").text = player.PlayerName;

				Button squadPlayerContainerInstanceButton = squadPlayerContainerInstance.Q<Button>("SquadPlayerContainer");
				if (isHome)
				{
					squadPlayerContainerInstanceButton.AddToClassList("home");
				}
				else
				{
					squadPlayerContainerInstanceButton.AddToClassList("away");
				}
				squadPlayerContainerInstanceButton.clicked += () => panelsContainer.GoToPanel<PlayerPanel>(player.PlayerId);
				container.Add(squadPlayerContainerInstance);
			}
		}

		public override void ClearState()
		{
			mainSquadContainer.Display(false);
			subSquadContainer.Display(false);
			mainHomeSquadContainer?.Clear();
			mainAwaySquadContainer?.Clear();
			subHomeSquadContainer?.Clear();
			subAwaySquadContainer?.Clear();
		}

		protected override void InitializeStateChildren() { }
	}
}