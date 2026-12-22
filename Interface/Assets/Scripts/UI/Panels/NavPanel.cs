using DTO;
using UnityEngine;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class NavPanel : MyVisualElement
	{
		private PagesContainer pagesContainer;
		private PanelsContainer panelsContainer;

		private Button homeTabButton;
		private Button transfersTabButton;

		private Button analyticsTabButton;
		private Button coachClubTabButton;
		private Button squadTabButton;
		private Button clubTabButton;
		private Button playerTabButton;
		private Button leagueTabButton;
		private Button coachTabButton;
		private Button stadiumTabButton;
		private Button refereeTabButton;

		private Button exitButton;

		private Button searchButton;
		private TextField searchField;

		private VisualElement coachAdminPanel;
		private VisualElement coachPanel;
		private VisualElement coachClubContainer;
		private VisualElement adminPanel;
		private Label accountTypeLabel;

		protected override void InitializeOnce()
		{
			homeTabButton = this.Q<Button>("HomeTabButton");
			transfersTabButton = this.Q<Button>("TransfersTabButton");
			analyticsTabButton = this.Q<Button>("AnalyticsTabButton");
			coachClubTabButton = this.Q<Button>("CoachClubTabButton");
			squadTabButton = this.Q<Button>("SquadTabButton");
			clubTabButton = this.Q<Button>("ClubTabButton");
			playerTabButton = this.Q<Button>("PlayerTabButton");
			leagueTabButton = this.Q<Button>("LeagueTabButton");
			coachTabButton = this.Q<Button>("CoachTabButton");
			stadiumTabButton = this.Q<Button>("StadiumTabButton");
			refereeTabButton = this.Q<Button>("RefereeTabButton");

			exitButton = this.Q<Button>("ExitButton");

			searchButton = this.Q<Button>("SearchButton");
			searchField = this.Q<TextField>("SearchField");

			coachAdminPanel = this.Q<VisualElement>("CoachAdminPanel");
			coachPanel = this.Q<VisualElement>("CoachPanel");
			coachClubContainer = this.Q<VisualElement>("CoachClubContainer");
			adminPanel = this.Q<VisualElement>("AdminPanel");
			accountTypeLabel = this.Q<Label>("AccountTypeLabel");

			pagesContainer = this.panel.visualTree.Q<PagesContainer>();
			panelsContainer = this.panel.visualTree.Q<PanelsContainer>();

			InitializeEvents();
		}

		protected override void InitializeStateChildren()
		{
			InitializeStateChildrenPublic();
		}

		public void InitializeStateChildrenPublic()
		{
			ClearStateChildren();

			AccountType accountType = Utils.GetAccountType(PlayerPrefs.GetString("accessToken", string.Empty));

			if (accountType == AccountType.Admin || accountType == AccountType.Coach)
			{
				coachAdminPanel.Display(true);
			}

			if (accountType == AccountType.Admin)
			{
				adminPanel.Display(true);
			}
			else if (accountType == AccountType.Coach)
			{
				coachPanel.Display(true);
				bool hasClub = Utils.CoachStaticDTO?.ClubId.HasValue == true && Utils.CoachStaticDTO.ClubId.Value > 0;
				coachClubContainer?.Display(hasClub);
			}

			accountTypeLabel.text = Enums.GetEnumDescription(accountType);
		}

		protected override void ClearStateChildren()
		{
			coachAdminPanel?.Display(false);
			coachPanel?.Display(false);
			coachClubContainer?.Display(false);
			coachClubTabButton?.SetActive(false);
			adminPanel?.Display(false);
		}

		private void ExecuteSearch()
		{
			if (searchField == null || string.IsNullOrWhiteSpace(searchField.value)) return;
			panelsContainer.GoToPanel<SearchPanel>(isSearchPanel: true, resetBreadcrumbs: true);
		}

		protected void InitializeEvents()
		{
			homeTabButton.clicked += () =>
			{
				panelsContainer.GoToPanel<MainPanel>(resetBreadcrumbs: true);
			};
			transfersTabButton.clicked += () =>
			{
				panelsContainer.GoToPanel<TransferWindowsPanel>(resetBreadcrumbs: true);
			};
			analyticsTabButton.clicked += () =>
			{
				panelsContainer.GoToPanel<PlayerStatisticsPanel>(resetBreadcrumbs: true);
			};
			if (coachClubTabButton != null)
			{
				coachClubTabButton.clicked += () =>
				{
					int? clubId = Utils.CoachStaticDTO?.ClubId;
					if (!clubId.HasValue || clubId.Value <= 0) return;

					panelsContainer.GoToPanel<ClubPanel>(clubId.Value, fromNavTab: true);
				};
			}
			squadTabButton.clicked += () =>
			{
				panelsContainer.GoToPanel<AcceptSquadPanel>(resetBreadcrumbs: true);
			};
			clubTabButton.clicked += () =>
			{
				panelsContainer.GoToPanel<CreateClubPanel>(resetBreadcrumbs: true);
			};
			playerTabButton.clicked += () =>
			{
				panelsContainer.GoToPanel<CreatePlayerPanel>(resetBreadcrumbs: true);
			};
			leagueTabButton.clicked += () =>
			{
				panelsContainer.GoToPanel<CreateLeaguePanel>(resetBreadcrumbs: true);
			};
			coachTabButton.clicked += () =>
			{
				panelsContainer.GoToPanel<CreateCoachPanel>(resetBreadcrumbs: true);
			};
			stadiumTabButton.clicked += () =>
			{
				panelsContainer.GoToPanel<CreateStadiumPanel>(resetBreadcrumbs: true);
			};
			if (refereeTabButton != null)
			{
				refereeTabButton.clicked += () =>
				{
					panelsContainer.GoToPanel<CreateRefereePanel>(resetBreadcrumbs: true);
				};
			}

			searchButton.clicked += ExecuteSearch;
			if (searchField != null)
			{
				searchField.RegisterCallback<KeyDownEvent>(evt =>
				{
					if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter)
					{
						if (evt.target == searchButton) return;
						evt.StopImmediatePropagation();
						ExecuteSearch();
					}
				}, TrickleDown.TrickleDown);
			}

			exitButton.clicked += () =>
			{
				panelsContainer.ClearBreadcrumbs();
				PlayerPrefs.DeleteKey("accessToken");
				Utils.CoachStaticDTO = null;
				if (searchField != null) searchField.value = string.Empty;
				ClearStateChildren();
				pagesContainer.GoToPage<AuthPage>();
			};
		}
	}
}