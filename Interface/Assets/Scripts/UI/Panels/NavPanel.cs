using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class NavPanel : Panel
	{
		private PagesContainer pagesContainer;
		private PanelsContainer panelsContainer;

		private Button homeTabButton;
		private Button plannedTabButton;
		private Button clubTabButton;
		private Button playerTabButton;
		private Button leagueTabButton;
		private Button coachTabButton;

		private Button accountButton;
		private Button exitButton;

		protected override void InitializeOnce()
		{
			homeTabButton = this.Q<Button>("HomeTabButton");
			plannedTabButton = this.Q<Button>("PlannedTabButton");
			clubTabButton = this.Q<Button>("ClubTabButton");
			playerTabButton = this.Q<Button>("PlayerTabButton");
			leagueTabButton = this.Q<Button>("LeagueTabButton");
			coachTabButton = this.Q<Button>("CoachTabButton");

			accountButton = this.Q<Button>("AccountButton");
			exitButton = this.Q<Button>("ExitButton");

			pagesContainer = this.panel.visualTree.Q<PagesContainer>();
			panelsContainer = this.panel.visualTree.Q<PanelsContainer>();

			InitializeEvents();
		}

		protected override void InitializeStateChildren()
		{

		}

		public override void ClearState()
		{
			InitializeState();
		}

		protected override void InitializeEvents()
		{
			homeTabButton.clicked += () => panelsContainer.GoToPanel<MainPanel>();
			//plannedTabButton.clicked += () => panelsContainer.GoToPanel<PlannedPanel>();
			clubTabButton.clicked += () => panelsContainer.GoToPanel<CreateClubPanel>();
			playerTabButton.clicked += () => panelsContainer.GoToPanel<CreatePlayerPanel>();
			leagueTabButton.clicked += () => panelsContainer.GoToPanel<CreateLeaguePanel>();
			coachTabButton.clicked += () => panelsContainer.GoToPanel<CreateCoachPanel>();

			exitButton.clicked += () =>
			{
				PlayerPrefs.DeleteKey("accessToken");
				pagesContainer.GoToPage<AuthPage>();
			};
		}
	}
}