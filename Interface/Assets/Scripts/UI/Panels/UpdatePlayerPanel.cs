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
	public partial class UpdatePlayerPanel : EntityPanel
	{
		private PagesContainer pagesContainer;
		private PanelsContainer panelsContainer;

		private TextField fullNameField;
		private TextField shirtNameField;
		private DropdownField positionDropdown;

		private TextField clubSearchInput;
		private ListView clubResultList;
		private Button clearClubButton;
		private List<ClubPreviewDTO> _allClubData = new();
		private List<ClubPreviewDTO> _filteredClubData = new();
		private int? selectedClubId;

		private TextField countrySearchInput;
		private ListView countryResultList;
		private List<string> _allCountryData = new();
		private List<string> _filteredCountryData = new();
		private string selectedCountryName;

		private IntegerField marketValueField;

		private Button contractEndDateButton;
		private DatePicker contractEndDateCalendar;
		private bool isContractEndCalendarOpened;

		private Image photoPreview;
		private Button uploadPhotoButton;
		private byte[] selectedImageBytes;
		private string selectedImagePath;

		private Button updateButton;
		private Button deleteButton;
		private Button cancelButton;

		private int _currentPlayerId;

		[UxmlAttribute]
		public Texture2D defaultLogo;

		protected override void InitializeOnce()
		{
			base.InitializeOnce();
			pagesContainer = this.panel.visualTree.Q<PagesContainer>();
			panelsContainer = this.panel.visualTree.Q<PanelsContainer>();

			fullNameField = this.Q<TextField>("FullNameField");
			shirtNameField = this.Q<TextField>("ShirtNameField");
			positionDropdown = this.Q<DropdownField>("PositionDropdown");

			clubSearchInput = this.Q<TextField>("ClubSearchInput");
			clubResultList = this.Q<ListView>("ClubResultList");
			clearClubButton = this.Q<Button>("ClearClubButton");

			countrySearchInput = this.Q<TextField>("CountrySearchInput");
			countryResultList = this.Q<ListView>("CountryResultList");

			marketValueField = this.Q<IntegerField>("MarketValueField");
			Utils.ConfigureDigitsOnly(marketValueField);
			contractEndDateButton = this.Q<Button>("ContractEndDateButton");
			contractEndDateCalendar = this.Q<DatePicker>("ContractEndCalendar");

			photoPreview = this.Q<Image>("PhotoPreview");
			uploadPhotoButton = this.Q<Button>("UploadPhotoButton");
			updateButton = this.Q<Button>("UpdatePlayerButton");
			deleteButton = this.Q<Button>("DeletePlayerButton");
			cancelButton = this.Q<Button>("CancelButton");

			contractEndDateCalendar.ClickAgainToDeselect = false;
			contractEndDateCalendar.MinYear = DateTime.Today.Year;
			contractEndDateCalendar.MaxYear = DateTime.Today.AddYears(20).Year;

			_allCountryData = GeographicData.CountryCities.Keys.ToList();

			SetupListViews();
			InitializeEvents();
		}

		public override async void InitializeEntity(int entityId)
		{
			_currentPlayerId = entityId;
			ClearStateChildren();

			var clubs = await Utils.LoadPreviewData<ClubPreviewDTO>("clubs");
			if (clubs != null) _allClubData = clubs;

			await LoadCurrentPlayerData(entityId);
		}

		private void SetClubSelection(int? clubId, string clubName)
		{
			selectedClubId = clubId;
			bool hasClub = clubId.HasValue;

			clubSearchInput.SetValueWithoutNotify(clubName ?? string.Empty);
			marketValueField.SetEnabled(hasClub);
			contractEndDateButton.SetEnabled(hasClub);

			if (!hasClub)
			{
				marketValueField.SetValueWithoutNotify(0);
				contractEndDateCalendar.SetValueWithoutNotify(null);
				contractEndDateCalendar.style.display = DisplayStyle.None;
				isContractEndCalendarOpened = false;
				var dateLabel = contractEndDateButton.Q<Label>();
				if (dateLabel != null) dateLabel.text = "Оберіть дату";
			}
		}

		private async Task LoadCurrentPlayerData(int id)
		{
			string url = $"https://localhost:7185/goalasso-football/players/full-info?playerId={id}";
			using UnityWebRequest request = UnityWebRequest.Get(url);

			string token = PlayerPrefs.GetString("accessToken");
			if (!string.IsNullOrEmpty(token))
			{
				request.SetRequestHeader("Authorization", "Bearer " + token);
			}

			await request.SendWebRequest();

			if (request.result == UnityWebRequest.Result.Success)
			{
				var data = JsonConvert.DeserializeObject<PlayerUpdateDTO>(request.downloadHandler.text);
				if (data == null) return;

				fullNameField.value = data.FullName ?? string.Empty;
				shirtNameField.value = data.ShirtName ?? string.Empty;
				positionDropdown.index = (int)data.Position + 1;

				selectedCountryName = data.Country;
				countrySearchInput.SetValueWithoutNotify(data.Country ?? string.Empty);

				var club = data.ClubId.HasValue ? _allClubData.FirstOrDefault(c => c.ClubId == data.ClubId.Value) : null;
				SetClubSelection(data.ClubId, club?.ClubName ?? string.Empty);

				marketValueField.value = data.MarketValue ?? 0;

				if (data.ContractEndDate.HasValue)
				{
					contractEndDateCalendar.value = data.ContractEndDate.Value;
					contractEndDateCalendar.CurrentDate = data.ContractEndDate.Value;
					contractEndDateButton.Q<Label>().text = data.ContractEndDate.Value.ToString("dd.MM.yyyy");
				}
				else if (data.ClubId.HasValue)
				{
					DateTime defaultContract = DateTime.Today.AddYears(1);
					contractEndDateCalendar.value = defaultContract;
					contractEndDateCalendar.CurrentDate = defaultContract;
					contractEndDateButton.Q<Label>().text = defaultContract.ToString("dd.MM.yyyy");
				}

				if (photoPreview != null)
				{
					Utils.LoadImageAsync(photoPreview, data.Photo, defaultLogo);
				}
			}
			else
			{
				pagesContainer.ShowError(Utils.ExtractErrorMessage(request));
			}
		}

		protected override void InitializeEvents()
		{
			uploadPhotoButton.clicked += OpenFileBrowser;

			if (clearClubButton != null)
			{
				clearClubButton.clicked += () =>
				{
					SetClubSelection(null, string.Empty);
					clubResultList.style.display = DisplayStyle.None;
				};
			}

			contractEndDateButton.clicked += () =>
			{
				if (!selectedClubId.HasValue) return;
				isContractEndCalendarOpened = !isContractEndCalendarOpened;
				contractEndDateCalendar.style.display = isContractEndCalendarOpened ? DisplayStyle.Flex : DisplayStyle.None;
			};

			contractEndDateCalendar.RegisterValueChangedCallback(evt =>
			{
				if (!evt.newValue.HasValue) return;
				contractEndDateButton.Q<Label>().text = evt.newValue.Value.ToString("dd.MM.yyyy");
				contractEndDateCalendar.style.display = DisplayStyle.None;
				isContractEndCalendarOpened = false;
			});

			updateButton.clicked += async () =>
			{
				if (AreFieldsValid()) await UpdatePlayer();
			};

			deleteButton.clicked += async () => await DeletePlayer();

			cancelButton.clicked += () => panelsContainer.GoBack();

			clubSearchInput.RegisterValueChangedCallback(evt => FilterClubData(evt.newValue));
			clubSearchInput.RegisterCallback<FocusOutEvent>(evt =>
				clubSearchInput.schedule.Execute(() => clubResultList.style.display = DisplayStyle.None).StartingIn(150));

			countrySearchInput.RegisterValueChangedCallback(evt => FilterCountryData(evt.newValue));
			countrySearchInput.RegisterCallback<FocusOutEvent>(evt =>
				countrySearchInput.schedule.Execute(() => countryResultList.style.display = DisplayStyle.None).StartingIn(150));
		}

		private async Task UpdatePlayer()
		{
			string url = $"https://localhost:7185/goalasso-football/players/update/{_currentPlayerId}";
			List<IMultipartFormSection> formData = new List<IMultipartFormSection>
			{
				new MultipartFormDataSection("FullName", fullNameField.value.Trim()),
				new MultipartFormDataSection("ShirtName", shirtNameField.value.Trim()),
				new MultipartFormDataSection("Country", selectedCountryName),
				new MultipartFormDataSection("Position", (positionDropdown.index - 1).ToString())
			};

			if (selectedClubId.HasValue)
			{
				formData.Add(new MultipartFormDataSection("ClubId", selectedClubId.Value.ToString()));
				formData.Add(new MultipartFormDataSection("MarketValue", marketValueField.value.ToString()));
				if (contractEndDateCalendar.value.HasValue)
				{
					formData.Add(new MultipartFormDataSection("ContractEndDate", contractEndDateCalendar.value.Value.ToString("yyyy-MM-dd")));
				}
			}

			if (selectedImageBytes != null)
			{
				string fileName = Path.GetFileName(selectedImagePath);
				formData.Add(new MultipartFormFileSection("PhotoFile", selectedImageBytes, fileName, "image/png"));
			}

			updateButton.SetEnabled(false);

			using (UnityWebRequest request = UnityWebRequest.Post(url, formData))
			{
				request.method = "PUT";
				request.SetRequestHeader("Authorization", "Bearer " + PlayerPrefs.GetString("accessToken"));
				await request.SendWebRequest();

				if (request.result != UnityWebRequest.Result.Success)
					pagesContainer.ShowError(Utils.ExtractErrorMessage(request));
				else
					pagesContainer.ShowSuccess("Гравця успішно оновлено");
			}

			updateButton.SetEnabled(true);
		}

		private async Task DeletePlayer()
		{
			deleteButton.SetEnabled(false);

			string url = $"https://localhost:7185/goalasso-football/players/delete/{_currentPlayerId}";
			using (UnityWebRequest request = UnityWebRequest.Delete(url))
			{
				request.downloadHandler = new DownloadHandlerBuffer();
				request.SetRequestHeader("Authorization", "Bearer " + PlayerPrefs.GetString("accessToken"));
				await request.SendWebRequest();

				if (request.result != UnityWebRequest.Result.Success)
				{
					pagesContainer.ShowError(Utils.ExtractErrorMessage(request));
					deleteButton.SetEnabled(true);
				}
				else
				{
					string responseText = request.downloadHandler?.text;
					bool wasDeleted = Utils.WasEntityDeleted(responseText);
					string successMsg = Utils.ExtractMessage(responseText, wasDeleted ? "Гравця успішно видалено" : "Гравця деактивовано");
					pagesContainer.ShowSuccess(successMsg);
					panelsContainer.GoBackAfterDelete<PlayerPanel>(_currentPlayerId, wasDeleted);
				}
			}
		}

		private void SetupListViews()
		{
			clubResultList.makeItem = () => new Label { style = { paddingLeft = 15, fontSize = 18, color = Color.white, height = 30 } };
			clubResultList.bindItem = (el, i) => { if (i < _filteredClubData.Count) (el as Label).text = _filteredClubData[i].ClubName; };
			clubResultList.itemsSource = _filteredClubData;
			clubResultList.selectionChanged += (objs) =>
			{
				var selected = objs.FirstOrDefault() as ClubPreviewDTO;
				if (selected != null)
				{
					SetClubSelection(selected.ClubId, selected.ClubName);
					if (!contractEndDateCalendar.value.HasValue || contractEndDateCalendar.value.Value.Date <= DateTime.Today)
					{
						DateTime defaultContract = DateTime.Today.AddYears(1);
						contractEndDateCalendar.value = defaultContract;
						contractEndDateCalendar.CurrentDate = defaultContract;
						contractEndDateButton.Q<Label>().text = defaultContract.ToString("dd.MM.yyyy");
					}
					else
					{
						contractEndDateButton.Q<Label>().text = contractEndDateCalendar.value.Value.ToString("dd.MM.yyyy");
					}
					clubResultList.style.display = DisplayStyle.None;
					clubResultList.ClearSelection();
				}
			};

			countryResultList.makeItem = () => new Label { style = { paddingLeft = 15, fontSize = 18, color = Color.white, height = 30 } };
			countryResultList.bindItem = (el, i) => { if (i < _filteredCountryData.Count) (el as Label).text = _filteredCountryData[i]; };
			countryResultList.itemsSource = _filteredCountryData;
			countryResultList.selectionChanged += (objs) =>
			{
				var selected = objs.FirstOrDefault() as string;
				if (selected != null)
				{
					selectedCountryName = selected;
					countrySearchInput.SetValueWithoutNotify(selected);
					countryResultList.style.display = DisplayStyle.None;
					countryResultList.ClearSelection();
				}
			};
		}

		private void FilterClubData(string searchTerm)
		{
			selectedClubId = null;
			marketValueField.SetEnabled(false);
			contractEndDateButton.SetEnabled(false);

			if (string.IsNullOrWhiteSpace(searchTerm))
			{
				clubResultList.style.display = DisplayStyle.None;
				return;
			}

			_filteredClubData.Clear();
			_filteredClubData.AddRange(_allClubData.Where(x => x.ClubName.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)));
			clubResultList.Rebuild();
			clubResultList.style.display = _filteredClubData.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
		}

		private void FilterCountryData(string searchTerm)
		{
			selectedCountryName = null;
			if (string.IsNullOrWhiteSpace(searchTerm))
			{
				countryResultList.style.display = DisplayStyle.None;
				return;
			}
			_filteredCountryData.Clear();
			_filteredCountryData.AddRange(_allCountryData.Where(x => x.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)));
			countryResultList.Rebuild();
			countryResultList.style.display = _filteredCountryData.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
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
				pagesContainer.ShowError("Виберіть позицію");
				return false;
			}
			if (string.IsNullOrEmpty(selectedCountryName))
			{
				pagesContainer.ShowError("Виберіть країну");
				return false;
			}
			if (selectedClubId.HasValue)
			{
				if (marketValueField.value <= 0)
				{
					pagesContainer.ShowError("Вартість гравця має бути більше 0");
					return false;
				}
				if (!contractEndDateCalendar.value.HasValue || contractEndDateCalendar.value.Value.Date <= DateTime.Today)
				{
					pagesContainer.ShowError("Дата завершення контракту має бути у майбутньому");
					return false;
				}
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

		private async Task LoadImageToElement(string url, Image element)
		{
			using UnityWebRequest req = UnityWebRequestTexture.GetTexture(url);
			await req.SendWebRequest();
			if (req.result == UnityWebRequest.Result.Success)
				element.image = DownloadHandlerTexture.GetContent(req);
		}

		protected override void ClearStateChildren()
		{
			selectedImageBytes = null;
			selectedImagePath = null;
			selectedCountryName = null;
			selectedClubId = null;
			isContractEndCalendarOpened = false;

			if (photoPreview != null) photoPreview.image = null;
			if (fullNameField != null) fullNameField.value = string.Empty;
			if (shirtNameField != null) shirtNameField.value = string.Empty;
			if (positionDropdown != null) positionDropdown.index = 0;
			if (countrySearchInput != null) countrySearchInput.SetValueWithoutNotify(string.Empty);
			if (clubSearchInput != null) clubSearchInput.SetValueWithoutNotify(string.Empty);
			if (marketValueField != null)
			{
				marketValueField.SetValueWithoutNotify(0);
				marketValueField.SetEnabled(false);
			}
			if (contractEndDateButton != null)
			{
				contractEndDateButton.SetEnabled(false);
				var label = contractEndDateButton.Q<Label>();
				if (label != null) label.text = "Оберіть дату";
			}
			if (contractEndDateCalendar != null)
			{
				contractEndDateCalendar.SetValueWithoutNotify(null);
				contractEndDateCalendar.style.display = DisplayStyle.None;
			}
			if (deleteButton != null) deleteButton.SetEnabled(true);
			if (updateButton != null) updateButton.SetEnabled(true);
		}

		protected override void InitializeStateChildren() { }
	}
}