using DTO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using OMG.UI.DatePickerUITK;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UIElements;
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

		[UxmlAttribute]
		public Texture2D DefaultImage { get; set; }

		protected override void InitializeOnce()
		{
			panelsContainer = this.panel.visualTree.Q<PanelsContainer>("PanelsContainer");
			leaguesListView = this.Q<ListView>("LeaguesListView");
			loadMoreButton = this.Q<Button>("LoadMoreButton");
			calendar = this.Q<DatePicker>("Calendar");
			calendarButton = this.Q<Button>("CalendarButton");

			allMatchesButton = this.Q<Button>("AllMatchesButton");
			futureMatchesButton = this.Q<Button>("FutureMatchesButton");
			ongoingMatchesButton = this.Q<Button>("OngoingMatchesButton");
			endedMatchesButton = this.Q<Button>("EndedMatchesButton");

			// Налаштування ListView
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
			// ВИПРАВЛЕНО: Dynamic замість DynamicHeight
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

			// Налаштування кнопки
			leagueButton.clickable = new Clickable(() =>
				panelsContainer.GoToPanel<LeaguePanel>(leagueData.League.LeagueId));

			// Текстові дані
			element.Q<Label>("LeagueName").text = leagueData.League.LeagueName;
			element.Q<Label>("LeagueRound").text = $"Раунд {leagueData.League.Round}";
			// ----------------------------------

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

			var controller = new MatchItemController(instance, DefaultImage, matchPreview);
			return controller;
		}

		private async void LoadNextPage()
		{
			_currentPage++;
			await FetchData(append: true);
		}

		private async Task FetchData(bool append)
		{
			Debug.Log($"[API] Requesting Page: {_currentPage}");
			loadMoreButton.SetEnabled(false);

			var newData = await LoadMatchPreviews(calendar.value.Value, selectedMatchStatus, _currentPage, PAGE_SIZE);

			if (newData != null && newData.Count > 0)
			{
				Debug.Log($"[API] Received {newData.Count} leagues");
				if (!append) _allLeaguesData.Clear();

				_allLeaguesData.AddRange(newData);
				leaguesListView.Rebuild();

				// Керування видимістю кнопки "Завантажити ще"
				loadMoreButton.style.display = newData.Count < PAGE_SIZE ? DisplayStyle.None : DisplayStyle.Flex;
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

			loadMoreButton.SetEnabled(true);
		}

		// ВИПРАВЛЕНО: Додано значення за замовчуванням, щоб метод працював у RefreshAllData
		private async Task<List<LeagueMatchPreviewDTO>> LoadMatchPreviews(DateTime date, MatchStatus? matchStatus, int page = 1, int pageSize = 20)
		{
			string statusStr = matchStatus.HasValue ? ((int)matchStatus.Value).ToString() : "";

			// Додаємо offset у запит
			string url = $"https://localhost:7185/goalasso-football/matches/match-previews?date={date.Date.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ")}&matchStatus={statusStr}&page={page}&pageSize={pageSize}";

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
			// Очищуємо список від контролерів, чиї VisualElement вже видалені з ієрархії (скролListView)
			_activeControllers.RemoveAll(c => c.Root == null || c.Root.panel == null);

			foreach (var controller in _activeControllers)
			{
				controller.UpdateUI();
			}

			await RefreshAllData();
		}

		private async Task RefreshAllData()
		{
			// Обмежуємо частоту запитів, якщо даних дуже багато
			if (_allLeaguesData.Count == 0) return;

			int totalToRefresh = _currentPage * PAGE_SIZE;
			var freshData = await LoadMatchPreviews(calendar.value.Value, selectedMatchStatus, 1, totalToRefresh);

			if (freshData == null) return;

			// Створюємо карту свіжих даних
			var freshMatchesMap = new Dictionary<int, MatchPreview>();
			foreach (var league in freshData)
			{
				foreach (var match in league.Matches)
					freshMatchesMap[match.MatchId] = match;
			}

			// Оновлюємо тільки ті контролери, які зараз "живі" в пам'яті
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
			// Скидаємо візуальний стан кнопок
			allMatchesButton.SetActive(true);
			futureMatchesButton.SetActive(false);
			ongoingMatchesButton.SetActive(false);
			endedMatchesButton.SetActive(false);

			// Скидаємо фільтри (дата та статус)
			calendar.value = DateTime.Today;
			selectedMatchStatus = null;
			calendarButton.Q<Label>().text = DateTime.Today.ToString("dd.MM.yyyy");

			// Запускаємо повне перезавантаження даних з першої сторінки
			ResetFilters();

			// Відновлюємо роботу тікера оновлення хвилин
			_ticker?.Resume();
		}

		public override void ClearState()
		{
			// Зупиняємо оновлення
			_ticker?.Pause();

			// Очищуємо дані
			_allLeaguesData.Clear();
			_activeControllers.Clear();
			_currentPage = 1;

			// Очищуємо ListView візуально
			if (leaguesListView != null)
			{
				leaguesListView.itemsSource = null; // Тимчасово відв'язуємо
				leaguesListView.Rebuild();
				leaguesListView.itemsSource = _allLeaguesData; // Прив'язуємо назад порожній список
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
				if (selectedMatchStatus == null)
				{
					return;
				}

				allMatchesButton.SetActive(true);
				futureMatchesButton.SetActive(false);
				ongoingMatchesButton.SetActive(false);
				endedMatchesButton.SetActive(false);

				selectedMatchStatus = null;
				ResetFilters();
			};

			futureMatchesButton.clicked += () =>
			{
				if (selectedMatchStatus == MatchStatus.Scheduled)
				{
					return;
				}

				allMatchesButton.SetActive(false);
				futureMatchesButton.SetActive(true);
				ongoingMatchesButton.SetActive(false);
				endedMatchesButton.SetActive(false);

				selectedMatchStatus = MatchStatus.Scheduled;
				ResetFilters();
			};

			ongoingMatchesButton.clicked += () =>
			{
				if (selectedMatchStatus == MatchStatus.Live)
				{
					return;
				}

				allMatchesButton.SetActive(false);
				futureMatchesButton.SetActive(false);
				ongoingMatchesButton.SetActive(true);
				endedMatchesButton.SetActive(false);

				selectedMatchStatus = MatchStatus.Live;
				ResetFilters();
			};

			endedMatchesButton.clicked += () =>
			{
				if (selectedMatchStatus == MatchStatus.Finished)
				{
					return;
				}

				allMatchesButton.SetActive(false);
				futureMatchesButton.SetActive(false);
				ongoingMatchesButton.SetActive(false);
				endedMatchesButton.SetActive(true);

				selectedMatchStatus = MatchStatus.Finished;
				ResetFilters();
			};

			loadMoreButton.clicked += LoadNextPage;
		}

		private void SelectDate(ChangeEvent<DateTime?> selected)
		{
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

		private async void LoadLeagueLogo(string url, Image target)
		{
			if (string.IsNullOrEmpty(url) || target == null) return;

			using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(url))
			{
				var operation = request.SendWebRequest();
				while (!operation.isDone) await Task.Yield();

				if (request.result == UnityWebRequest.Result.Success)
				{
					// Перевірка актуальності через userData
					if (target.userData != null && target.userData.ToString() == url)
					{
						target.image = DownloadHandlerTexture.GetContent(request);
					}
					else
					{
						target.image = DefaultImage;
					}
				}
			}
		}
	}
}


