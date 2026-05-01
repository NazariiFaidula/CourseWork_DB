using DTO;
using Newtonsoft.Json;
using OMG.UI.DatePickerUITK;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;
using SimpleFileBrowser;

namespace UIElements
{
	[UxmlElement]
	public partial class UpdatePlayerPanel : EntityPanel
	{
		private PagesContainer pagesContainer;
		private PanelsContainer panelsContainer;

		// Поля вводу
		private TextField fullNameField;

		private TextField shirtNameField;

		private DropdownField positionDropdown;

		// Пошук клубу
		private TextField clubSearchInput;
		private ListView clubResultList;
		private List<ClubPreviewDTO> _allClubData = new();
		private List<ClubPreviewDTO> _filteredClubData = new();
		private int? selectedClubId;

		// Пошук країни
		private TextField countrySearchInput;
		private ListView countryResultList;
		private List<string> _allCountryData = new();
		private List<string> _filteredCountryData = new();
		private string selectedCountryName;

		private IntegerField marketValueField;

		// Календар для дати контракту
		private Button contractEndDateButton;
		private DatePicker contractEndDateCalendar;
		private bool isContractEndCalendarOpened;

		// Робота з фото
		private Image photoPreview;
		private Button uploadPhotoButton;
		private byte[] selectedImageBytes;
		private string selectedImagePath;

		// Кнопки та сповіщення
		private Button updateButton;
		private Button deleteButton;
		private Button cancelButton;

		private int _currentPlayerId;

		protected override void InitializeOnce()
		{
			base.InitializeOnce();
			pagesContainer = this.panel.visualTree.Q<PagesContainer>();
			panelsContainer = this.panel.visualTree.Q<PanelsContainer>();

			// Поля
			fullNameField = this.Q<TextField>("FullNameField");
			shirtNameField = this.Q<TextField>("ShirtNameField");
			positionDropdown = this.Q<DropdownField>("PositionDropdown");

			// Клуб
			clubSearchInput = this.Q<TextField>("ClubSearchInput");
			clubResultList = this.Q<ListView>("ClubResultList");

			// Країна
			countrySearchInput = this.Q<TextField>("CountrySearchInput");
			countryResultList = this.Q<ListView>("CountryResultList");

			// Значення та календар
			marketValueField = this.Q<IntegerField>("MarketValueField");
			contractEndDateButton = this.Q<Button>("ContractEndDateButton");
			contractEndDateCalendar = this.Q<DatePicker>("ContractEndCalendar");

			// Інше
			photoPreview = this.Q<Image>("PhotoPreview");
			uploadPhotoButton = this.Q<Button>("UploadPhotoButton");
			updateButton = this.Q<Button>("UpdatePlayerButton");
			deleteButton = this.Q<Button>("DeletePlayerButton");
			cancelButton = this.Q<Button>("CancelButton");

			// Налаштування календарів та списків
			contractEndDateCalendar.ClickAgainToDeselect = false;
			contractEndDateCalendar.MinYear = DateTime.Today.AddYears(-10).Year;

			_allCountryData = GeographicData.CountryCities.Keys.ToList();

			SetupListViews();
			InitializeEvents();
		}

