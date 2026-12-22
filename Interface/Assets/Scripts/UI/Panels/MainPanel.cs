using DTO;
using Newtonsoft.Json;
using OMG.UI.DatePickerUITK;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class MainPanel : Panel
	{
		private PanelsContainer panelsContainer;
		private ListView leaguesListView;
		private Label emptyMatchesLabel;
		private Button loadMoreButton;

		private List<LeagueMatchPreviewDTO> _allLeaguesData = new List<LeagueMatchPreviewDTO>();
		private int _currentPage = 1;
		private const int PAGE_SIZE = 10;

		private DatePicker calendar;
		private Button calendarButton;
		private bool isCalendarOpened = false;

		[UxmlAttribute] public VisualTreeAsset LeagueContainer { get; set; }
		[UxmlAttribute] public VisualTreeAsset MatchContainer { get; set; }

		private List<MatchItemController> _activeControllers = new List<MatchItemController>();
		private IVisualElementScheduledItem _ticker;

		private Button allMatchesButton;
		private Button futureMatchesButton;
		private Button ongoingMatchesButton;
		private Button endedMatchesButton;
		private MatchStatus? selectedMatchStatus = null;
		private bool _filterOngoing = false;

		[UxmlAttribute]
		public Texture2D DefaultImage { get; set; }

		protected override void InitializeOnce()
		{
			panelsContainer = this.panel.visualTree.Q<PanelsContainer>("PanelsContainer");
			leaguesListView = this.Q<ListView>("LeaguesListView");
			emptyMatchesLabel = this.Q<Label>("EmptyMatchesLabel");
			loadMoreButton = this.Q<Button>("LoadMoreButton");
			calendar = this.Q<DatePicker>("Calendar");
			calendarButton = this.Q<Button>("CalendarButton");

			allMatchesButton = this.Q<Button>("AllMatchesButton");
			futureMatchesButton = this.Q<Button>("FutureMatchesButton");
			ongoingMatchesButton = this.Q<Button>("OngoingMatchesButton");
			endedMatchesButton = this.Q<Button>("EndedMatchesButton");

			leaguesListView.itemsSource = _allLeaguesData;
			leaguesListView.makeItem = () =>
			{
				VisualElement parent = new VisualElement();
				VisualElement leagueContainerInstance = LeagueContainer.CloneTree();
				parent.Add(leagueContainerInstance);
				parent.Add(Utils.CreateGap(GapDirection.Vertical, 25));

				return parent;
			};
			leaguesListView.bindItem = BindLeagueItem;
			leaguesListView.selectionType = SelectionType.None;
			leaguesListView.virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight;

			calendar.ClickAgainToDeselect = false;
			calendar.value = DateTime.Today;

			InitializeEvents();

			AssignTabButton("HomeTabButton");

			_ticker = this.schedule.Execute(OnTick).Every(60000);
		}

		private void BindLeagueItem(VisualElement element, int index)
		{
			var leagueData = _allLeaguesData[index];
			var leagueButton = element.Q<Button>("LeagueButton");

			leagueButton.clickable = new Clickable(() =>
				panelsContainer.GoToPanel<LeaguePanel>(leagueData.League.LeagueId));

			var leagueLogoImage = leagueButton.Q<Image>("LeagueLogoImage");
			if (leagueLogoImage != null)
			{
				leagueLogoImage.style.display = DisplayStyle.Flex;
				Utils.LoadImageAsync(leagueLogoImage, leagueData.League.LogoPhoto, DefaultImage);
			}

			element.Q<Label>("LeagueName").text = leagueData.League.LeagueName;
			element.Q<Label>("LeagueRound").text = $"Раунд {leagueData.League.Round}";

			VisualElement matchesContainer = element.Q<VisualElement>("MatchesContainer");
			matchesContainer.Clear();

			for (int i = 0; i < leagueData.Matches.Count; i++)
			{
				var matchPreview = leagueData.Matches[i];
				var controller = InstantiateMatchContainer(matchesContainer, matchPreview);

				_activeControllers.RemoveAll(c => c.MatchId == matchPreview.MatchId);
				_activeControllers.Add(controller);

				if (i < leagueData.Matches.Count - 1)
				{
					matchesContainer.Add(Utils.CreateGap(GapDirection.Vertical, 10));
				}
			}
		}

		private MatchItemController InstantiateMatchContainer(VisualElement matchesContainer, MatchPreview matchPreview)
		{
			VisualElement instance = MatchContainer.CloneTree();
			instance.name = "MatchInstance";
			matchesContainer.Add(instance);

			instance.Q<Button>("MatchContainer").clicked += () => panelsContainer.GoToPanel<MatchPanel>(matchPreview.MatchId);

			return new MatchItemController(instance, DefaultImage, matchPreview);
		}

		private async void LoadNextPage()
		{
			_currentPage++;
			await FetchData(append: true);
		}

		private async Task FetchData(bool append)
		{
			loadMoreButton.SetEnabled(false);

			DateTime selectedDate = calendar.value ?? DateTime.Today;
			List<LeagueMatchPreviewDTO> newData;
			bool hasMore;

			if (_filterOngoing)
			{
				(newData, hasMore) = await LoadOngoingMatchPreviews(selectedDate, _currentPage, PAGE_SIZE);
			}
			else
			{
				newData = await LoadMatchPreviews(selectedDate, selectedMatchStatus, _currentPage, PAGE_SIZE);
				hasMore = newData != null && newData.Count >= PAGE_SIZE;
			}

			if (newData != null && newData.Count > 0)
			{
				if (!append) _allLeaguesData.Clear();

				_allLeaguesData.AddRange(newData);
				leaguesListView.Rebuild();

				loadMoreButton.style.display = hasMore ? DisplayStyle.Flex : DisplayStyle.None;
			}
			else
			{
				if (!append)
				{
					_allLeaguesData.Clear();
					leaguesListView.Rebuild();
				}
				loadMoreButton.style.display = DisplayStyle.None;
			}

			bool hasMatches = _allLeaguesData.Count > 0;
			leaguesListView.style.display = hasMatches ? DisplayStyle.Flex : DisplayStyle.None;
			if (emptyMatchesLabel != null)
			{
				emptyMatchesLabel.style.display = hasMatches ? DisplayStyle.None : DisplayStyle.Flex;
			}

			loadMoreButton.SetEnabled(true);
		}

		private async Task<(List<LeagueMatchPreviewDTO> Data, bool HasMore)> LoadOngoingMatchPreviews(DateTime date, int page, int pageSize)
		{
			var liveStatuses = new[]
			{
				MatchStatus.FirstHalf,
				MatchStatus.HalfTime,
				MatchStatus.SecondHalf
			};

			var tasks = liveStatuses.Select(status => LoadMatchPreviews(date, status, page, pageSize)).ToArray();
			var results = await Task.WhenAll(tasks);

			bool hasMore = results.Any(r => r != null && r.Count >= pageSize);
			var merged = MergeLeagueMatches(results);
			return (merged, hasMore);
		}

		private static List<LeagueMatchPreviewDTO> MergeLeagueMatches(IEnumerable<List<LeagueMatchPreviewDTO>> sources)
		{
			var grouped = new Dictionary<(int LeagueId, short Round), LeagueMatchPreviewDTO>();

			foreach (var source in sources)
			{
				if (source == null) continue;

				foreach (var item in source)
				{
					var key = (item.League.LeagueId, item.League.Round);
					if (!grouped.TryGetValue(key, out var target))
					{
						target = new LeagueMatchPreviewDTO
						{
							League = item.League,
							Matches = new List<MatchPreview>()
						};
						grouped[key] = target;
					}

					foreach (var match in item.Matches)
					{
						if (!target.Matches.Any(m => m.MatchId == match.MatchId))
						{
							target.Matches.Add(match);
						}
					}
				}
			}

			foreach (var group in grouped.Values)
			{
				group.Matches.Sort((a, b) => a.StartDate.CompareTo(b.StartDate));
			}

			return grouped.Values
				.OrderBy(g => g.League.LeagueId)
				.ThenBy(g => g.League.Round)
				.ToList();
		}

		private async Task<List<LeagueMatchPreviewDTO>> LoadMatchPreviews(DateTime date, MatchStatus? matchStatus, int page = 1, int pageSize = 20)
		{
			string statusStr = matchStatus.HasValue ? ((int)matchStatus.Value).ToString() : string.Empty;
			string dateParam = date.Date.ToString("yyyy-MM-dd");

			DateTime localDateStart = DateTime.SpecifyKind(date.Date, DateTimeKind.Local);
			int timezoneOffsetMinutes = (int)TimeZoneInfo.Local.GetUtcOffset(localDateStart).TotalMinutes;

			string url = $"https://localhost:7185/goalasso-football/matches/match-previews?date={dateParam}&timezoneOffsetMinutes={timezoneOffsetMinutes}&matchStatus={statusStr}&page={page}&pageSize={pageSize}";

			using (UnityWebRequest request = UnityWebRequest.Get(url))
			{
				await request.SendWebRequest();
				if (request.result != UnityWebRequest.Result.Success) return null;
				return JsonConvert.DeserializeObject<List<LeagueMatchPreviewDTO>>(request.downloadHandler.text);
			}
		}

		private async void ResetFilters()
		{
			_currentPage = 1;
			_activeControllers.Clear();
			await FetchData(append: false);
		}

		private async void OnTick()
		{
			_activeControllers.RemoveAll(c => c.Root == null || c.Root.panel == null);

			foreach (var controller in _activeControllers)
			{
				controller.UpdateUI();
			}

			await RefreshAllData();
		}

		private async Task RefreshAllData()
		{
			if (_allLeaguesData.Count == 0) return;

			DateTime selectedDate = calendar.value ?? DateTime.Today;
			int totalToRefresh = _currentPage * PAGE_SIZE;

			List<LeagueMatchPreviewDTO> freshData = _filterOngoing
				? (await LoadOngoingMatchPreviews(selectedDate, 1, totalToRefresh)).Data
				: await LoadMatchPreviews(selectedDate, selectedMatchStatus, 1, totalToRefresh);

			if (freshData == null) return;

			var freshMatchesMap = new Dictionary<int, MatchPreview>();
			foreach (var league in freshData)
			{
				foreach (var match in league.Matches)
					freshMatchesMap[match.MatchId] = match;
			}

			foreach (var controller in _activeControllers)
			{
				if (freshMatchesMap.TryGetValue(controller.MatchId, out MatchPreview updatedMatch))
				{
					controller.UpdateData(updatedMatch);
					controller.UpdateUI();
				}
			}
		}

		protected override void InitializeStateChildren()
		{
			allMatchesButton.SetActive(true);
			futureMatchesButton.SetActive(false);
			ongoingMatchesButton.SetActive(false);
			endedMatchesButton.SetActive(false);

			calendar.value = DateTime.Today;
			selectedMatchStatus = null;
			_filterOngoing = false;
			isCalendarOpened = false;
			calendar.style.display = DisplayStyle.None;
			calendarButton.Q<Label>().text = DateTime.Today.ToString("dd.MM.yyyy");

			ResetFilters();

			_ticker?.Resume();
		}

		protected override void ClearStateChildren()
		{
			_ticker?.Pause();

			_allLeaguesData.Clear();
			_activeControllers.Clear();
			_currentPage = 1;

			if (leaguesListView != null)
			{
				leaguesListView.itemsSource = null;
				leaguesListView.Rebuild();
				leaguesListView.itemsSource = _allLeaguesData;
				leaguesListView.style.display = DisplayStyle.Flex;
			}

			if (emptyMatchesLabel != null)
			{
				emptyMatchesLabel.style.display = DisplayStyle.None;
			}

			if (loadMoreButton != null)
			{
				loadMoreButton.style.display = DisplayStyle.None;
			}
		}

		protected override void InitializeEvents()
		{
			calendar.RegisterValueChangedCallback(SelectDate);
			calendarButton.RegisterCallback<ClickEvent>(ToggleCalendar);

			allMatchesButton.clicked += () =>
			{
				if (!_filterOngoing && selectedMatchStatus == null) return;

				SetFilterButtons(allMatchesButton);
				_filterOngoing = false;
				selectedMatchStatus = null;
				ResetFilters();
			};

			futureMatchesButton.clicked += () =>
			{
				if (!_filterOngoing && selectedMatchStatus == MatchStatus.Scheduled) return;

				SetFilterButtons(futureMatchesButton);
				_filterOngoing = false;
				selectedMatchStatus = MatchStatus.Scheduled;
				ResetFilters();
			};

			ongoingMatchesButton.clicked += () =>
			{
				if (_filterOngoing) return;

				SetFilterButtons(ongoingMatchesButton);
				_filterOngoing = true;
				selectedMatchStatus = null;
				ResetFilters();
			};

			endedMatchesButton.clicked += () =>
			{
				if (!_filterOngoing && selectedMatchStatus == MatchStatus.Finished) return;

				SetFilterButtons(endedMatchesButton);
				_filterOngoing = false;
				selectedMatchStatus = MatchStatus.Finished;
				ResetFilters();
			};

			loadMoreButton.clicked += LoadNextPage;
		}

		private void SetFilterButtons(Button activeButton)
		{
			allMatchesButton.SetActive(activeButton == allMatchesButton);
			futureMatchesButton.SetActive(activeButton == futureMatchesButton);
			ongoingMatchesButton.SetActive(activeButton == ongoingMatchesButton);
			endedMatchesButton.SetActive(activeButton == endedMatchesButton);
		}

		private void SelectDate(ChangeEvent<DateTime?> selected)
		{
			if (!selected.newValue.HasValue) return;
			calendarButton.Q<Label>().text = selected.newValue.Value.ToString("dd.MM.yyyy");
			calendar.style.display = DisplayStyle.None;
			isCalendarOpened = false;
			ResetFilters();
		}

		private void ToggleCalendar(ClickEvent clickEvent)
		{
			isCalendarOpened = !isCalendarOpened;
			calendar.style.display = isCalendarOpened ? DisplayStyle.Flex : DisplayStyle.None;
		}
	}
}