public class MatchItemController
{
	private Label _statusLabel;
	private Label _scoreLabel;
	private MatchPreview _data;
	public VisualElement Root { get; private set; } // Додано для перевірки "живучості" елемента
	public int MatchId => _data.MatchId;

	private Image homeLogoImage;
	private Image awayLogoImage;

	private Texture2D defaultImage;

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

		targetImage.image = null; // Скидаємо старе
		if (!string.IsNullOrEmpty(url))
		{
			targetImage.userData = url; // Мітка для перевірки актуальності запиту
			LoadImageAsync(url, targetImage);
		}
		else
		{
			targetImage.image = defaultImage;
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
				// Перевіряємо, чи цей Image все ще чекає цей URL (щоб не було "мерехтіння" при скролі)
				if (target.userData != null && target.userData.ToString() == url)
				{
					target.image = DownloadHandlerTexture.GetContent(request);
				}
				else
				{
					target.image = defaultImage;
				}
			}
		}
	}

	public void UpdateData(MatchPreview newData) => _data = newData;

	public void UpdateUI()
	{
		if (_data.MatchStatus == MatchStatus.Scheduled)
		{
			_statusLabel.text = _data.MatchStatus.GetEnumDescription();
			_scoreLabel.text = "-";
			return;
		}

		_scoreLabel.text = $"{_data.HomeGoalsCount} - {_data.AwayGoalsCount}";

		if (_data.MatchStatus == MatchStatus.Live)
		{
			_statusLabel.text = CalculateMinute();
		}
		else
		{
			_statusLabel.text = _data.MatchStatus.GetEnumDescription();
		}
	}

	private string CalculateMinute()
	{
		DateTime now = DateTime.UtcNow;

		DateTime startUtc = _data.StartDate.ToUniversalTime();

		if (!_data.BreakInfo.HasValue)
		{
			int totalMinutes = (int)Math.Ceiling((now - startUtc).TotalMinutes);
			return FormatMatchTime(totalMinutes, 45);
		}

		var info = _data.BreakInfo.Value;
		DateTime breakStartUtc = info.BreakStart.Value.ToUniversalTime();

		double minutesSinceBreakStart = (now - breakStartUtc).TotalMinutes;

		if (minutesSinceBreakStart < 15)
		{
			return "Перерва";
		}

		int totalMinutesAfterBreak = (int)Math.Ceiling(minutesSinceBreakStart - 15);

		int baseMinutes = 45 * info.TimeNumber.Value;

		if (totalMinutesAfterBreak <= 45)
		{
			return $"{baseMinutes + totalMinutesAfterBreak}'";
		}
		else
		{
			int fullTime = baseMinutes + 45;
			int addedMinute = totalMinutesAfterBreak - 45;
			return $"{fullTime}+{addedMinute}'";
		}
	}

	private string FormatMatchTime(int totalMinutes, int limit)
	{
		if (totalMinutes <= limit)
		{
			return $"{totalMinutes}'";
		}
		int added = totalMinutes - limit;
		return $"{limit}+{added}'";
	}
}