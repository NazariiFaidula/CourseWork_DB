using DTO;
using Newtonsoft.Json;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class ClubPanel : EntityPanel
	{
		private PanelsContainer panelsContainer;
		private Button coachClubTabButton;
		private Label clubNameLabel;
		private Label coachNameLabel;
		private Button coachButton;
		private Button stadiumButton;
		private Label stadiumNameLabel;
		private Label stadiumCapacityLabel;
		private Label stadiumLocationLabel;

		private Image clubLogoImage;
		private ClubDTO _clubData;

		[UxmlAttribute]
		public Texture2D defaultLogo;

		private Button editClubButton;
		private Button backButton;

		private Button matchesTabButton;
		private Button resultsTabButton;
		private Button teamTabButton;

		private ClubMatchesSubPanel matchesSubPanel;
		private ClubResultsSubPanel resultsSubPanel;
		private ClubTeamSubPanel teamSubPanel;

		protected override void InitializeOnce()
		{
			base.InitializeOnce();
			panelsContainer = this.panel.visualTree.Q<PanelsContainer>();
			coachClubTabButton = this.panel.visualTree.Q<NavPanel>()?.Q<Button>("CoachClubTabButton");
			clubNameLabel = this.Q<Label>("ClubNameLabel");
			coachNameLabel = this.Q<Label>("CoachNameLabel");
			coachButton = this.Q<Button>("CoachButton");
			stadiumButton = this.Q<Button>("StadiumButton");
			stadiumNameLabel = this.Q<Label>("StadiumNameLabel");
			stadiumCapacityLabel = this.Q<Label>("StadiumCapacityLabel");
			stadiumLocationLabel = this.Q<Label>("StadiumLocationLabel");

			clubLogoImage = this.Q<Image>("ClubLogoImage");
			editClubButton = this.Q<Button>("EditClubButton");
			backButton = this.Q<Button>("BackButton");

			matchesTabButton = this.Q<Button>("MatchesTabButton");
			resultsTabButton = this.Q<Button>("ResultsTabButton");
			teamTabButton = this.Q<Button>("TeamTabButton");

			matchesSubPanel = this.Q<ClubMatchesSubPanel>();
			resultsSubPanel = this.Q<ClubResultsSubPanel>();
			teamSubPanel = this.Q<ClubTeamSubPanel>();

			InitializeEvents();
		}

		public override async void InitializeEntity(int entityId)
		{
			ClearStateChildren();
			await LoadClubDetails(entityId);
		}

		private async Task LoadClubDetails(int clubId)
		{
			string url = $"https://localhost:7185/goalasso-football/clubs?clubId={clubId}";
			using (UnityWebRequest request = UnityWebRequest.Get(url))
			{
				await request.SendWebRequest();

				if (request.result == UnityWebRequest.Result.Success)
				{
					_clubData = JsonConvert.DeserializeObject<ClubDTO>(request.downloadHandler.text);
					UpdateHeaderUI();

					bool hasFutureMatches = _clubData?.MatchPreviewsFuture != null && _clubData.MatchPreviewsFuture.Count > 0;
					bool hasResults = _clubData?.MatchPreviewsResults != null && _clubData.MatchPreviewsResults.Count > 0;
					bool hasTeam = _clubData?.PlayerPreviews != null && _clubData.PlayerPreviews.Count > 0;

					SelectDefaultSubPanel(
						allowEmptyVisibleFallback: true,
						(matchesTabButton, hasFutureMatches, () => GoToPanel<ClubMatchesSubPanel, ClubDTO>(_clubData)),
						(resultsTabButton, hasResults, () => GoToPanel<ClubResultsSubPanel, ClubDTO>(_clubData)),
						(teamTabButton, hasTeam, () => GoToPanel<ClubTeamSubPanel, ClubDTO>(_clubData))
					);

					await LoadClubLogo(_clubData.LogoPhoto);
				}
				else
				{
					Debug.LogError($"Помилка завантаження даних клубу: {request.error}");
				}
			}
		}

		private async Task LoadClubLogo(string logoUrl)
		{
			if (string.IsNullOrEmpty(logoUrl))
			{
				SetDefaultLogo();
				return;
			}

			using (UnityWebRequest logoRequest = UnityWebRequestTexture.GetTexture(logoUrl))
			{
				await logoRequest.SendWebRequest();

				if (logoRequest.result == UnityWebRequest.Result.Success)
				{
					clubLogoImage.image = DownloadHandlerTexture.GetContent(logoRequest);
				}
				else
				{
					SetDefaultLogo();
				}
			}
		}

		private void SetDefaultLogo()
		{
			if (clubLogoImage != null)
			{
				clubLogoImage.image = defaultLogo;
			}
		}

		private void UpdateHeaderUI()
		{
			if (_clubData == null) return;

			clubNameLabel.text = _clubData.ClubName;

			if (coachNameLabel != null)
			{
				coachNameLabel.text = string.IsNullOrWhiteSpace(_clubData.CoachName) ? "Не призначено" : _clubData.CoachName;
			}

			bool isAdmin = Utils.GetAccountType(PlayerPrefs.GetString("accessToken", string.Empty)) == AccountType.Admin;
			editClubButton?.Display(isAdmin && !_clubData.IsDeactivated);
			Utils.SetAdminLinkInteractive(coachButton, isAdmin && _clubData.CoachId > 0);
			Utils.SetAdminLinkInteractive(stadiumButton, isAdmin && _clubData.StadiumInfo.StadiumId > 0);

			stadiumNameLabel.text = _clubData.StadiumInfo.StadiumName;
			stadiumCapacityLabel.text = _clubData.StadiumInfo.Capacity.ToString();
			stadiumLocationLabel.text = $"{_clubData.StadiumInfo.City}, {_clubData.StadiumInfo.Country}";
		}

		protected override void ClearStateChildren()
		{
			_clubData = null;
			SetDefaultLogo();

			if (clubNameLabel != null) clubNameLabel.text = string.Empty;
			if (coachNameLabel != null) coachNameLabel.text = string.Empty;
			if (stadiumNameLabel != null) stadiumNameLabel.text = string.Empty;
			if (stadiumCapacityLabel != null) stadiumCapacityLabel.text = string.Empty;
			if (stadiumLocationLabel != null) stadiumLocationLabel.text = string.Empty;

			Utils.SetAdminLinkInteractive(coachButton, false);
			Utils.SetAdminLinkInteractive(stadiumButton, false);
			editClubButton?.Display(false);

			HideAllSubPanels();
			matchesSubPanel?.ClearState();
			resultsSubPanel?.ClearState();
			teamSubPanel?.ClearState();
		}

		protected override void InitializeEvents()
		{
			backButton.clicked += () => panelsContainer.GoBack();

			editClubButton.clicked += () =>
			{
				if (_clubData == null || _clubData.IsDeactivated) return;
				panelsContainer.GoToPanel<UpdateClubPanel>(_clubData.ClubId);
			};

			if (coachButton != null)
			{
				coachButton.clicked += () =>
				{
					if (_clubData == null || _clubData.CoachId <= 0) return;
					if (Utils.GetAccountType(PlayerPrefs.GetString("accessToken", string.Empty)) != AccountType.Admin) return;
					panelsContainer.GoToPanel<UpdateCoachPanel>(_clubData.CoachId);
				};
			}

			if (stadiumButton != null)
			{
				stadiumButton.clicked += () =>
				{
					if (_clubData == null || _clubData.StadiumInfo.StadiumId <= 0) return;
					if (Utils.GetAccountType(PlayerPrefs.GetString("accessToken", string.Empty)) != AccountType.Admin) return;
					panelsContainer.GoToPanel<UpdateStadiumPanel>(_clubData.StadiumInfo.StadiumId);
				};
			}

			if (matchesTabButton != null)
			{
				matchesTabButton.clicked += () => GoToPanel<ClubMatchesSubPanel, ClubDTO>(_clubData);
			}
			if (resultsTabButton != null)
			{
				resultsTabButton.clicked += () => GoToPanel<ClubResultsSubPanel, ClubDTO>(_clubData);
			}
			if (teamTabButton != null)
			{
				teamTabButton.clicked += () => GoToPanel<ClubTeamSubPanel, ClubDTO>(_clubData);
			}
		}

		public override void SetNavTabHighlight(bool isActive)
		{
			if (coachClubTabButton == null) return;
			AccountType accountType = Utils.GetAccountType(PlayerPrefs.GetString("accessToken", string.Empty));
			coachClubTabButton.SetActive(isActive && accountType == AccountType.Coach);
			backButton.Display(!isActive);
		}

		protected override void InitializeStateChildren()
		{
			AccountType accountType = Utils.GetAccountType(PlayerPrefs.GetString("accessToken", string.Empty));
			editClubButton?.Display(accountType == AccountType.Admin && _clubData != null && !_clubData.IsDeactivated);
			backButton.Display(true);
		}
	}
}