public class MatchItemController
{
	private readonly Label _statusLabel;
	private readonly Label _scoreLabel;
	private MatchPreview _data;
	public VisualElement Root { get; private set; }
	public int MatchId => _data.MatchId;

	private readonly Image homeLogoImage;
	private readonly Image awayLogoImage;
	private readonly Texture2D defaultImage;

	public MatchItemController(VisualElement root, Texture2D defaultImage, MatchPreview data)
	{
		Root = root;
		_data = data;
		_statusLabel = root.Q<Label>("StatusLabel");
		_scoreLabel = root.Q<Label>("ScoreLabel");

		homeLogoImage = root.Q<Image>("HomeLogoImage");
		awayLogoImage = root.Q<Image>("AwayLogoImage");
		this.defaultImage = defaultImage;

		root.Q<Label>("HomeClubLabel").text = data.HomeClubName ?? "Немає";
		root.Q<Label>("AwayClubLabel").text = data.AwayClubName ?? "Немає";
		root.Q<Label>("StartDateLabel").text = data.StartDate.ToLocalTime().ToString("HH:mm");

		RefreshLogos();
		UpdateUI();
	}

	private void RefreshLogos()
	{
		SetupLogo(homeLogoImage, _data.HomeClubLogo);
		SetupLogo(awayLogoImage, _data.AwayClubLogo);
	}

