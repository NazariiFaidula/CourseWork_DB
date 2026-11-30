using DTO;
using Newtonsoft.Json;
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
		private Label winnerLabel;

		private Image leagueLogoImage;

		private VisualElement winnerContainer;

		private LeagueDTO _leagueData;

		private Button backButton;
		private Button matchesTabButton;
		private Button standingsTabButton;
		private Button updateLeagueButton;

		protected override void InitializeOnce()
		{
			base.InitializeOnce();

			panelsContainer = this.panel.visualTree.Q<PanelsContainer>("PanelsContainer");

			leagueNameLabel = this.Q<Label>("LeagueNameLabel");
			startDateLabel = this.Q<Label>("StartDateLabel");
			endDateLabel = this.Q<Label>("EndDateLabel");
			winnerLabel = this.Q<Label>("WinnerLabel");

			leagueLogoImage = this.Q<Image>("LeagueLogoImage");

			winnerContainer = this.Q<VisualElement>("WinnerContainer");
			backButton = this.Q<Button>("BackButton");

			matchesTabButton = this.Q<Button>("MatchesTabButton");
			standingsTabButton = this.Q<Button>("TableTabButton");

			updateLeagueButton = this.Q<Button>("EditLeagueButton");

			InitializeEvents();
		}

		public override async void InitializeEntity(int entityId)
		{
			ClearState();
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

					if (_leagueData != null && !string.IsNullOrEmpty(_leagueData.LogoPhoto))
					{
						await LoadLeagueLogo(_leagueData.LogoPhoto);
					}

					GoToPanel<LeagueStandingsSubPanel, LeagueDTO>(_leagueData);
				}
				else
				{
					Debug.LogError($"League Load Error: {request.error}");
				}
			}
		}

		private async Task LoadLeagueLogo(string logoUrl)
		{
			using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(logoUrl))
			{
				var operation = request.SendWebRequest();
				while (!operation.isDone) await Task.Yield();

				if (request.result == UnityWebRequest.Result.Success)
				{
					Texture2D texture = DownloadHandlerTexture.GetContent(request);
					if (leagueLogoImage != null)
					{
						leagueLogoImage.image = texture;
					}
				}
				else
				{
					Debug.LogWarning($"Failed to load league logo: {request.error}");
				}
			}
		}

		private void UpdateHeaderUI()
		{
			if (_leagueData == null) return;

			if (!string.IsNullOrEmpty(_leagueData.Winner))
			{
				winnerContainer.style.display = DisplayStyle.Flex;
				winnerLabel.text = _leagueData.Winner;
			}
			else
			{
				winnerContainer.style.display = DisplayStyle.None;
			}

			leagueNameLabel.text = _leagueData.LeagueName;
			startDateLabel.text = _leagueData.StartDate.ToString("dd.MM.yyyy");
			endDateLabel.text = _leagueData.EndDate.ToString("dd.MM.yyyy");
		}

		public override void ClearState()
		{
			_leagueData = null;
			if (leagueLogoImage != null) leagueLogoImage.image = null;
			if (winnerContainer != null) winnerContainer.style.display = DisplayStyle.None;
			if (leagueNameLabel != null) leagueNameLabel.text = string.Empty;
			if (startDateLabel != null) startDateLabel.text = string.Empty;
			if (endDateLabel != null) endDateLabel.text = string.Empty;
			if (winnerLabel != null) winnerLabel.text = string.Empty;
		}

		protected override void InitializeEvents()
		{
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