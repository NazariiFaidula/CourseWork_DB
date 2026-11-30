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
		private Button squadTabButton;
		private Button clubTabButton;
		private Button playerTabButton;
		private Button leagueTabButton;
		private Button coachTabButton;
		private Button stadiumTabButton;

		private Button exitButton;

		private Button searchButton;
		private TextField searchField;

		private VisualElement coachAdminPanel;
		private VisualElement coachPanel;
		private VisualElement adminPanel;
		private Label accountTypeLabel;

		protected override void InitializeOnce()
		{
			homeTabButton = this.Q<Button>("HomeTabButton");
			transfersTabButton = this.Q<Button>("TransfersTabButton");
			analyticsTabButton = this.Q<Button>("AnalyticsTabButton");
			squadTabButton = this.Q<Button>("SquadTabButton");
			clubTabButton = this.Q<Button>("ClubTabButton");
			playerTabButton = this.Q<Button>("PlayerTabButton");
			leagueTabButton = this.Q<Button>("LeagueTabButton");
			coachTabButton = this.Q<Button>("CoachTabButton");
			stadiumTabButton = this.Q<Button>("StadiumTabButton");

			exitButton = this.Q<Button>("ExitButton");

			searchButton = this.Q<Button>("SearchButton");
			searchField = this.Q<TextField>("SearchField");

			coachAdminPanel = this.Q<VisualElement>("CoachAdminPanel");
			coachPanel = this.Q<VisualElement>("CoachPanel");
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
			ClearState();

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
			}

			accountTypeLabel.text = Enums.GetEnumDescription(accountType);
		}

		public override void ClearState()
		{
			if (coachAdminPanel != null)
			{
				coachAdminPanel.Display(false);
			}

			if (coachPanel != null)
			{
				coachPanel.Display(false);
			}

			if (adminPanel != null)
			{
				adminPanel.Display(false);
			}
		}

		protected void InitializeEvents()
		{
			homeTabButton.clicked += () =>
			{
				panelsContainer.ClearBreadcrumbs();
				panelsContainer.GoToPanel<MainPanel>();
			};
			transfersTabButton.clicked += () =>
			{
				panelsContainer.ClearBreadcrumbs();
				panelsContainer.GoToPanel<TransferWindowsPanel>();
			};
			analyticsTabButton.clicked += () =>
			{
				panelsContainer.ClearBreadcrumbs();
				panelsContainer.GoToPanel<PlayerStatisticsPanel>();
			};
			squadTabButton.clicked += () =>
			{
				panelsContainer.ClearBreadcrumbs();
				panelsContainer.GoToPanel<AcceptSquadPanel>();
			};
			clubTabButton.clicked += () =>
			{
				panelsContainer.ClearBreadcrumbs();
				panelsContainer.GoToPanel<CreateClubPanel>();
			};
			playerTabButton.clicked += () =>
			{
				panelsContainer.ClearBreadcrumbs();
				panelsContainer.GoToPanel<CreatePlayerPanel>();
			};
			leagueTabButton.clicked += () =>
			{
				panelsContainer.ClearBreadcrumbs();
				panelsContainer.GoToPanel<CreateLeaguePanel>();
			};
			coachTabButton.clicked += () =>
			{
				panelsContainer.ClearBreadcrumbs();
				panelsContainer.GoToPanel<CreateCoachPanel>();
			};
			stadiumTabButton.clicked += () =>
			{
				panelsContainer.ClearBreadcrumbs();
				panelsContainer.GoToPanel<CreateStadiumPanel>();
			};

			searchButton.clicked += () =>
			{
				if (!string.IsNullOrEmpty(searchField.value))
				{
					panelsContainer.ClearBreadcrumbs();
					panelsContainer.GoToPanel<SearchPanel>(isSearchPanel: true);
				}
			};

			exitButton.clicked += () =>
			{
				panelsContainer.ClearBreadcrumbs();
				PlayerPrefs.DeleteKey("accessToken");
				pagesContainer.GoToPage<AuthPage>();
			};
		}
	}
}
