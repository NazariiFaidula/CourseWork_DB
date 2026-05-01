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
	public partial class MatchPanel : EntityPanel
	{
		private PanelsContainer panelsContainer;
		private Label leagueNameLabel;
		private Label leagueRoundLabel;
		private Label startDateLabel;
		private Button homeClubButton;
		private Label homeClubNameLabel;
		private Label awayClubNameLabel;
		private Button awayClubButton;
		private Label scoreLabel;
		private Label statusLabel;

		// Елементи для фото
		private Image leagueLogoImage;
		private Image homeLogoImage;
		private Image awayLogoImage;

		// Дефолтне зображення
		[UxmlAttribute] public Texture2D DefaultImage { get; set; }

		private Label matchStadiumAndRefereeLabel;
		private MatchSquadsSubPanel squadsSubPanel;
		private MatchEventsSubPanel eventsSubPanel;

		private Button eventsTabButton;
		private Button squadsTabButton;
		private Button leagueButton;

		private MatchDTO _matchData;
		private IVisualElementScheduledItem _ticker;
		private int _currentMatchId;
		private bool _isAdmin; // Зберігаємо чи користувач адмін

		private Button backButton;
		private Button createSquadButton;
		private Button createEventButton;
		private Button changeMatchStatusButton;

		protected override void InitializeOnce()
		{
			base.InitializeOnce();
			panelsContainer = this.panel.visualTree.Q<PanelsContainer>("PanelsContainer");
			leagueNameLabel = this.Q<Label>("LeagueNameLabel");
			leagueRoundLabel = this.Q<Label>("LeagueRoundLabel");
			startDateLabel = this.Q<Label>("StartDateLabel");
			homeClubNameLabel = this.Q<Label>("HomeClubNameLabel");
			awayClubNameLabel = this.Q<Label>("AwayClubNameLabel");
			scoreLabel = this.Q<Label>("ScoreLabel");
			statusLabel = this.Q<Label>("StatusLabel");

			leagueLogoImage = this.Q<Image>("LeagueLogoImage");
			homeLogoImage = this.Q<Image>("HomeLogoImage");
			awayLogoImage = this.Q<Image>("AwayLogoImage");

			homeClubButton = this.Q<Button>("HomeClubButton");
			awayClubButton = this.Q<Button>("AwayClubButton");
			matchStadiumAndRefereeLabel = this.Q<Label>("MatchStadiumAndRefereeLabel");
			leagueButton = this.Q<Button>("LeagueButton");
			eventsTabButton = this.Q<Button>("EventsTabButton");
			squadsTabButton = this.Q<Button>("SquadsTabButton");
			squadsSubPanel = this.Q<MatchSquadsSubPanel>();
			eventsSubPanel = this.Q<MatchEventsSubPanel>();

			backButton = this.Q<Button>("BackButton");
			createSquadButton = this.Q<Button>("CreateSquadButton");
			createEventButton = this.Q<Button>("CreateEventButton");
			changeMatchStatusButton = this.Q<Button>("ChangeMatchStatusButton");

			InitializeEvents();
		}

		public override async void InitializeEntity(int entityId)
		{
			_currentMatchId = entityId;
			_ticker?.Pause();

			createSquadButton.Display(false);
			createEventButton.Display(false);
			changeMatchStatusButton.Display(false);

			AccountType accountType = Utils.GetAccountType(PlayerPrefs.GetString("accessToken"));
			_isAdmin = (accountType == AccountType.Admin);

			ClearState();
			await LoadMatchDetails(entityId);

			createSquadButton.Display(false);
			createEventButton.Display(false);
			changeMatchStatusButton.Display(false);
			if (_isAdmin && _matchData.MatchStatus == MatchStatus.Live && !IsCurrentlyInBreak())
			{
				createEventButton.Display(true);
			}

			if (accountType == AccountType.Coach && _matchData.MatchStatus == MatchStatus.Scheduled && (Utils.CoachStaticDTO.ClubId == _matchData.HomeClubPreview.Value.ClubId || Utils.CoachStaticDTO.ClubId == _matchData.AwayClubPreview.Value.ClubId))
			{
				createSquadButton.Display(true);
			}

			_ticker = this.schedule.Execute(UpdateLiveStatus).Every(60000);
		}

		private async void UpdateLiveStatus(TimerState state)
		{
			await LoadMatchDetails(_currentMatchId);
			UpdateScoreAndStatus();
			UpdateMatchStatusButton();

			createSquadButton.Display(false);
			createEventButton.Display(false);
			changeMatchStatusButton.Display(false);
			AccountType accountType = Utils.GetAccountType(PlayerPrefs.GetString("accessToken"));
			if (_isAdmin && _matchData.MatchStatus == MatchStatus.Live && !IsCurrentlyInBreak())
			{
				createEventButton.Display(true);
			}

			if (accountType == AccountType.Coach && _matchData.MatchStatus == MatchStatus.Scheduled && (Utils.CoachStaticDTO.ClubId == _matchData.HomeClubPreview.Value.ClubId || Utils.CoachStaticDTO.ClubId == _matchData.AwayClubPreview.Value.ClubId))
			{
				createSquadButton.Display(true);
			}
		}

		private bool IsCurrentlyInBreak()
		{
			if (_matchData == null || !_matchData.BreakInfo.HasValue)
				return false;

			DateTime now = DateTime.UtcNow;
			DateTime breakStartUtc = _matchData.BreakInfo.Value.BreakStart.Value.ToUniversalTime();
			double minutesSinceBreakStart = (now - breakStartUtc).TotalMinutes;

			// Перерва вважається активною, якщо пройшло менше 15 хвилин від її початку
			return minutesSinceBreakStart >= 0 && minutesSinceBreakStart <= 15;
		}

		private async Task LoadMatchDetails(int matchId)
		{
			string url = $"https://localhost:7185/goalasso-football/matches?matchId={matchId}";

			using (UnityWebRequest request = UnityWebRequest.Get(url))
			{
				await request.SendWebRequest();
				if (request.result == UnityWebRequest.Result.Success)
				{
					_matchData = JsonConvert.DeserializeObject<MatchDTO>(request.downloadHandler.text);
					UpdateHeaderUI();
					RefreshLogos();

					squadsSubPanel.SetData(_matchData);
					eventsSubPanel.SetData(_matchData);

					GoToPanel<MatchEventsSubPanel, MatchDTO>(_matchData);
				}
				else
				{
					Debug.LogError(request.error);
				}
			}
		}

		private void RefreshLogos()
		{
			if (_matchData == null) return;
			SetImage(leagueLogoImage, _matchData.LeaguePreview.LogoPhoto);
			if (_matchData.HomeClubPreview != null) SetImage(homeLogoImage, _matchData.HomeClubPreview.Value.ClubLogo);
			if (_matchData.AwayClubPreview != null) SetImage(awayLogoImage, _matchData.AwayClubPreview.Value.ClubLogo);
		}

		private void SetImage(Image target, string url)
		{
			if (target == null) return;
			target.image = DefaultImage;
			if (!string.IsNullOrEmpty(url))
			{
				target.userData = url;
				LoadImageAsync(url, target);
			}
		}

		private async void LoadImageAsync(string url, Image target)
		{
			using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(url))
			{
				var operation = request.SendWebRequest();
				while (!operation.isDone) await Task.Yield();
				if (request.result == UnityWebRequest.Result.Success)
				{
					if (target.userData != null && target.userData.ToString() == url)
					{
						target.image = DownloadHandlerTexture.GetContent(request);
					}
				}
			}
		}

		private void UpdateHeaderUI()
		{
			if (_matchData == null) return;

			leagueButton.clicked += GoToLeaguePanel;
			leagueNameLabel.text = _matchData.LeaguePreview.LeagueName;
			leagueRoundLabel.text = $"Раунд {_matchData.LeaguePreview.Round}";
			startDateLabel.text = _matchData.StartDate.ToLocalTime().ToString("dd.MM.yyyy HH:mm");

			if (_matchData.HomeClubPreview != null)
			{
				homeClubNameLabel.text = _matchData.HomeClubPreview.Value.ClubName;
				homeClubButton.clicked += GoToHomeClubPanel;
			}

			if (_matchData.AwayClubPreview != null)
			{
				awayClubNameLabel.text = _matchData.AwayClubPreview.Value.ClubName;
				awayClubButton.clicked += GoToAwayClubPanel;
			}

			matchStadiumAndRefereeLabel.text = $"Стадіон: {_matchData.StadiumName}; Суддя: {_matchData.RefereeName}";

			UpdateButtonsVisibility();
			UpdateScoreAndStatus();
			UpdateMatchStatusButton(); // Перевіряємо при першому завантаженні
		}

		private void UpdateButtonsVisibility()
		{
			if (_matchData.HomeClubPreview == null || _matchData.AwayClubPreview == null) return;

			bool hasEvents = _matchData.HomeClubPreview.Value.Events.Count > 0 || _matchData.AwayClubPreview.Value.Events.Count > 0;
			eventsTabButton.Display(hasEvents);

			bool hasSquads = _matchData.HomeClubPreview.Value.MainSquadPlayers.Count > 0;
			squadsTabButton.Display(hasSquads);
		}

		// --- НОВА ЛОГІКА ДЛЯ КНОПКИ СТАТУСУ ---
		private void UpdateMatchStatusButton()
		{
			if (!_isAdmin || _matchData == null)
			{
				changeMatchStatusButton.Display(false);
				return;
			}

			DateTime now = DateTime.UtcNow;
			DateTime startUtc = _matchData.StartDate.ToUniversalTime();

			// 1. Можна розпочати матч
			if (_matchData.MatchStatus == MatchStatus.Scheduled && now >= startUtc)
			{
				changeMatchStatusButton.text = "Розпочати матч";
				changeMatchStatusButton.Display(true);
				changeMatchStatusButton.SetEnabled(true);
			}
			// 2. Можна запустити перерву (пройшло >= 45 хв від старту)
			else if (_matchData.MatchStatus == MatchStatus.Live && !_matchData.BreakInfo.HasValue && (now - startUtc).TotalMinutes >= 45)
			{
				changeMatchStatusButton.text = "Зробити перерву";
				changeMatchStatusButton.Display(true);
				changeMatchStatusButton.SetEnabled(true);
			}
			// 3. Можна завершити матч (пройшло >= 60 хв від початку перерви: 15 хв перерва + 45 хв другий тайм)
			else if (_matchData.MatchStatus == MatchStatus.Live && _matchData.BreakInfo.HasValue)
			{
				DateTime breakStartUtc = _matchData.BreakInfo.Value.BreakStart.Value.ToUniversalTime();
				if ((now - breakStartUtc).TotalMinutes >= 60)
				{
					changeMatchStatusButton.text = "Завершити матч";
					changeMatchStatusButton.Display(true);
					changeMatchStatusButton.SetEnabled(true);
				}
				else
				{
					changeMatchStatusButton.Display(false);
				}
			}
			else
			{
				// Якщо жодна умова не виконується (наприклад гра йде на 20й хвилині)
				changeMatchStatusButton.Display(false);
			}
		}

		private async void OnChangeMatchStatusClicked()
		{
			if (_matchData == null) return;

			changeMatchStatusButton.SetEnabled(false); // Блокуємо від подвійного кліку
			bool success = false;

			if (_matchData.MatchStatus == MatchStatus.Scheduled)
			{
				success = await StartMatchAsync();
			}
			else if (_matchData.MatchStatus == MatchStatus.Live && !_matchData.BreakInfo.HasValue)
			{
				success = await StartBreakAsync();
			}
			else if (_matchData.MatchStatus == MatchStatus.Live && _matchData.BreakInfo.HasValue)
			{
				success = await EndMatchAsync();
			}

			if (success)
			{
				changeMatchStatusButton.Display(false); // Ховаємо кнопку
				await LoadMatchDetails(_currentMatchId); // Оновлюємо дані матчу (щоб оновити статус і хвилину)
			}
			else
			{
				changeMatchStatusButton.SetEnabled(true); // Розблоковуємо, якщо сталася помилка
			}
		}

		// --- ЗАГЛУШКИ ДЛЯ API ---
		private async Task<bool> StartMatchAsync()
		{
			return await PostMatchStatusAction("start");
		}

		private async Task<bool> StartBreakAsync()
		{
			return await PostMatchStatusAction("break");
		}

		private async Task<bool> EndMatchAsync()
		{
			return await PostMatchStatusAction("end");
		}

		private async Task<bool> PostMatchStatusAction(string endpointAction)
		{
			// Формуємо ISO 8601 рядок часу: "2023-10-27T10:00:00Z"
			string timeIso = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");

			// Додаємо час як параметр запиту
			string url = $"https://localhost:7185/goalasso-football/matches/{_currentMatchId}/{endpointAction}?occurredAt={timeIso}";

			using (UnityWebRequest req = new UnityWebRequest(url, "POST"))
			{
				req.downloadHandler = new DownloadHandlerBuffer();
				req.SetRequestHeader("Authorization", "Bearer " + PlayerPrefs.GetString("accessToken"));

				await req.SendWebRequest();

				if (req.result != UnityWebRequest.Result.Success)
				{
					Debug.LogError($"Помилка зміни статусу ({endpointAction}): {req.downloadHandler.text}");
					return false;
				}
				return true;
			}
		}

		public override void ClearState()
		{
			_matchData = null;
			_ticker?.Pause();

			if (leagueLogoImage != null) leagueLogoImage.image = DefaultImage;
			if (homeLogoImage != null) homeLogoImage.image = DefaultImage;
			if (awayLogoImage != null) awayLogoImage.image = DefaultImage;

			squadsSubPanel?.ClearState();
			eventsSubPanel?.ClearState();

			if (homeClubButton != null) homeClubButton.clicked -= GoToHomeClubPanel;
			if (awayClubButton != null) awayClubButton.clicked -= GoToAwayClubPanel;
			if (leagueButton != null) leagueButton.clicked -= GoToLeaguePanel;
		}

		private void GoToLeaguePanel()
		{
			if (panelsContainer == null || _matchData == null) return;
			panelsContainer.GoToPanel<LeaguePanel>(_matchData.LeaguePreview.LeagueId);
		}

		private void UpdateScoreAndStatus()
		{
			if (_matchData == null) return;
			if (_matchData.MatchStatus == MatchStatus.Scheduled)
			{
				scoreLabel.text = "VS";
				statusLabel.text = _matchData.MatchStatus.GetEnumDescription();
			}
			else
			{
				if (_matchData.HomeClubPreview == null || _matchData.AwayClubPreview == null) scoreLabel.text = "VS";
				else scoreLabel.text = $"{_matchData.HomeClubPreview.Value.GoalsCount} - {_matchData.AwayClubPreview.Value.GoalsCount}";

				statusLabel.text = _matchData.MatchStatus == MatchStatus.Live ? CalculateMinute() : _matchData.MatchStatus.GetEnumDescription();
			}
		}

		private string CalculateMinute()
		{
			if (_matchData == null) return string.Empty;
			DateTime now = DateTime.UtcNow;
			DateTime startUtc = _matchData.StartDate.ToUniversalTime();

			if (!_matchData.BreakInfo.HasValue)
			{
				int totalMinutes = (int)Math.Ceiling((now - startUtc).TotalMinutes);
				if (totalMinutes <= 45) return $"{totalMinutes}'";
				else return $"45+{totalMinutes - 45}'";
			}

			var info = _matchData.BreakInfo.Value;
			DateTime breakStartUtc = info.BreakStart.Value.ToUniversalTime();
			double minutesSinceBreakStart = (now - breakStartUtc).TotalMinutes;

			if (minutesSinceBreakStart < 15) return "Перерва";

			int totalMinutesAfterBreak = (int)Math.Ceiling(minutesSinceBreakStart - 15);
			int baseMinutes = 45 * info.TimeNumber.Value;

			if (totalMinutesAfterBreak <= 45) return $"{baseMinutes + totalMinutesAfterBreak}'";
			else return $"{baseMinutes + 45}+{totalMinutesAfterBreak - 45}'";
		}

		private void GoToHomeClubPanel()
		{
			if (panelsContainer == null || _matchData == null) return;
			panelsContainer.GoToPanel<ClubPanel>(_matchData.HomeClubPreview.Value.ClubId);
		}

		private void GoToAwayClubPanel()
		{
			if (panelsContainer == null || _matchData == null) return;
			panelsContainer.GoToPanel<ClubPanel>(_matchData.AwayClubPreview.Value.ClubId);
		}

		protected override void InitializeEvents()
		{
			createEventButton.clicked += () => panelsContainer.GoToPanel<UpdateMatchPanel>(_currentMatchId);
			createSquadButton.clicked += () => panelsContainer.GoToPanel<CreateSquadPanel>(_currentMatchId);
			backButton.clicked += () => panelsContainer.GoBack();

			eventsTabButton.clicked += () => GoToPanel<MatchEventsSubPanel, MatchDTO>(_matchData);
			squadsTabButton.clicked += () => GoToPanel<MatchSquadsSubPanel, MatchDTO>(_matchData);

			// Підписка на нову кнопку
			changeMatchStatusButton.clicked += OnChangeMatchStatusClicked;
		}

		protected override void InitializeStateChildren() { }
	}
}