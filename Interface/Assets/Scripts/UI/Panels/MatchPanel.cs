using DTO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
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
		private PagesContainer pagesContainer;
		private Label leagueNameLabel;
		private Label leagueRoundLabel;
		private Label startDateLabel;
		private Button homeClubButton;
		private Label homeClubNameLabel;
		private Label awayClubNameLabel;
		private Button awayClubButton;
		private Label scoreLabel;
		private Label statusLabel;

		private Image leagueLogoImage;
		private Image homeLogoImage;
		private Image awayLogoImage;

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
		private bool _isAdmin;

		private Button backButton;
		private Button createSquadButton;
		private Button createEventButton;
		private Button changeMatchStatusButton;

		protected override void InitializeOnce()
		{
			base.InitializeOnce();
			panelsContainer = this.panel.visualTree.Q<PanelsContainer>("PanelsContainer");
			pagesContainer = this.panel.visualTree.Q<PagesContainer>();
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

			ClearState();
			await LoadMatchDetails(entityId);

			if (_matchData != null)
			{
				GoToPanel<MatchEventsSubPanel, MatchDTO>(_matchData);
				UpdateActionButtonsVisibility();

				if (_matchData.MatchStatus != MatchStatus.Finished)
				{
					_ticker = this.schedule.Execute(UpdateLiveStatus).Every(60000);
				}
			}
		}

		private void UpdateActionButtonsVisibility()
		{
			if (_matchData == null)
			{
				createSquadButton.Display(false);
				createEventButton.Display(false);
				return;
			}

			AccountType accountType = Utils.GetAccountType(PlayerPrefs.GetString("accessToken"));
			_isAdmin = (accountType == AccountType.Admin);

			bool canAddEvent = _isAdmin &&
				(_matchData.MatchStatus == MatchStatus.FirstHalf || _matchData.MatchStatus == MatchStatus.SecondHalf);
			createEventButton.Display(canAddEvent);

			int? coachClubId = Utils.CoachStaticDTO?.ClubId;
			bool isCoachOfParticipatingClub = accountType == AccountType.Coach &&
				_matchData.MatchStatus == MatchStatus.Scheduled &&
				coachClubId.HasValue &&
				((_matchData.HomeClubPreview.HasValue && _matchData.HomeClubPreview.Value.ClubId == coachClubId.Value) ||
				 (_matchData.AwayClubPreview.HasValue && _matchData.AwayClubPreview.Value.ClubId == coachClubId.Value));

			createSquadButton.Display(isCoachOfParticipatingClub);
		}

		private async void UpdateLiveStatus(TimerState state)
		{
			await LoadMatchDetails(_currentMatchId);
			if (_matchData == null) return;

			UpdateScoreAndStatus();
			UpdateMatchStatusButton();
			UpdateActionButtonsVisibility();

			if (_matchData.MatchStatus == MatchStatus.Finished)
			{
				_ticker?.Pause();
			}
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

					squadsSubPanel?.SetData(_matchData);
					eventsSubPanel?.SetData(_matchData);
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
			if (_matchData.HomeClubPreview.HasValue) SetImage(homeLogoImage, _matchData.HomeClubPreview.Value.ClubLogo);
			if (_matchData.AwayClubPreview.HasValue) SetImage(awayLogoImage, _matchData.AwayClubPreview.Value.ClubLogo);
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
			else
			{
				target.userData = null;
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

			leagueNameLabel.text = _matchData.LeaguePreview.LeagueName;
			leagueRoundLabel.text = $"Раунд {_matchData.LeaguePreview.Round}";
			startDateLabel.text = _matchData.StartDate.ToLocalTime().ToString("dd.MM.yyyy HH:mm");

			homeClubNameLabel.text = _matchData.HomeClubPreview?.ClubName ?? "Немає";
			awayClubNameLabel.text = _matchData.AwayClubPreview?.ClubName ?? "Немає";

			matchStadiumAndRefereeLabel.text = $"Стадіон: {_matchData.StadiumName}; Суддя: {_matchData.RefereeName}";

			UpdateButtonsVisibility();
			UpdateScoreAndStatus();
			UpdateMatchStatusButton();
		}

		private void UpdateButtonsVisibility()
		{
			if (_matchData?.HomeClubPreview == null || _matchData.AwayClubPreview == null) return;

			var home = _matchData.HomeClubPreview.Value;
			var away = _matchData.AwayClubPreview.Value;

			bool hasEvents = (home.Events != null && home.Events.Count > 0) ||
							 (away.Events != null && away.Events.Count > 0);
			eventsTabButton.Display(hasEvents);

			bool hasSquads = (home.MainSquadPlayers != null && home.MainSquadPlayers.Count > 0) ||
							 (away.MainSquadPlayers != null && away.MainSquadPlayers.Count > 0);
			squadsTabButton.Display(hasSquads);
		}

		private void UpdateMatchStatusButton()
		{
			if (!_isAdmin || _matchData == null)
			{
				changeMatchStatusButton.Display(false);
				return;
			}

			DateTime now = DateTime.UtcNow;

			switch (_matchData.MatchStatus)
			{
				case MatchStatus.Scheduled when now >= _matchData.StartDate.ToUniversalTime():
					ShowStatusButton("Розпочати матч");
					break;

				case MatchStatus.FirstHalf:
				{
					DateTime halfStart = (_matchData.CurrentStatusChangedAt ?? _matchData.StartDate).ToUniversalTime();
					if ((now - halfStart).TotalMinutes >= 45)
						ShowStatusButton("Зробити перерву");
					else
						changeMatchStatusButton.Display(false);
					break;
				}

				case MatchStatus.HalfTime:
				{
					DateTime breakStart = (_matchData.CurrentStatusChangedAt ?? _matchData.StartDate.AddMinutes(45)).ToUniversalTime();
					if ((now - breakStart).TotalMinutes >= 15)
						ShowStatusButton("Розпочати 2-й тайм");
					else
						changeMatchStatusButton.Display(false);
					break;
				}

				case MatchStatus.SecondHalf:
				{
					DateTime secondHalfStart = (_matchData.CurrentStatusChangedAt ?? _matchData.StartDate.AddMinutes(60)).ToUniversalTime();
					if ((now - secondHalfStart).TotalMinutes >= 45)
						ShowStatusButton("Завершити матч");
					else
						changeMatchStatusButton.Display(false);
					break;
				}

				default:
					changeMatchStatusButton.Display(false);
					break;
			}
		}

		private void ShowStatusButton(string label)
		{
			changeMatchStatusButton.text = label;
			changeMatchStatusButton.Display(true);
			changeMatchStatusButton.SetEnabled(true);
		}

		private async void OnChangeMatchStatusClicked()
		{
			if (_matchData == null) return;

			string endpointAction = _matchData.MatchStatus switch
			{
				MatchStatus.Scheduled => "start",
				MatchStatus.FirstHalf => "break",
				MatchStatus.HalfTime => "second-half",
				MatchStatus.SecondHalf => "end",
				_ => null
			};

			if (endpointAction == null) return;

			changeMatchStatusButton.SetEnabled(false);

			var (success, message) = await PostMatchStatusAction(endpointAction);

			if (success)
			{
				if (!string.IsNullOrEmpty(message))
				{
					pagesContainer?.ShowSuccess(message);
				}

				changeMatchStatusButton.Display(false);
				await LoadMatchDetails(_currentMatchId);
				UpdateActionButtonsVisibility();

				if (_matchData != null && _matchData.MatchStatus == MatchStatus.Finished)
				{
					_ticker?.Pause();
				}
			}
			else
			{
				if (!string.IsNullOrEmpty(message))
				{
					pagesContainer?.ShowError(message);
				}
				changeMatchStatusButton.SetEnabled(true);
			}
		}

		private async Task<(bool Success, string Message)> PostMatchStatusAction(string endpointAction)
		{
			string timeIso = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
			string url = $"https://localhost:7185/goalasso-football/matches/{_currentMatchId}/{endpointAction}?occurredAt={timeIso}";

			using (UnityWebRequest req = new UnityWebRequest(url, "POST"))
			{
				req.downloadHandler = new DownloadHandlerBuffer();
				req.SetRequestHeader("Authorization", "Bearer " + PlayerPrefs.GetString("accessToken"));

				await req.SendWebRequest();

				string responseText = req.downloadHandler?.text;

				if (req.result != UnityWebRequest.Result.Success)
				{
					string errorText = string.IsNullOrEmpty(responseText) ? req.error : responseText;
					Debug.LogError($"Помилка зміни статусу ({endpointAction}): {errorText}");
					return (false, errorText);
				}

				string okMessage = null;
				if (!string.IsNullOrEmpty(responseText))
				{
					try
					{
						var obj = JObject.Parse(responseText);
						okMessage = (string)obj["message"];
					}
					catch
					{
						okMessage = null;
					}
				}

				return (true, okMessage);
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
				statusLabel.EnableInClassList("match-status-active", false);
				return;
			}

			if (_matchData.HomeClubPreview.HasValue && _matchData.AwayClubPreview.HasValue &&
				_matchData.HomeClubPreview.Value.GoalsCount.HasValue && _matchData.AwayClubPreview.Value.GoalsCount.HasValue)
			{
				scoreLabel.text = $"{_matchData.HomeClubPreview.Value.GoalsCount.Value} - {_matchData.AwayClubPreview.Value.GoalsCount.Value}";
			}
			else
			{
				scoreLabel.text = "VS";
			}

			bool isLive = _matchData.MatchStatus == MatchStatus.FirstHalf ||
						  _matchData.MatchStatus == MatchStatus.HalfTime ||
						  _matchData.MatchStatus == MatchStatus.SecondHalf;

			statusLabel.EnableInClassList("match-status-active", isLive);
			statusLabel.text = _matchData.MatchStatus switch
			{
				MatchStatus.FirstHalf => FormatHalfMinute(_matchData.CurrentStatusChangedAt ?? _matchData.StartDate, baseMinute: 0, limitMinute: 45),
				MatchStatus.SecondHalf => FormatHalfMinute(_matchData.CurrentStatusChangedAt ?? _matchData.StartDate.AddMinutes(60), baseMinute: 45, limitMinute: 90),
				_ => _matchData.MatchStatus.GetEnumDescription()
			};
		}

		private static string FormatHalfMinute(DateTime halfStartTime, int baseMinute, int limitMinute)
		{
			int elapsed = Math.Max(1, (int)Math.Ceiling((DateTime.UtcNow - halfStartTime.ToUniversalTime()).TotalMinutes));
			int currentMinute = baseMinute + elapsed;

			return currentMinute <= limitMinute
				? $"{currentMinute}'"
				: $"{limitMinute}+{currentMinute - limitMinute}'";
		}

		private void GoToHomeClubPanel()
		{
			if (panelsContainer == null || _matchData?.HomeClubPreview == null) return;
			panelsContainer.GoToPanel<ClubPanel>(_matchData.HomeClubPreview.Value.ClubId);
		}

		private void GoToAwayClubPanel()
		{
			if (panelsContainer == null || _matchData?.AwayClubPreview == null) return;
			panelsContainer.GoToPanel<ClubPanel>(_matchData.AwayClubPreview.Value.ClubId);
		}

		protected override void InitializeEvents()
		{
			createEventButton.clicked += () => panelsContainer.GoToPanel<UpdateMatchPanel>(_currentMatchId);
			createSquadButton.clicked += () => panelsContainer.GoToPanel<CreateSquadPanel>(_currentMatchId);
			backButton.clicked += () => panelsContainer.GoBack();

			leagueButton.clicked += GoToLeaguePanel;
			homeClubButton.clicked += GoToHomeClubPanel;
			awayClubButton.clicked += GoToAwayClubPanel;

			eventsTabButton.clicked += () => GoToPanel<MatchEventsSubPanel, MatchDTO>(_matchData);
			squadsTabButton.clicked += () => GoToPanel<MatchSquadsSubPanel, MatchDTO>(_matchData);

			changeMatchStatusButton.clicked += OnChangeMatchStatusClicked;
		}

		protected override void InitializeStateChildren() { }
	}
}