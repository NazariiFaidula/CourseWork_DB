using DTO;
using Newtonsoft.Json;
using OMG.UI.DatePickerUITK;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;
using SimpleFileBrowser;
using System.IO;

namespace UIElements
{
	[UxmlElement]
	public partial class CreatePlayerPanel : Panel
	{
		private TextField fullNameField;

		private TextField shirtNameField;

		private DropdownField positionDropdown;

		private TextField clubSearchInput;
		private ListView clubResultList;
		private List<ClubPreviewDTO> _allClubData = new List<ClubPreviewDTO>();
		private List<ClubPreviewDTO> _filteredClubData = new List<ClubPreviewDTO>();
		private int? selectedClubId;

		private Button birthDateButton;
		private DatePicker birthDateCalendar;
		private bool isBirthDateCalendarOpened;

		private TextField countrySearchInput;
		private ListView countryResultList;
		private List<string> _allCountryData = new List<string>();
		private List<string> _filteredCountryData = new List<string>();
		private string selectedCountryName;

		private IntegerField marketValueField;

		private Button contractEndDateButton;
		private DatePicker contractEndDateCalendar;
		private bool isContractEndCalendarOpened;

		private Button createButton;

		private Image photoPreview;
		private Button uploadPhotoButton;
		private byte[] selectedImageBytes;
		private string selectedImagePath;

		private PagesContainer pagesContainer;

		protected override void InitializeOnce()
		{
			pagesContainer = this.panel.visualTree.Q<PagesContainer>();

			fullNameField = this.Q<TextField>("FullNameField");

			shirtNameField = this.Q<TextField>("ShirtNameField");

			positionDropdown = this.Q<DropdownField>("PositionDropdown");

			clubSearchInput = this.Q<TextField>("ClubSearchInput");
			clubResultList = this.Q<ListView>("ClubResultList");

			birthDateButton = this.Q<Button>("BirthDateButton");
			birthDateCalendar = this.Q<DatePicker>("BirthDateCalendar");

			countrySearchInput = this.Q<TextField>("CountrySearchInput");
			countryResultList = this.Q<ListView>("CountryResultList");

			marketValueField = this.Q<IntegerField>("MarketValueField");

			contractEndDateButton = this.Q<Button>("ContractEndDateButton");
			contractEndDateCalendar = this.Q<DatePicker>("ContractEndCalendar");

			createButton = this.Q<Button>("CreateButton");

			photoPreview = this.Q<Image>("PhotoPreview");
			uploadPhotoButton = this.Q<Button>("UploadPhotoButton");

			birthDateCalendar.ClickAgainToDeselect = false;

			contractEndDateCalendar.ClickAgainToDeselect = false;

			birthDateCalendar.MinYear = DateTime.Today.AddYears(-100).Year;
			birthDateCalendar.MaxYear = DateTime.Today.AddYears(-16).Year;
			birthDateCalendar.value = DateTime.Today.AddYears(-16);

			contractEndDateCalendar.MinYear = DateTime.Today.AddYears(-100).Year;
			contractEndDateCalendar.CurrentDate = DateTime.Today;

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
				var selectedClub = objects.FirstOrDefault() as ClubPreviewDTO;
				if (selectedClub != null)
				{
					selectedClubId = selectedClub.ClubId;
					marketValueField.SetEnabled(true);
					contractEndDateButton.SetEnabled(true);
					clubSearchInput.SetValueWithoutNotify(selectedClub.ClubName);
					clubResultList.style.display = DisplayStyle.None;
				}
			};

			clubSearchInput.RegisterCallback<FocusOutEvent>(evt => {
				clubSearchInput.schedule.Execute(() => clubResultList.style.display = DisplayStyle.None).StartingIn(150);
			});

			List<string> countries = GeographicData.CountryCities.Keys.ToList();
			if (countries != null) _allCountryData = countries;

			countryResultList.makeItem = () => {
				var label = new Label();
				label.style.paddingLeft = 15;
				label.style.paddingRight = 15;
				label.style.justifyContent = Justify.Center;
				label.style.height = Length.Percent(100);
				label.style.fontSize = 18;
				label.style.color = Color.white;
				return label;
			};

			countryResultList.bindItem = (element, i) => {
				if (i < _filteredCountryData.Count)
				{
					(element as Label).text = _filteredCountryData[i];
				}
			};

			countryResultList.itemsSource = _filteredCountryData;

			countrySearchInput.RegisterValueChangedCallback(evt => FilterCountryData(evt.newValue));

			countryResultList.selectionChanged += (objects) => {
				var selectedCountry = objects.FirstOrDefault() as string;
				if (selectedCountry != null)
				{
					selectedCountryName = selectedCountry;
					countrySearchInput.SetValueWithoutNotify(selectedCountry);
					countryResultList.style.display = DisplayStyle.None;
				}
			};