		public override async void InitializeEntity(int entityId)
		{
			_currentPlayerId = entityId;
			ClearState();

			// Завантажуємо клуби
			var clubs = await Utils.LoadPreviewData<ClubPreviewDTO>("clubs");
			if (clubs != null) _allClubData = clubs;

			// Завантажуємо дані гравця
			await LoadCurrentPlayerData(entityId);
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
				Debug.Log(request.downloadHandler.text);
				var data = JsonConvert.DeserializeObject<PlayerUpdateDTO>(request.downloadHandler.text);

				fullNameField.value = data.FullName;
				shirtNameField.value = data.ShirtName;

				// Позиція (враховуючи що індекс 0 в Dropdown - це "Виберіть...")
				positionDropdown.index = (int)data.Position + 1;

				// Країна
				selectedCountryName = data.Country;
				countrySearchInput.SetValueWithoutNotify(data.Country);

				// Клуб
				selectedClubId = data.ClubId;
				var club = _allClubData.FirstOrDefault(c => c.ClubId == data.ClubId);
				if (club != null) clubSearchInput.SetValueWithoutNotify(club.ClubName);

				// Ринкова вартість
				marketValueField.value = data.MarketValue ?? 0;

				// Дата контракту
				if (data.ContractEndDate.HasValue)
				{
					contractEndDateCalendar.value = data.ContractEndDate.Value;
					contractEndDateButton.Q<Label>().text = data.ContractEndDate.Value.ToString("dd.MM.yyyy");
				}

				// Фото
				if (!string.IsNullOrEmpty(data.Photo))
				{
					await LoadImageToElement(data.Photo, photoPreview);
				}
			}
			else
			{
				Debug.LogError(request.error);
				pagesContainer.ShowError(request.downloadHandler == null || string.IsNullOrEmpty(request.downloadHandler.text) ? request.error : request.downloadHandler.text);
			}
		}

		protected override void InitializeEvents()
		{
			uploadPhotoButton.clicked += OpenFileBrowser;

			contractEndDateButton.clicked += () =>
			{
				isContractEndCalendarOpened = !isContractEndCalendarOpened;
				contractEndDateCalendar.style.display = isContractEndCalendarOpened ? DisplayStyle.Flex : DisplayStyle.None;
			};

			contractEndDateCalendar.RegisterValueChangedCallback(evt => {
				contractEndDateButton.Q<Label>().text = evt.newValue.Value.ToString("dd.MM.yyyy");
				contractEndDateCalendar.style.display = DisplayStyle.None;
				isContractEndCalendarOpened = false;
			});

			updateButton.clicked += async () => {
				if (AreFieldsValid()) await UpdatePlayer();
			};

			deleteButton.clicked += async () => await DeletePlayer();

			cancelButton.clicked += () => panelsContainer.GoBack();

			// Пошук клубу
			clubSearchInput.RegisterValueChangedCallback(evt => FilterClubData(evt.newValue));
			clubSearchInput.RegisterCallback<FocusOutEvent>(evt =>
				clubSearchInput.schedule.Execute(() => clubResultList.style.display = DisplayStyle.None).StartingIn(150));

			// Пошук країни
			countrySearchInput.RegisterValueChangedCallback(evt => FilterCountryData(evt.newValue));
			countrySearchInput.RegisterCallback<FocusOutEvent>(evt =>
				countrySearchInput.schedule.Execute(() => countryResultList.style.display = DisplayStyle.None).StartingIn(150));
		}

		private async Task UpdatePlayer()
		{
			string url = $"https://localhost:7185/goalasso-football/players/update/{_currentPlayerId}";
			List<IMultipartFormSection> formData = new List<IMultipartFormSection>();

			formData.Add(new MultipartFormDataSection("FullName", fullNameField.text));
			formData.Add(new MultipartFormDataSection("ShirtName", shirtNameField.text));
			formData.Add(new MultipartFormDataSection("Country", selectedCountryName));
			formData.Add(new MultipartFormDataSection("Position", (positionDropdown.index - 1).ToString()));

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

			using (UnityWebRequest request = UnityWebRequest.Post(url, formData))
			{
				request.method = "PUT";
				request.SetRequestHeader("Authorization", "Bearer " + PlayerPrefs.GetString("accessToken"));
				await request.SendWebRequest();

				if (request.result != UnityWebRequest.Result.Success)
					pagesContainer.ShowError(request.downloadHandler == null || string.IsNullOrEmpty(request.downloadHandler.text) ? request.error : request.downloadHandler.text);
				else
					pagesContainer.ShowSuccess("Гравця успішно оновлено");
			}
		}

