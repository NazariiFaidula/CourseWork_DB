using DTO;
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
	public partial class CreatePlayerPanel : Panel
	{
		private TextField fullNameField;
		private TextField shirtNameField;
		private DropdownField positionDropdown;

		private TextField clubSearchInput;
		private ListView clubResultList;
		private Button clearClubButton;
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
			clearClubButton = this.Q<Button>("ClearClubButton");

			birthDateButton = this.Q<Button>("BirthDateButton");
			birthDateCalendar = this.Q<DatePicker>("BirthDateCalendar");

			countrySearchInput = this.Q<TextField>("CountrySearchInput");
			countryResultList = this.Q<ListView>("CountryResultList");

			marketValueField = this.Q<IntegerField>("MarketValueField");
			Utils.ConfigureDigitsOnly(marketValueField);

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
				var selectedClub = objects.FirstOrDefault() as ClubPreviewDTO;
				if (selectedClub != null)
				{
					selectedClubId = selectedClub.ClubId;
					marketValueField.SetEnabled(true);
					contractEndDateButton.SetEnabled(true);
					clubSearchInput.SetValueWithoutNotify(selectedClub.ClubName);
					clubResultList.style.display = DisplayStyle.None;
					clubResultList.ClearSelection();
				}
			};

			clubSearchInput.RegisterCallback<FocusOutEvent>(evt =>
			{
				clubSearchInput.schedule.Execute(() => clubResultList.style.display = DisplayStyle.None).StartingIn(150);
			});

			List<string> countries = GeographicData.CountryCities.Keys.ToList();
			if (countries != null) _allCountryData = countries;

			countryResultList.makeItem = () =>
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

			countryResultList.bindItem = (element, i) =>
			{
				if (i < _filteredCountryData.Count)
				{
					(element as Label).text = _filteredCountryData[i];
				}
			};

			countryResultList.itemsSource = _filteredCountryData;

			countrySearchInput.RegisterValueChangedCallback(evt => FilterCountryData(evt.newValue));

			countryResultList.selectionChanged += (objects) =>
			{
				var selectedCountry = objects.FirstOrDefault() as string;
				if (selectedCountry != null)
				{
					selectedCountryName = selectedCountry;
					countrySearchInput.SetValueWithoutNotify(selectedCountry);
					countryResultList.style.display = DisplayStyle.None;
				}
			};

			countrySearchInput.RegisterCallback<FocusOutEvent>(evt =>
			{
				countrySearchInput.schedule.Execute(() => countryResultList.style.display = DisplayStyle.None).StartingIn(150);
			});

			AssignTabButton("PlayerTabButton");
			InitializeEvents();
		}

		protected override async void InitializeStateChildren()
		{
			ResetForm();

			List<ClubPreviewDTO> clubData = await Utils.LoadPreviewData<ClubPreviewDTO>("clubs");
			if (clubData != null) _allClubData = clubData;
		}

		private void FilterClubData(string searchTerm)
		{
			selectedClubId = null;
			marketValueField.SetEnabled(false);
			contractEndDateButton.SetEnabled(false);
			marketValueField.value = 0;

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

		protected override void ClearStateChildren()
		{
			_allClubData?.Clear();
			ResetForm();
		}

		private void ResetForm()
		{
			selectedImageBytes = null;
			selectedImagePath = null;
			if (photoPreview != null) photoPreview.image = null;

			selectedClubId = null;
			selectedCountryName = null;
			_filteredClubData?.Clear();
			_filteredCountryData?.Clear();

			if (clubResultList != null)
			{
				clubResultList.ClearSelection();
				clubResultList.style.display = DisplayStyle.None;
			}
			if (countryResultList != null)
			{
				countryResultList.ClearSelection();
				countryResultList.style.display = DisplayStyle.None;
			}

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
				clubSearchInput.SetValueWithoutNotify(string.Empty);
			}
			if (birthDateButton != null && birthDateCalendar != null)
			{
				DateTime defaultBirthDate = DateTime.Today.AddYears(-16);
				birthDateCalendar.CurrentDate = defaultBirthDate;
				birthDateCalendar.value = defaultBirthDate;
				birthDateCalendar.style.display = DisplayStyle.None;
				isBirthDateCalendarOpened = false;
				var birthLabel = birthDateButton.Q<Label>();
				if (birthLabel != null) birthLabel.text = defaultBirthDate.ToString("dd.MM.yyyy");
			}
			if (countrySearchInput != null)
			{
				countrySearchInput.SetValueWithoutNotify(string.Empty);
			}
			if (marketValueField != null)
			{
				marketValueField.value = 0;
			}
			if (contractEndDateButton != null && contractEndDateCalendar != null)
			{
				contractEndDateCalendar.CurrentDate = DateTime.Today;
				contractEndDateCalendar.value = DateTime.Today;
				contractEndDateCalendar.style.display = DisplayStyle.None;
				isContractEndCalendarOpened = false;
				var contractLabel = contractEndDateButton.Q<Label>();
				if (contractLabel != null) contractLabel.text = DateTime.Today.ToString("dd.MM.yyyy");
			}
			if (createButton != null)
			{
				createButton.SetEnabled(true);
			}
		}

		protected override void InitializeEvents()
		{
			uploadPhotoButton.clicked += OpenFileBrowser;

			if (clearClubButton != null)
			{
				clearClubButton.clicked += () =>
				{
					selectedClubId = null;
					_filteredClubData?.Clear();
					if (clubSearchInput != null)
					{
						clubSearchInput.value = string.Empty;
						clubSearchInput.Blur();
					}
					if (clubResultList != null)
					{
						clubResultList.ClearSelection();
						clubResultList.Rebuild();
						clubResultList.style.display = DisplayStyle.None;
					}
					if (marketValueField != null)
					{
						marketValueField.SetValueWithoutNotify(0);
						marketValueField.SetEnabled(false);
					}
					contractEndDateButton?.SetEnabled(false);
					if (contractEndDateCalendar != null)
					{
						contractEndDateCalendar.style.display = DisplayStyle.None;
						isContractEndCalendarOpened = false;
					}
				};
			}

			birthDateButton.clicked += () =>
			{
				isBirthDateCalendarOpened = !isBirthDateCalendarOpened;
				birthDateCalendar.style.display = isBirthDateCalendarOpened ? DisplayStyle.Flex : DisplayStyle.None;
			};

			contractEndDateButton.clicked += () =>
			{
				if (!selectedClubId.HasValue) return;
				isContractEndCalendarOpened = !isContractEndCalendarOpened;
				contractEndDateCalendar.style.display = isContractEndCalendarOpened ? DisplayStyle.Flex : DisplayStyle.None;
			};

			birthDateCalendar.RegisterValueChangedCallback(selected =>
			{
				SelectDate(selected, birthDateCalendar, birthDateButton);
				isBirthDateCalendarOpened = false;
			});

			contractEndDateCalendar.RegisterValueChangedCallback(selected =>
			{
				SelectDate(selected, contractEndDateCalendar, contractEndDateButton);
				isContractEndCalendarOpened = false;
			});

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
			if (!selected.newValue.HasValue) return;
			button.Q<Label>().text = selected.newValue.Value.ToString("dd.MM.yyyy");
			calendar.style.display = DisplayStyle.None;
		}

		private bool AreFieldsValid()
		{
			if (!Utils.ValidatePersonName(
				fullNameField.value,
				3,
				50,
				"Довжина ПІБ гравця має бути від 3 до 50 символів",
				"ПІБ гравця введено некоректно (латиниця та цифри заборонені)",
				pagesContainer))
			{
				return false;
			}

			if (!Utils.ValidatePersonName(
				shirtNameField.value,
				2,
				30,
				"Довжина імені гравця на футболці має бути від 2 до 30 символів",
				"Ім'я на футболці гравця введено некоректно (латиниця та цифри заборонені)",
				pagesContainer))
			{
				return false;
			}

			if (positionDropdown.index <= 0)
			{
				pagesContainer.ShowError("Оберіть позицію");
				return false;
			}

			if (!birthDateCalendar.value.HasValue)
			{
				pagesContainer.ShowError("Оберіть дату народження");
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

			if (selectedCountryName == null)
			{
				pagesContainer.ShowError("Оберіть країну");
				return false;
			}

			if (selectedClubId != null && marketValueField.value <= 0)
			{
				pagesContainer.ShowError("Ціна гравця має бути більше 0");
				return false;
			}

			if (selectedClubId != null && (!contractEndDateCalendar.value.HasValue || contractEndDateCalendar.value.Value.Date <= DateTime.Today))
			{
				pagesContainer.ShowError("Дата завершення контракту має бути у майбутньому");
				return false;
			}

			if (selectedImageBytes != null && selectedImageBytes.Length > Utils.MAX_IMAGE_SIZE)
			{
				pagesContainer.ShowError("Файл занадто великий! Максимальний розмір – 2 МБ");
				return false;
			}

			return true;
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
					if (photoPreview != null)
					{
						photoPreview.image = tex;
					}
				}
			}, null, FileBrowser.PickMode.Files, false, null, null, "Виберіть фото гравця", "Завантажити");
		}

		private async Task CreatePlayer()
		{
			string url = "https://localhost:7185/goalasso-football/players/create-player";

			List<IMultipartFormSection> formData = new List<IMultipartFormSection>
			{
				new MultipartFormDataSection("FullName", fullNameField.value.Trim()),
				new MultipartFormDataSection("ShirtName", shirtNameField.value.Trim()),
				new MultipartFormDataSection("BirthDate", birthDateCalendar.value.Value.ToString("yyyy-MM-dd")),
				new MultipartFormDataSection("Country", selectedCountryName),
				new MultipartFormDataSection("Position", (positionDropdown.index - 1).ToString())
			};

			if (selectedClubId.HasValue)
			{
				formData.Add(new MultipartFormDataSection("ClubId", selectedClubId.Value.ToString()));
				formData.Add(new MultipartFormDataSection("MarketValue", marketValueField.value.ToString()));
				if (contractEndDateCalendar.value.HasValue)
					formData.Add(new MultipartFormDataSection("ContractEndDate", contractEndDateCalendar.value.Value.ToString("yyyy-MM-dd")));
			}

			if (selectedImageBytes != null)
			{
				string fileName = Path.GetFileName(selectedImagePath);
				formData.Add(new MultipartFormFileSection("PhotoFile", selectedImageBytes, fileName, "image/png"));
			}

			createButton.SetEnabled(false);

			using (UnityWebRequest request = UnityWebRequest.Post(url, formData))
			{
				string token = PlayerPrefs.GetString("accessToken");
				if (!string.IsNullOrEmpty(token))
				{
					request.SetRequestHeader("Authorization", "Bearer " + token);
				}

				await request.SendWebRequest();

				if (request.result != UnityWebRequest.Result.Success)
				{
					pagesContainer.ShowError(Utils.ExtractErrorMessage(request));
				}
				else
				{
					string successMsg = Utils.ExtractMessage(request.downloadHandler?.text, "Гравця створено успішно");
					pagesContainer.ShowSuccess(successMsg);
					ResetForm();
				}
			}

			createButton.SetEnabled(true);
		}

	}
}