			countrySearchInput.RegisterCallback<FocusOutEvent>(evt => {
				countrySearchInput.schedule.Execute(() => countryResultList.style.display = DisplayStyle.None).StartingIn(150);
			});

			AssignTabButton("PlayerTabButton");
			InitializeEvents();
		}

		protected override async void InitializeStateChildren()
		{
			ClearFields();

			List<ClubPreviewDTO> clubData = await Utils.LoadPreviewData<ClubPreviewDTO>("clubs");
			if (clubData != null) _allClubData = clubData;
		}

		private void FilterClubData(string searchTerm)
		{
			selectedClubId = null;
			marketValueField.SetEnabled(false);
			contractEndDateButton.SetEnabled(false);
			marketValueField.value = 0;
			birthDateCalendar.CurrentDate = DateTime.Today.AddYears(-16);
			if (string.IsNullOrWhiteSpace(searchTerm) || searchTerm.Length < 1)
			{
				clubResultList.style.display = DisplayStyle.None;
				return;
			}


			_filteredClubData.Clear();
			var matches = _allClubData
				.Where(x => x.ClubName.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))
				.ToList();

			_filteredClubData.AddRange(matches);

			clubResultList.Rebuild();
			clubResultList.style.display = _filteredClubData.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;

			clubResultList.ClearSelection();
		}

		private void FilterCountryData(string searchTerm)
		{
			selectedCountryName = null;
			if (string.IsNullOrWhiteSpace(searchTerm) || searchTerm.Length < 1)
			{
				countryResultList.style.display = DisplayStyle.None;
				return;
			}
			_filteredCountryData.Clear();
			var matches = _allCountryData
				.Where(x => x.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))
				.ToList();

			_filteredCountryData.AddRange(matches);

			countryResultList.Rebuild();
			countryResultList.style.display = _filteredCountryData.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;

			countryResultList.ClearSelection();
		}

		public override void ClearState()
		{
			selectedImageBytes = null;
			selectedImagePath = null;
			if (photoPreview != null) photoPreview.image = null;
			selectedClubId = null;
			selectedCountryName = null;
			_allClubData?.Clear();
			_filteredClubData?.Clear();
			_filteredCountryData?.Clear();
			clubResultList?.ClearSelection();
			countryResultList?.ClearSelection();

			ClearFields();
		}

		private void ClearFields()
		{
			marketValueField?.SetEnabled(false);
			contractEndDateButton?.SetEnabled(false);
			if (fullNameField != null)
			{
				fullNameField.value = string.Empty;
			}
			if (shirtNameField != null)
			{
				shirtNameField.value = string.Empty;
			}
			if (positionDropdown != null)
			{
				positionDropdown.index = 0;
			}
			if (clubSearchInput != null)
			{
				clubSearchInput.value = string.Empty;
			}
			if (birthDateButton != null && birthDateCalendar != null)
			{
				birthDateCalendar.CurrentDate = DateTime.Today.AddYears(-16);
			}
			if (countrySearchInput != null)
			{
				countrySearchInput.value = string.Empty;
			}
			if (marketValueField != null)
			{
				marketValueField.value = 0;
			}
			if(contractEndDateButton != null && contractEndDateCalendar != null)
			{
				contractEndDateCalendar.value = DateTime.Today;
			}
		}

		protected override void InitializeEvents()
		{
			uploadPhotoButton.clicked += OpenFileBrowser;

			birthDateButton.clicked += () =>
			{
				isBirthDateCalendarOpened = !isBirthDateCalendarOpened;
				birthDateCalendar.style.display = isBirthDateCalendarOpened ? DisplayStyle.Flex : DisplayStyle.None;
			};

			contractEndDateButton.clicked += () =>
			{
				isContractEndCalendarOpened = !isContractEndCalendarOpened;
				contractEndDateCalendar.style.display = isContractEndCalendarOpened ? DisplayStyle.Flex : DisplayStyle.None;
			};

			birthDateCalendar.RegisterValueChangedCallback((selected) => SelectDate(selected, birthDateCalendar, birthDateButton));
			contractEndDateCalendar.RegisterValueChangedCallback((selected) => SelectDate(selected, contractEndDateCalendar, contractEndDateButton));

			createButton.clicked += async () =>
			{
				if (!AreFieldsValid())
				{
					return;
				}
				await CreatePlayer();
			};
		}

		private void SelectDate(ChangeEvent<DateTime?> selected, DatePicker calendar, Button button)
		{
			button.Q<Label>().text = selected.newValue.Value.ToString("dd.MM.yyyy");
			calendar.style.display = DisplayStyle.None;
		}

		private bool AreFieldsValid()
		{
			if (fullNameField.text.Length < 3 || fullNameField.text.Length > 30)
			{
				pagesContainer.ShowError("Довжина імені гравця має бути від 3 до 30 символів");
				return false;
			}

			if (!Regex.IsMatch(fullNameField.text, @"^[А-Яа-яІіЇїЄє '-]+$"))
			{
				pagesContainer.ShowError("Ім'я гравця введено некоректно");
				return false;
			}

			if (shirtNameField.text.Length < 3 || shirtNameField.text.Length > 20)
			{
				pagesContainer.ShowError("Довжина імені гравця на футболці має бути від 3 до 20 символів");
				return false;
			}

			if (!Regex.IsMatch(fullNameField.text, @"^[А-Яа-яІіЇїЄє '-]+$"))
			{
				pagesContainer.ShowError("Ім'я на футболці гравця введено некоректно");
				return false;
			}

			if (positionDropdown.index == 0)
			{
				pagesContainer.ShowError("Виберіть позицію");
				return false;
			}

			int age = DateTime.Today.Year - birthDateCalendar.value.Value.Year;

			if (birthDateCalendar.value.Value.Date > DateTime.Today.AddYears(-age))
			{
				age--;
			}

			if (age < 16 || age > 100)
			{
				pagesContainer.ShowError("Вік гравця має бути від 16 до 100 років");
				return false;
			}

			if(selectedCountryName == null)
			{
				pagesContainer.ShowError("Виберіть країну");
				return false;
			}

			if(selectedClubId != null && marketValueField.value <= 0)
			{
				pagesContainer.ShowError("Ціна має бути більше 0");
				return false;
			}

			if (selectedClubId != null && contractEndDateCalendar.value < DateTime.Today)
			{
				pagesContainer.ShowError("Дата контракту не може бути в минулому часі");
				return false;
			}

			return true;
		}

		private void OpenFileBrowser()
		{
			FileBrowser.SetFilters(true, new FileBrowser.Filter("Images", ".png", ".jpg", ".jpeg"));
			FileBrowser.SetDefaultFilter(".png");

			FileBrowser.ShowLoadDialog((paths) =>
			{
				selectedImagePath = paths[0];
				selectedImageBytes = File.ReadAllBytes(selectedImagePath);

				Texture2D tex = new Texture2D(2, 2);
				if (tex.LoadImage(selectedImageBytes))
				{
					photoPreview.image = tex;
				}
			}, null, FileBrowser.PickMode.Files, false, null, null, "Виберіть фото гравця", "Завантажити");
		}

		private async Task CreatePlayer()
		{
			string url = "https://localhost:7185/goalasso-football/players/create-player";

			List<IMultipartFormSection> formData = new List<IMultipartFormSection>();

			// Текстові дані (назви мають збігатися з PlayerCreateRequest на бекенді)
			formData.Add(new MultipartFormDataSection("FullName", fullNameField.text));
			formData.Add(new MultipartFormDataSection("ShirtName", shirtNameField.text));
			formData.Add(new MultipartFormDataSection("BirthDate", birthDateCalendar.value.Value.ToString("yyyy-MM-dd")));
			formData.Add(new MultipartFormDataSection("Country", selectedCountryName));
			formData.Add(new MultipartFormDataSection("Position", (positionDropdown.index - 1).ToString()));

			if (selectedClubId.HasValue)
			{
				formData.Add(new MultipartFormDataSection("ClubId", selectedClubId.Value.ToString()));
				formData.Add(new MultipartFormDataSection("MarketValue", marketValueField.value.ToString()));
				if (contractEndDateCalendar.value.HasValue)
					formData.Add(new MultipartFormDataSection("ContractEndDate", contractEndDateCalendar.value.Value.ToString("yyyy-MM-dd")));
			}

			// Додаємо файл
			if (selectedImageBytes != null)
			{
				string fileName = Path.GetFileName(selectedImagePath);
				formData.Add(new MultipartFormFileSection("PhotoFile", selectedImageBytes, fileName, "image/png"));
			}

			using (UnityWebRequest request = UnityWebRequest.Post(url, formData))
			{
				// Додаємо Bearer токен із PlayerPrefs
				string token = PlayerPrefs.GetString("accessToken");
				if (!string.IsNullOrEmpty(token))
				{
					request.SetRequestHeader("Authorization", "Bearer " + token);
				}

				await request.SendWebRequest();

				if (request.result != UnityWebRequest.Result.Success)
				{
					pagesContainer.ShowError(request.downloadHandler == null || string.IsNullOrEmpty(request.downloadHandler.text) ? request.error : request.downloadHandler.text);
				}
				else
				{
					pagesContainer.ShowSuccess("Гравця створено успішно!");
					ClearFields();
				}
			}
		}

		struct Temp
		{
			public string fullName;
			public string shirtName;
			public DateTime birthDate;
			public string country;
			public int position;
			public int? clubId;
			public int? marketValue;
			public DateTime? contractEndDate;
		}
	}
}