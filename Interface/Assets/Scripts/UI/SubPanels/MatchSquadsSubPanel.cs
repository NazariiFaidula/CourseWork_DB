using DTO;
using System.Collections.Generic;
using UnityEngine;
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
		private Button homeCoachButton;
		private Button awayCoachButton;
		private Label homeCoachLabel;
		private Label awayCoachLabel;

		private VisualElement mainSquadContainer;
		private VisualElement subSquadContainer;
		private VisualElement coachesContainer;

		private int _homeCoachId;
		private int _awayCoachId;

		[UxmlAttribute]
		public VisualTreeAsset SquadPlayerContainer { get; set; }

		protected override void InitializeOnce()
		{
			panelsContainer = this.panel.visualTree.Q<PanelsContainer>("PanelsContainer");
			mainSquadContainer = this.Q<VisualElement>("MainSquadContainer");
			subSquadContainer = this.Q<VisualElement>("SubSquadContainer");
			coachesContainer = this.Q<VisualElement>("CoachesContainer");

			mainHomeSquadContainer = this.Q<VisualElement>("MainHomeSquadContainer");
			mainAwaySquadContainer = this.Q<VisualElement>("MainAwaySquadContainer");
			subHomeSquadContainer = this.Q<VisualElement>("SubHomeSquadContainer");
			subAwaySquadContainer = this.Q<VisualElement>("SubAwaySquadContainer");
			homeCoachButton = this.Q<Button>("HomeCoachButton");
			awayCoachButton = this.Q<Button>("AwayCoachButton");
			homeCoachLabel = this.Q<Label>("HomeCoachLabel");
			awayCoachLabel = this.Q<Label>("AwayCoachLabel");

			AssignTabButton("SquadsTabButton");

			if (homeCoachButton != null)
			{
				homeCoachButton.clicked += () =>
				{
					if (_homeCoachId <= 0) return;
					if (Utils.GetAccountType(PlayerPrefs.GetString("accessToken", string.Empty)) != AccountType.Admin) return;
					panelsContainer?.GoToPanel<UpdateCoachPanel>(_homeCoachId);
				};
			}

			if (awayCoachButton != null)
			{
				awayCoachButton.clicked += () =>
				{
					if (_awayCoachId <= 0) return;
					if (Utils.GetAccountType(PlayerPrefs.GetString("accessToken", string.Empty)) != AccountType.Admin) return;
					panelsContainer?.GoToPanel<UpdateCoachPanel>(_awayCoachId);
				};
			}
		}

		public override void SetData(MatchDTO data)
		{
			ClearStateChildren();

			if (data?.HomeClubPreview == null || data.AwayClubPreview == null)
			{
				return;
			}

			var home = data.HomeClubPreview.Value;
			var away = data.AwayClubPreview.Value;

			bool hasMainSquad = (home.MainSquadPlayers != null && home.MainSquadPlayers.Count > 0) ||
								(away.MainSquadPlayers != null && away.MainSquadPlayers.Count > 0);
			bool hasSubSquad = (home.SubSquadPlayers != null && home.SubSquadPlayers.Count > 0) ||
							   (away.SubSquadPlayers != null && away.SubSquadPlayers.Count > 0);

			mainSquadContainer?.Display(hasMainSquad);
			subSquadContainer?.Display(hasSubSquad);
			coachesContainer?.Display(true);

			FillPlayers(mainHomeSquadContainer, home.MainSquadPlayers, true);
			FillPlayers(mainAwaySquadContainer, away.MainSquadPlayers, false);

			FillPlayers(subHomeSquadContainer, home.SubSquadPlayers, true);
			FillPlayers(subAwaySquadContainer, away.SubSquadPlayers, false);

			if (homeCoachLabel != null) homeCoachLabel.text = home.CoachName ?? string.Empty;
			if (awayCoachLabel != null) awayCoachLabel.text = away.CoachName ?? string.Empty;

			_homeCoachId = home.CoachId;
			_awayCoachId = away.CoachId;

			bool isAdmin = Utils.GetAccountType(PlayerPrefs.GetString("accessToken", string.Empty)) == AccountType.Admin;
			Utils.SetAdminLinkInteractive(homeCoachButton, isAdmin && _homeCoachId > 0);
			Utils.SetAdminLinkInteractive(awayCoachButton, isAdmin && _awayCoachId > 0);
		}

		private void FillPlayers(VisualElement container, List<MatchPlayerPreview> players, bool isHome)
		{
			if (container == null || players == null || SquadPlayerContainer == null) return;

			foreach (var player in players)
			{
				VisualElement squadPlayerContainerInstance = SquadPlayerContainer.CloneTree();
				squadPlayerContainerInstance.Q<Label>("NumberLabel").text = player.PlayerNumber.ToString();
				string playerName = player.PlayerName ?? string.Empty;
				string position = player.Position.GetEnumDescription();
				squadPlayerContainerInstance.Q<Label>("PlayerLabel").text = string.IsNullOrEmpty(position)
					? playerName
					: $"{playerName} ({position})";

				Label captainBadge = squadPlayerContainerInstance.Q<Label>("CaptainBadgeLabel");
				captainBadge?.Display(player.IsCaptain);

				Button squadPlayerButton = squadPlayerContainerInstance.Q<Button>("SquadPlayerContainer");
				if (squadPlayerButton != null)
				{
					squadPlayerButton.AddToClassList(isHome ? "home" : "away");
					if (player.PlayerId > 0)
					{
						int playerId = player.PlayerId;
						squadPlayerButton.clicked += () => panelsContainer?.GoToPanel<PlayerPanel>(playerId);
					}
				}

				container.Add(squadPlayerContainerInstance);
			}
		}

		protected override void ClearStateChildren()
		{
			mainSquadContainer?.Display(false);
			subSquadContainer?.Display(false);
			coachesContainer?.Display(false);
			mainHomeSquadContainer?.Clear();
			mainAwaySquadContainer?.Clear();
			subHomeSquadContainer?.Clear();
			subAwaySquadContainer?.Clear();

			if (homeCoachLabel != null) homeCoachLabel.text = string.Empty;
			if (awayCoachLabel != null) awayCoachLabel.text = string.Empty;

			_homeCoachId = 0;
			_awayCoachId = 0;
			Utils.SetAdminLinkInteractive(homeCoachButton, false);
			Utils.SetAdminLinkInteractive(awayCoachButton, false);
		}

		protected override void InitializeStateChildren() { }
	}
}