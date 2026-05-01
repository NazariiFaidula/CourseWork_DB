using DTO;
using Newtonsoft.Json;
using System;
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

		// Новий елемент для логотипа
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

			// Прив'язка логотипа (переконайся, що в UXML є Image з таким іменем)
			leagueLogoImage = this.Q<Image>("LeagueLogoImage");

			winnerContainer = this.Q<VisualElement>("WinnerContainer");
			backButton = this.Q<Button>("BackButton");

			matchesTabButton = this.Q<Button>("MatchesTabButton");
			standingsTabButton = this.Q<Button>("TableTabButton");

			updateLeagueButton = this.Q<Button>("EditClubButton");

			InitializeEvents();
		}

		public override async void InitializeEntity(int entityId)
		{
			ClearState();
			await LoadLeagueDetails(entityId);
		}

		private async Task LoadLeagueDetails(int leagueId)
		{
			// Додаємо scheme та host, якщо твій API очікує їх для формування URL
			string url = $"https://localhost:7185/goalasso-football/leagues?leagueId={leagueId}";

			using (UnityWebRequest request = UnityWebRequest.Get(url))
			{
				var operation = request.SendWebRequest();
				while (!operation.isDone) await Task.Yield();

				if (request.result == UnityWebRequest.Result.Success)
				{
					Debug.Log(request.downloadHandler.text);
					_leagueData = JsonConvert.DeserializeObject<LeagueDTO>(request.downloadHandler.text);

					UpdateHeaderUI();

					// Завантажуємо логотип, якщо URL прийшов з сервера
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
			if (leagueLogoImage != null)
			{
				leagueLogoImage.image = null;
			}
		}

		protected override void InitializeEvents()
		{
			updateLeagueButton.clicked += () =>
			{
				panelsContainer.GoToPanel<UpdateLeaguePanel>();
			};

			backButton.clicked += () =>
			{
				panelsContainer.GoBack();
			};

			matchesTabButton.clicked += () =>
			{
				GoToPanel<LeagueMatchesSubPanel, LeagueDTO>(_leagueData);
			};

			standingsTabButton.clicked += () =>
			{
				GoToPanel<LeagueStandingsSubPanel, LeagueDTO>(_leagueData);
			};
		}

		protected override void InitializeStateChildren() { }
	}
}