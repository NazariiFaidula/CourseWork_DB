using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;
using DTO;
using OMG.UI.DatePickerUITK;
using System.Threading.Tasks;

namespace UIElements
{
	[UxmlElement]
	public partial class CreateLeaguePanel : Panel
	{
		private PanelsContainer panelsContainer;

		private TextField leagueNameField;

		private Button startDateButton;
		private DatePicker startDateCalendar;
		private bool isStartDateCalendarOpened;

		private Button endDateButton;
		private DatePicker endDateCalendar;
		private bool isEndDateCalendarOpened;

		private TextField clubSearchInput;
		private ListView clubResultList;
		private List<LeagueClubPreviewDTO> _allClubData = new List<LeagueClubPreviewDTO>();
		private List<LeagueClubPreviewDTO> _filteredClubData = new List<LeagueClubPreviewDTO>();
		private List<LeagueClubPreviewDTO> _selectedClubData = new List<LeagueClubPreviewDTO>();

		private VisualElement clubsContainer;

		[UxmlAttribute]
		public VisualTreeAsset LeagueClubPreviewContainer { get; set; }

		private Button createButton;

		private PagesContainer pagesContainer;

		protected override void InitializeOnce()
		{
			pagesContainer = this.panel.visualTree.Q<PagesContainer>();
			panelsContainer = this.panel.visualTree.Q<PanelsContainer>();

			leagueNameField = this.Q<TextField>("LeagueNameField");

			clubSearchInput = this.Q<TextField>("ClubSearchInput");
			clubResultList = this.Q<ListView>("ClubResultList");

			startDateButton = this.Q<Button>("StartDateButton");
			startDateCalendar = this.Q<DatePicker>("StartDateCalendar");

			endDateButton = this.Q<Button>("EndDateButton");
			endDateCalendar = this.Q<DatePicker>("EndDateCalendar");

			clubsContainer = this.Q<VisualElement>("ClubsContainer");

			createButton = this.Q<Button>("CreateButton");

			startDateCalendar.ClickAgainToDeselect = false;
			endDateCalendar.ClickAgainToDeselect = false;

			clubResultList.makeItem = () => {
				var label = new Label();
				label.style.paddingLeft = 15;
				label.style.paddingRight = 15;
				label.style.justifyContent = Justify.Center;
				label.style.height = Length.Percent(100);
				label.style.fontSize = 18;
				label.style.color = Color.white;
				return label;
			};

			clubResultList.bindItem = (element, i) => {
				if (i < _filteredClubData.Count)
				{
					(element as Label).text = _filteredClubData[i].ClubName;
				}
			};

			clubResultList.itemsSource = _filteredClubData;

			clubSearchInput.RegisterValueChangedCallback(evt => FilterClubData(evt.newValue));

			clubResultList.selectionChanged += (objects) => {
				var selectedClub = objects.FirstOrDefault() as LeagueClubPreviewDTO;
				if (selectedClub != null)
				{
					_selectedClubData.Add(selectedClub);
					_filteredClubData.Remove(selectedClub);

					VisualElement leagueClubPreviewContainerInstance = LeagueClubPreviewContainer.CloneTree();
					clubsContainer.Add(leagueClubPreviewContainerInstance);

					leagueClubPreviewContainerInstance.Q<Button>("LeagueClubContainer").clicked += () => panelsContainer.GoToPanel<ClubPanel>(selectedClub.ClubId);
					leagueClubPreviewContainerInstance.Q<Button>("RemoveButton").clicked += () =>
					{
						_filteredClubData.Add(selectedClub);
						_selectedClubData.Remove(selectedClub);
						clubsContainer.Remove(leagueClubPreviewContainerInstance);
					};

					leagueClubPreviewContainerInstance.Q<Label>("ClubNameLabel").text = selectedClub.ClubName;

					clubSearchInput.SetValueWithoutNotify(string.Empty);
					clubResultList.style.display = DisplayStyle.None;
				}
			};

			clubSearchInput.RegisterCallback<FocusOutEvent>(evt => {
				clubSearchInput.schedule.Execute(() => clubResultList.style.display = DisplayStyle.None).StartingIn(150);
			});

			AssignTabButton("LeagueTabButton");
			InitializeEvents();
		}

		protected override async void InitializeStateChildren()
		{
			ClearFields();

			List<LeagueClubPreviewDTO> clubData = await Utils.LoadPreviewData<LeagueClubPreviewDTO>("clubs", "league-previews");
			if (clubData != null) _allClubData = clubData;
		}

		private void FilterClubData(string searchTerm)
		{
			if (string.IsNullOrWhiteSpace(searchTerm) || searchTerm.Length < 1)
			{
				clubResultList.style.display = DisplayStyle.None;
				return;
			}


			_filteredClubData.Clear();
			var matches = _allClubData
				.Where(x => x.ClubName.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) && !_selectedClubData.Contains(x))
				.ToList();

			_filteredClubData.AddRange(matches);

			clubResultList.Rebuild();
			clubResultList.style.display = _filteredClubData.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;

			clubResultList.ClearSelection();
		}

		public override void ClearState()
		{
			_allClubData?.Clear();
			_filteredClubData?.Clear();
			_selectedClubData?.Clear();
			clubResultList?.ClearSelection();
			clubsContainer?.Clear();

			ClearFields();
		}