		private async Task DeletePlayer()
		{
			string url = $"https://localhost:7185/goalasso-football/players/delete/{_currentPlayerId}";
			using (UnityWebRequest request = UnityWebRequest.Delete(url))
			{
				request.SetRequestHeader("Authorization", "Bearer " + PlayerPrefs.GetString("accessToken"));
				await request.SendWebRequest();
				if (request.result != UnityWebRequest.Result.Success)
					pagesContainer.ShowError(request.downloadHandler == null || string.IsNullOrEmpty(request.downloadHandler.text) ? request.error : request.downloadHandler.text);
				else
					pagesContainer.ShowSuccess(request.downloadHandler.text);
			}
		}

		private void SetupListViews()
		{
			// Налаштування для клубів (як у CreatePlayerPanel)
			clubResultList.makeItem = () => new Label { style = { paddingLeft = 15, fontSize = 18, color = Color.white, height = 30 } };
			clubResultList.bindItem = (el, i) => { if (i < _filteredClubData.Count) (el as Label).text = _filteredClubData[i].ClubName; };
			clubResultList.itemsSource = _filteredClubData;
			clubResultList.selectionChanged += (objs) => {
				var selected = objs.FirstOrDefault() as ClubPreviewDTO;
				if (selected != null)
				{
					selectedClubId = selected.ClubId;
					clubSearchInput.SetValueWithoutNotify(selected.ClubName);
					clubResultList.style.display = DisplayStyle.None;
				}
			};

			// Налаштування для країн
			countryResultList.makeItem = () => new Label { style = { paddingLeft = 15, fontSize = 18, color = Color.white, height = 30 } };
			countryResultList.bindItem = (el, i) => { if (i < _filteredCountryData.Count) (el as Label).text = _filteredCountryData[i]; };
			countryResultList.itemsSource = _filteredCountryData;
			countryResultList.selectionChanged += (objs) => {
				var selected = objs.FirstOrDefault() as string;
				if (selected != null)
				{
					selectedCountryName = selected;
					countrySearchInput.SetValueWithoutNotify(selected);
					countryResultList.style.display = DisplayStyle.None;
				}
			};
		}

		private void FilterClubData(string searchTerm)
		{
			selectedClubId = null;
			if (string.IsNullOrWhiteSpace(searchTerm)) { clubResultList.style.display = DisplayStyle.None; return; }
			_filteredClubData.Clear();
			_filteredClubData.AddRange(_allClubData.Where(x => x.ClubName.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)));
			clubResultList.Rebuild();
			clubResultList.style.display = _filteredClubData.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
		}

		private void FilterCountryData(string searchTerm)
		{
			selectedCountryName = null;
			if (string.IsNullOrWhiteSpace(searchTerm)) { countryResultList.style.display = DisplayStyle.None; return; }
			_filteredCountryData.Clear();
			_filteredCountryData.AddRange(_allCountryData.Where(x => x.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)));
			countryResultList.Rebuild();
			countryResultList.style.display = _filteredCountryData.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
		}

		private bool AreFieldsValid()
		{
			if (fullNameField.text.Length < 3 || fullNameField.text.Length > 30)
			{
				pagesContainer.ShowError("Довжина імені від 3 до 30 символів");
				return false;
			}
			if (positionDropdown.index == 0)
			{
				pagesContainer.ShowError("Виберіть позицію");
				return false;
			}
			if (selectedCountryName == null)
			{
				pagesContainer.ShowError("Виберіть країну");
				return false;
			}
			if (selectedClubId != null && marketValueField.value <= 0)
			{
				pagesContainer.ShowError("Ціна має бути більше 0");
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

		private async Task LoadImageToElement(string url, Image element)
		{
			using UnityWebRequest req = UnityWebRequestTexture.GetTexture(url);
			await req.SendWebRequest();
			if (req.result == UnityWebRequest.Result.Success)
				element.image = DownloadHandlerTexture.GetContent(req);
		}

		public override void ClearState()
		{
			selectedImageBytes = null;
			if(photoPreview != null) photoPreview.image = null;
		}

		protected override void InitializeStateChildren() { }
	}
}