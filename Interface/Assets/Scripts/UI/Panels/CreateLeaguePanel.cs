using DTO;
using Newtonsoft.Json;
using OMG.UI.DatePickerUITK;
using SimpleFileBrowser;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class CreateLeaguePanel : Panel
	{
		private PanelsContainer panelsContainer;

		private TextField leagueNameField;

		private Image logoPreview;
		private Button uploadLogoButton;
		private byte[] selectedImageBytes;
		private string selectedImagePath;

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
			logoPreview = this.Q<Image>("LogoPreview");
			uploadLogoButton = this.Q<Button>("UploadLogoButton");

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

			clubResultList.makeItem = () =>
			{
				var label = new Label();
				label.style.paddingLeft = 15;
				label.style.paddingRight = 15;
				label.style.justifyContent = Justify.Center;
				label.style.height = Length.Percent(100);
				label.style.fontSize = 18;
				label.style.color = Color.white;
				return label;
			};

			clubResultList.bindItem = (element, i) =>
			{
				if (i < _filteredClubData.Count)
				{
					(element as Label).text = _filteredClubData[i].ClubName;
				}
			};

			clubResultList.itemsSource = _filteredClubData;

			clubSearchInput.RegisterValueChangedCallback(evt => FilterClubData(evt.newValue));

			clubResultList.selectionChanged += (objects) =>
			{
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
					var clubImage = leagueClubPreviewContainerInstance.Q<Image>("HomeClubImage");
					if (clubImage != null)
					{
						Texture2D fallbackLogo = clubImage.image as Texture2D;
						Utils.LoadImageAsync(clubImage, selectedClub.LogoPhoto, fallbackLogo);
					}

					clubSearchInput.SetValueWithoutNotify(string.Empty);
					clubResultList.style.display = DisplayStyle.None;
				}
			};

			clubSearchInput.RegisterCallback<FocusOutEvent>(evt =>
			{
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

		protected override void ClearStateChildren()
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
			selectedImageBytes = null;
			selectedImagePath = null;
			if (logoPreview != null)
			{
				logoPreview.image = null;
			}

			if (leagueNameField != null)
			{
				leagueNameField.value = string.Empty;
			}

			DateTime defaultDate = DateTime.Today.AddDays(1);

			if (startDateButton != null && startDateCalendar != null)
			{
				startDateCalendar.CurrentDate = defaultDate;
				startDateCalendar.value = defaultDate;
				startDateCalendar.style.display = DisplayStyle.None;
				isStartDateCalendarOpened = false;
				var startLabel = startDateButton.Q<Label>();
				if (startLabel != null) startLabel.text = defaultDate.ToString("dd.MM.yyyy");
			}

			if (endDateButton != null && endDateCalendar != null)
			{
				DateTime defaultEndDate = defaultDate.AddMonths(9);
				endDateCalendar.CurrentDate = defaultEndDate;
				endDateCalendar.value = defaultEndDate;
				endDateCalendar.style.display = DisplayStyle.None;
				isEndDateCalendarOpened = false;
				var endLabel = endDateButton.Q<Label>();
				if (endLabel != null) endLabel.text = defaultEndDate.ToString("dd.MM.yyyy");
			}
		}

		private void OpenFileBrowser()
		{
			FileBrowser.SetFilters(true, new FileBrowser.Filter("PNG Images", ".png"));
			FileBrowser.SetDefaultFilter(".png");

			FileBrowser.ShowLoadDialog((paths) =>
			{
				if (paths == null || paths.Length == 0) return;

				if (Utils.TryLoadPngImage(paths[0], pagesContainer, out byte[] bytes, out Texture2D tex))
				{
					selectedImagePath = paths[0];
					selectedImageBytes = bytes;
					if (logoPreview != null)
					{
						logoPreview.image = tex;
					}
				}
			},
			null,
			FileBrowser.PickMode.Files, false, null, null, "Виберіть логотип ліги", "Завантажити");
		}

		protected override void InitializeEvents()
		{
			if (uploadLogoButton != null)
			{
				uploadLogoButton.clicked += OpenFileBrowser;
			}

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

			startDateCalendar.RegisterValueChangedCallback(selected =>
			{
				SelectDate(selected, startDateCalendar, startDateButton);
				isStartDateCalendarOpened = false;
			});

			endDateCalendar.RegisterValueChangedCallback(selected =>
			{
				SelectDate(selected, endDateCalendar, endDateButton);
				isEndDateCalendarOpened = false;
			});

			createButton.clicked += async () =>
			{
				if (!AreFieldsValid()) return;

				await CreateLeague(
					leagueNameField.value.Trim(),
					startDateCalendar.value.Value,
					endDateCalendar.value.Value,
					_selectedClubData.Select(c => c.ClubId).ToList()
				);
			};
		}

		private void SelectDate(ChangeEvent<DateTime?> selected, DatePicker calendar, Button button)
		{
			if (!selected.newValue.HasValue) return;
			button.Q<Label>().text = selected.newValue.Value.ToString("dd.MM.yyyy");
			calendar.style.display = DisplayStyle.None;
		}

		private bool AreFieldsValid()
		{
			if (!Utils.ValidateLeagueName(leagueNameField.value, pagesContainer))
			{
				return false;
			}

			if (!startDateCalendar.value.HasValue || !endDateCalendar.value.HasValue)
			{
				pagesContainer.ShowError("Оберіть дати початку та завершення ліги");
				return false;
			}

			if (startDateCalendar.value.Value.Date <= DateTime.Today)
			{
				pagesContainer.ShowError("Дата початку ліги повинна бути у майбутньому");
				return false;
			}

			if (endDateCalendar.value.Value.Date <= startDateCalendar.value.Value.Date)
			{
				pagesContainer.ShowError("Дата завершення ліги має бути пізнішою за дату початку");
				return false;
			}

			if (_selectedClubData == null || _selectedClubData.Count < 10)
			{
				pagesContainer.ShowError("Кількість клубів має бути не менше 10");
				return false;
			}

			if (selectedImageBytes == null || selectedImageBytes.Length == 0)
			{
				pagesContainer.ShowError("Будь ласка, завантажте логотип ліги");
				return false;
			}

			if (selectedImageBytes.Length > Utils.MAX_IMAGE_SIZE)
			{
				pagesContainer.ShowError("Файл занадто великий! Максимальний розмір – 2 МБ");
				return false;
			}

			return true;
		}

		private async Task CreateLeague(string leagueName, DateTime startDate, DateTime endDate, List<int> leagueClubs)
		{
			string url = "https://localhost:7185/goalasso-football/leagues/generate-draft-schedule";

			var temp = new LeagueGeneratePayload
			{
				leagueName = leagueName,
				startDate = startDate.ToString("yyyy-MM-dd"),
				endDate = endDate.ToString("yyyy-MM-dd"),
				clubIds = leagueClubs
			};

			string serializedData = JsonConvert.SerializeObject(temp);

			createButton.SetEnabled(false);

			using (UnityWebRequest request = UnityWebRequest.Post(url, serializedData, "application/json"))
			{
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
					var generatedMatches = JsonConvert.DeserializeObject<List<ProposedMatchDTO>>(request.downloadHandler.text);

					foreach (var match in generatedMatches)
					{
						match.PlannedDate = match.PlannedDate.Kind == DateTimeKind.Utc
							? match.PlannedDate
							: match.PlannedDate.ToUniversalTime();
					}

					var leagueCreateRequest = new LeagueCreateRequest
					{
						LeagueName = leagueName,
						LogoPhoto = null,
						LogoFileBytes = selectedImageBytes,
						LogoFileName = string.IsNullOrEmpty(selectedImagePath) ? null : Path.GetFileName(selectedImagePath),
						StartDate = startDate.Date,
						EndDate = endDate.Date,
						ClubIds = leagueClubs,
						ApprovedMatches = generatedMatches
					};

					var schedulePanel = panelsContainer.Q<MatchSchedulePanel>();
					panelsContainer.GoToPanel<MatchSchedulePanel>();
					schedulePanel?.SetSchedule(leagueCreateRequest);
				}
				else
				{
					pagesContainer.ShowError(Utils.ExtractErrorMessage(request));
				}
			}

			createButton.SetEnabled(true);
		}

		private struct LeagueGeneratePayload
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
		public string LogoPhoto { get; set; }
		[JsonIgnore] public byte[] LogoFileBytes { get; set; }
		[JsonIgnore] public string LogoFileName { get; set; }
		public DateTime StartDate { get; set; }
		public DateTime EndDate { get; set; }
		public List<int> ClubIds { get; set; }
		public List<ProposedMatchDTO> ApprovedMatches { get; set; }
	}
}