		private void ClearFields()
		{
			if (leagueNameField != null)
			{
				leagueNameField.value = string.Empty;
			}
			if (startDateButton != null && startDateCalendar != null)
			{
				startDateCalendar.CurrentDate = DateTime.Today;
				startDateCalendar.value = DateTime.Today;
			}
			if (endDateButton != null && endDateCalendar != null)
			{
				endDateCalendar.CurrentDate = DateTime.Today;
				endDateCalendar.value = DateTime.Today;
			}
		}

		protected override void InitializeEvents()
		{
			startDateButton.clicked += () =>
			{
				isStartDateCalendarOpened = !isStartDateCalendarOpened;
				startDateCalendar.style.display = isStartDateCalendarOpened ? DisplayStyle.Flex : DisplayStyle.None;
			};

			endDateButton.clicked += () =>
			{
				isEndDateCalendarOpened = !isEndDateCalendarOpened;
				endDateCalendar.style.display = isEndDateCalendarOpened ? DisplayStyle.Flex : DisplayStyle.None;
			};

			startDateCalendar.RegisterValueChangedCallback((selected) => SelectDate(selected, startDateCalendar, startDateButton));
			endDateCalendar.RegisterValueChangedCallback((selected) => SelectDate(selected, endDateCalendar, endDateButton));

			createButton.clicked += async () =>
			{
				if (!AreFieldsValid())
				{
					return;
				}
				await CreateLeague
				(
					leagueNameField.text,
					startDateCalendar.value.Value,
					endDateCalendar.value.Value,
					_selectedClubData.Select(c => c.ClubId).ToList()
				);
			};
		}

		private void SelectDate(ChangeEvent<DateTime?> selected, DatePicker calendar, Button button)
		{
			button.Q<Label>().text = selected.newValue.Value.ToString("dd.MM.yyyy");
			calendar.style.display = DisplayStyle.None;
		}

		private bool AreFieldsValid()
		{
			if (leagueNameField.text.Length < 3 || leagueNameField.text.Length > 30)
			{
				pagesContainer.ShowError("Довжина назви ліги має бути від 3 до 30 символів");
				return false;
			}

			if (!Regex.IsMatch(leagueNameField.text, @"^[А-Яа-яІіЇїЄє0-9 '-]+$"))
			{
				pagesContainer.ShowError("Ім'я ліги введено некоректно");
				return false;
			}

			if(_selectedClubData == null || _selectedClubData.Count < 10)
			{
				pagesContainer.ShowError("Кільксть клубів має бути не менше 10");
				return false;
			}

			return true;
		}

		private async Task CreateLeague(string leagueName, DateTime startDate, DateTime endDate, List<int> leagueClubs)
		{
			string url = "https://localhost:7185/goalasso-football/leagues/generate-draft-schedule";

			Temp temp = new Temp()
			{
				leagueName = leagueName,
				startDate = startDate.ToString("yyyy-MM-dd"),
				endDate = endDate.ToString("yyyy-MM-dd"),
				clubIds = leagueClubs
			};

			string serializedData = JsonConvert.SerializeObject(temp);

			using (UnityWebRequest request = UnityWebRequest.Post(url, serializedData, "application/json"))
			{
				// Додаємо Bearer токен із PlayerPrefs
				string token = PlayerPrefs.GetString("accessToken");
				if (!string.IsNullOrEmpty(token))
				{
					request.SetRequestHeader("Authorization", "Bearer " + token);
				}

				UnityWebRequestAsyncOperation operation = request.SendWebRequest();

				while (!operation.isDone)
				{
					await Task.Yield();
				}

				if (request.result == UnityWebRequest.Result.Success)
				{
					// 1. Отримуємо дані з відповіді сервера
					var generatedMatches = JsonConvert.DeserializeObject<List<ProposedMatchDTO>>(request.downloadHandler.text);

					foreach (var match in generatedMatches)
					{
						// Переконуємось, що час переведено в UTC перед відправкою
						match.MatchDate = match.MatchDate.ToUniversalTime();
					}

					LeagueCreateRequest leagueCreateRequest = new LeagueCreateRequest()
					{
						LeagueName = leagueName,
						StartDate = startDate,
						EndDate = endDate,
						ClubIds = leagueClubs,
						ApprovedMatches = generatedMatches
					};
					var schedulePanel = panelsContainer.Q<MatchSchedulePanel>();
					if (schedulePanel != null)
					{
						schedulePanel.SetSchedule(leagueCreateRequest);
					}
					panelsContainer.GoToPanel<MatchSchedulePanel>();

					// 4. ПЕРЕДАЄМО ДАНІ після переходу, щоб вони не затерлися
				}
				else
				{
					Debug.Log(request.downloadHandler.text);
					pagesContainer.ShowError($"Помилка при створенні ліги: {request.downloadHandler.text}");
				}
			}
		}

		struct Temp
		{
			public string leagueName;
			public string startDate;
			public string endDate;
			public List<int> clubIds;
		}

		
	}

	public class LeagueCreateRequest
	{
		public string LeagueName { get; set; }
		public DateTime StartDate { get; set; }
		public DateTime EndDate { get; set; }
		public List<int> ClubIds { get; set; }
		public List<ProposedMatchDTO> ApprovedMatches { get; set; }
	}
}