	private void SetupLogo(Image targetImage, string url)
	{
		if (targetImage == null) return;

		targetImage.image = defaultImage;
		if (!string.IsNullOrEmpty(url))
		{
			targetImage.userData = url;
			LoadImageAsync(url, targetImage);
		}
		else
		{
			targetImage.userData = null;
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
			else
			{
				target.image = defaultImage;
			}
		}
	}

	public void UpdateData(MatchPreview newData) => _data = newData;

	public void UpdateUI()
	{
		bool isLive = _data.MatchStatus == MatchStatus.FirstHalf
			|| _data.MatchStatus == MatchStatus.HalfTime
			|| _data.MatchStatus == MatchStatus.SecondHalf;

		_statusLabel.EnableInClassList("match-status-active", isLive);
		_statusLabel.EnableInClassList("match-status", !isLive);

		if (_data.MatchStatus == MatchStatus.Scheduled)
		{
			_statusLabel.text = _data.MatchStatus.GetEnumDescription();
			_scoreLabel.text = "-";
			return;
		}

		_scoreLabel.text = _data.HomeGoalsCount.HasValue && _data.AwayGoalsCount.HasValue
			? $"{_data.HomeGoalsCount.Value} - {_data.AwayGoalsCount.Value}"
			: "-";

		_statusLabel.text = _data.MatchStatus switch
		{
			MatchStatus.FirstHalf => FormatHalfMinute(_data.CurrentStatusChangedAt!.Value, baseMinute: 0, limitMinute: 45),
			MatchStatus.SecondHalf => FormatHalfMinute(_data.CurrentStatusChangedAt!.Value, baseMinute: 45, limitMinute: 90),
			_ => _data.MatchStatus.GetEnumDescription()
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
}