using DTO;
using Newtonsoft.Json;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class LeaguePanel : EntityPanel
	{
		private PanelsContainer panelsContainer;

		private Label leagueNameLabel;
		private Label startDateLabel;
		private Label endDateLabel;
		private Button winnerButton;
		private Label winnerLabel;

		private Image leagueLogoImage;

		[UxmlAttribute]
		public Texture2D defaultLogo;

		private VisualElement winnerContainer;

		private LeagueDTO _leagueData;

		private Button backButton;
		private Button matchesTabButton;
		private Button standingsTabButton;
		private Button updateLeagueButton;

		private LeagueStandingsSubPanel standingsSubPanel;
		private LeagueMatchesSubPanel matchesSubPanel;

		protected override void InitializeOnce()
		{
			base.InitializeOnce();

			panelsContainer = this.panel.visualTree.Q<PanelsContainer>("PanelsContainer");

			leagueNameLabel = this.Q<Label>("LeagueNameLabel");
			startDateLabel = this.Q<Label>("StartDateLabel");
			endDateLabel = this.Q<Label>("EndDateLabel");
			winnerButton = this.Q<Button>("WinnerButton");
			winnerLabel = this.Q<Label>("WinnerLabel");

			leagueLogoImage = this.Q<Image>("LeagueLogoImage");
			if (defaultLogo == null && leagueLogoImage != null)
			{
				defaultLogo = leagueLogoImage.image as Texture2D;
			}

			winnerContainer = this.Q<VisualElement>("WinnerContainer");
			backButton = this.Q<Button>("BackButton");

			matchesTabButton = this.Q<Button>("MatchesTabButton");
			standingsTabButton = this.Q<Button>("TableTabButton");

			standingsSubPanel = this.Q<LeagueStandingsSubPanel>();
			matchesSubPanel = this.Q<LeagueMatchesSubPanel>();

			updateLeagueButton = this.Q<Button>("EditLeagueButton");

			InitializeEvents();
		}

		public override async void InitializeEntity(int entityId)
		{
			ClearStateChildren();
			await LoadLeagueDetails(entityId);
		}

		private async Task LoadLeagueDetails(int leagueId)
		{
			string url = $"https://localhost:7185/goalasso-football/leagues?leagueId={leagueId}";

			using (UnityWebRequest request = UnityWebRequest.Get(url))
			{
				var operation = request.SendWebRequest();
				while (!operation.isDone) await Task.Yield();

				if (request.result == UnityWebRequest.Result.Success)
				{
					_leagueData = JsonConvert.DeserializeObject<LeagueDTO>(request.downloadHandler.text);

					UpdateHeaderUI();

					await LoadLeagueLogo(_leagueData?.LogoPhoto);

					bool hasStandings = _leagueData?.Standings != null && _leagueData.Standings.Count > 0;
					bool hasMatches = _leagueData?.MatchPreviews != null &&
						_leagueData.MatchPreviews.Any(r => r.Matches != null && r.Matches.Count > 0);

					SelectDefaultSubPanel(
						allowEmptyVisibleFallback: true,
						(standingsTabButton, hasStandings, () => GoToPanel<LeagueStandingsSubPanel, LeagueDTO>(_leagueData)),
						(matchesTabButton, hasMatches, () => GoToPanel<LeagueMatchesSubPanel, LeagueDTO>(_leagueData))
					);
				}
				else
				{
					Debug.LogError($"League Load Error: {request.error}");
				}
			}
		}

		private async Task LoadLeagueLogo(string logoUrl)
		{
			if (string.IsNullOrEmpty(logoUrl))
			{
				SetDefaultLogo();
				return;
			}

			using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(logoUrl))
			{
				var operation = request.SendWebRequest();
				while (!operation.isDone) await Task.Yield();

				if (request.result == UnityWebRequest.Result.Success)
				{
					Texture2D texture = DownloadHandlerTexture.GetContent(request);
					if (leagueLogoImage != null)
					{
						leagueLogoImage.image = texture != null ? texture : defaultLogo;
					}
				}
				else
				{
					SetDefaultLogo();
				}
			}
		}

		private void SetDefaultLogo()
		{
			if (leagueLogoImage != null)
			{
				leagueLogoImage.image = defaultLogo;
			}
		}

		private int? ResolveWinnerClubId()
		{
			if (_leagueData == null) return null;

			if (_leagueData.WinnerClubId.HasValue && _leagueData.WinnerClubId.Value > 0)
			{
				return _leagueData.WinnerClubId.Value;
			}

			if (!string.IsNullOrEmpty(_leagueData.Winner) && _leagueData.Standings != null)
			{
				StandingDTO matched = _leagueData.Standings.FirstOrDefault(s => s.Name == _leagueData.Winner);
				if (matched != null && matched.ClubId > 0)
				{
					return matched.ClubId;
				}
			}

			return null;
		}

		private void UpdateHeaderUI()
		{
			if (_leagueData == null) return;

			if (!string.IsNullOrEmpty(_leagueData.Winner))
			{
				winnerContainer.style.display = DisplayStyle.Flex;
				winnerLabel.text = _leagueData.Winner;
				int? winnerClubId = ResolveWinnerClubId();
				winnerButton?.SetEnabled(winnerClubId.HasValue);
			}
			else
			{
				winnerContainer.style.display = DisplayStyle.None;
				winnerButton?.SetEnabled(false);
			}

			leagueNameLabel.text = _leagueData.LeagueName;
			startDateLabel.text = _leagueData.StartDate.ToString("dd.MM.yyyy");
			endDateLabel.text = _leagueData.EndDate.ToString("dd.MM.yyyy");
		}

		protected override void ClearStateChildren()
		{
			_leagueData = null;
			SetDefaultLogo();
			if (winnerContainer != null) winnerContainer.style.display = DisplayStyle.None;
			if (leagueNameLabel != null) leagueNameLabel.text = string.Empty;
			if (startDateLabel != null) startDateLabel.text = string.Empty;
			if (endDateLabel != null) endDateLabel.text = string.Empty;
			if (winnerLabel != null) winnerLabel.text = string.Empty;
			winnerButton?.SetEnabled(false);

			HideAllSubPanels();
			standingsSubPanel?.ClearState();
			matchesSubPanel?.ClearState();
		}

		protected override void InitializeEvents()
		{
			if (winnerButton != null)
			{
				winnerButton.clicked += () =>
				{
					int? winnerClubId = ResolveWinnerClubId();
					if (winnerClubId.HasValue)
					{
						panelsContainer?.GoToPanel<ClubPanel>(winnerClubId.Value);
					}
				};
			}

			updateLeagueButton.clicked += () =>
			{
				if (_leagueData != null)
				{
					panelsContainer.GoToPanel<UpdateLeaguePanel>(_leagueData.LeagueId);
				}
			};

			backButton.clicked += () =>
			{
				panelsContainer.GoBack();
			};

			matchesTabButton.clicked += () =>
			{
				if (_leagueData != null)
				{
					GoToPanel<LeagueMatchesSubPanel, LeagueDTO>(_leagueData);
				}
			};

			standingsTabButton.clicked += () =>
			{
				if (_leagueData != null)
				{
					GoToPanel<LeagueStandingsSubPanel, LeagueDTO>(_leagueData);
				}
			};
		}

		protected override void InitializeStateChildren()
		{
			AccountType accountType = Utils.GetAccountType(PlayerPrefs.GetString("accessToken", string.Empty));
			updateLeagueButton?.Display(accountType == AccountType.Admin);
		}
	}
}
