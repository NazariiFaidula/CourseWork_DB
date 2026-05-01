using DTO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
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
	public partial class CreateClubPanel : Panel
	{
		private TextField clubNameInput;

		private TextField coachSearchInput;
		private ListView coachResultList;

		private List<CoachPreviewDTO> _allCoachData = new List<CoachPreviewDTO>();
		private List<CoachPreviewDTO> _filteredCoachData = new List<CoachPreviewDTO>();

		private int? selectedCoachId;

		private TextField stadiumSearchInput;
		private ListView stadiumResultList;

		private List<StadiumPreviewDTO> _allStadiumData = new List<StadiumPreviewDTO>();
		private List<StadiumPreviewDTO> _filteredStadiumData = new List<StadiumPreviewDTO>();

		private int? selectedStadiumId;

		private Button createButton;

		private Image logoPreview;
		private Button uploadLogoButton;
		private byte[] selectedImageBytes;
		private string selectedImagePath;

		private PagesContainer pagesContainer;

		protected override void InitializeOnce()
		{
			pagesContainer = this.panel.visualTree.Q<PagesContainer>();
			createButton = this.Q<Button>("CreateButton");
			clubNameInput = this.Q<TextField>("ClubNameInput");

			coachSearchInput = this.Q<TextField>("CoachSearchInput");
			coachResultList = this.Q<ListView>("CoachResultList");

			logoPreview = this.Q<Image>("LogoPreview");
			uploadLogoButton = this.Q<Button>("UploadLogoButton");

			coachResultList.makeItem = () => {
				var label = new Label();
				label.style.paddingLeft = 15;
				label.style.paddingRight = 15;
				label.style.justifyContent = Justify.Center;
				label.style.height = Length.Percent(100);
				label.style.fontSize = 18;
				label.style.color = Color.white;
				return label;
			};

			coachResultList.bindItem = (element, i) => {
				if (i < _filteredCoachData.Count)
				{
					(element as Label).text = _filteredCoachData[i].CoachName;
				}
			};

			coachResultList.itemsSource = _filteredCoachData;

			coachSearchInput.RegisterValueChangedCallback(evt => FilterCoachData(evt.newValue));

			coachResultList.selectionChanged += (objects) => {
				var selectedCoach = objects.FirstOrDefault() as CoachPreviewDTO;
				if (selectedCoach != null)
				{
					selectedCoachId = selectedCoach.CoachId;
					coachSearchInput.SetValueWithoutNotify(selectedCoach.CoachName);
					coachResultList.style.display = DisplayStyle.None;
				}
			};

			coachSearchInput.RegisterCallback<FocusOutEvent>(evt => {
				coachSearchInput.schedule.Execute(() => coachResultList.style.display = DisplayStyle.None).StartingIn(150);
			});

			stadiumSearchInput = this.Q<TextField>("StadiumSearchInput");
			stadiumResultList = this.Q<ListView>("StadiumResultList");

			stadiumResultList.makeItem = () => {
				var label = new Label();
				label.style.paddingLeft = 15;
				label.style.paddingRight = 15;
				label.style.justifyContent = Justify.Center;
				label.style.height = Length.Percent(100);
				label.style.fontSize = 18;
				label.style.color = Color.white;
				return label;
			};

			stadiumResultList.bindItem = (element, i) => {
				if (i < _filteredStadiumData.Count)
				{
					(element as Label).text = _filteredStadiumData[i].StadiumName;
				}
			};

			stadiumResultList.itemsSource = _filteredStadiumData;

			stadiumSearchInput.RegisterValueChangedCallback(evt => FilterStadiumData(evt.newValue));

			stadiumResultList.selectionChanged += (objects) => {
				var selectedStadium = objects.FirstOrDefault() as StadiumPreviewDTO;
				if (selectedStadium != null)
				{
					selectedStadiumId = selectedStadium.StadiumId;
					stadiumSearchInput.SetValueWithoutNotify(selectedStadium.StadiumName);
					stadiumResultList.style.display = DisplayStyle.None;
				}
			};

			stadiumSearchInput.RegisterCallback<FocusOutEvent>(evt => {
				stadiumSearchInput.schedule.Execute(() => stadiumResultList.style.display = DisplayStyle.None).StartingIn(150);
			});

			AssignTabButton("ClubTabButton");
			InitializeEvents();
		}

		protected override async void InitializeStateChildren()
		{
			ClearFields();

			List<CoachPreviewDTO> coachData = await Utils.LoadPreviewData<CoachPreviewDTO>("coaches");
			if (coachData != null) _allCoachData = coachData;

			List<StadiumPreviewDTO> stadiumData = await Utils.LoadPreviewData<StadiumPreviewDTO>("stadiums");
			if (stadiumData != null) _allStadiumData = stadiumData;
		}

		private void FilterCoachData(string searchTerm)
		{
			selectedCoachId = null;
			if (string.IsNullOrWhiteSpace(searchTerm) || searchTerm.Length < 1)
			{
				coachResultList.style.display = DisplayStyle.None;
				return;
			}


			_filteredCoachData.Clear();
			var matches = _allCoachData
				.Where(x => x.CoachName.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))
				.ToList();

			_filteredCoachData.AddRange(matches);

			coachResultList.Rebuild();
			coachResultList.style.display = _filteredCoachData.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;

			coachResultList.ClearSelection();
		}

		private void FilterStadiumData(string searchTerm)
		{
			selectedStadiumId = null;
			if (string.IsNullOrWhiteSpace(searchTerm) || searchTerm.Length < 1)
			{
				stadiumResultList.style.display = DisplayStyle.None;
				return;
			}


			_filteredStadiumData.Clear();
			var matches = _allStadiumData
				.Where(x => x.StadiumName.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))
				.ToList();

			_filteredStadiumData.AddRange(matches);

			stadiumResultList.Rebuild();
			stadiumResultList.style.display = _filteredStadiumData.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;

			stadiumResultList.ClearSelection();
		}

		public override void ClearState()
		{
			selectedImageBytes = null;
			selectedImagePath = null;
			if (logoPreview != null) logoPreview.image = null;

			selectedCoachId = null;
			selectedStadiumId = null;
			_allCoachData?.Clear();
			_allStadiumData?.Clear();
			_filteredCoachData?.Clear();
			_filteredStadiumData?.Clear();
			coachResultList?.ClearSelection();
			stadiumResultList?.ClearSelection();
			ClearFields();
		}

		private void ClearFields()
		{
			if (clubNameInput != null)
			{
				clubNameInput.value = string.Empty;
			}
			if (coachSearchInput != null)
			{
				coachSearchInput.value = string.Empty;
			}
			if (stadiumSearchInput != null)
			{
				stadiumSearchInput.value = string.Empty;
			}
		}

		private void OpenFileBrowser()
        {
            // Налаштування фільтрів
            FileBrowser.SetFilters(true, new FileBrowser.Filter("Images", ".png", ".jpg", ".jpeg"));
            FileBrowser.SetDefaultFilter(".png");

            FileBrowser.ShowLoadDialog((paths) =>
            {
                selectedImagePath = paths[0];
                selectedImageBytes = File.ReadAllBytes(selectedImagePath);

                // Відображаємо прев'ю в UI
                Texture2D tex = new Texture2D(2, 2);
                if (tex.LoadImage(selectedImageBytes))
                {
                    logoPreview.image = tex;
                }
            }, 
            null, 
            FileBrowser.PickMode.Files, false, null, null, "Виберіть логотип", "Завантажити");
        }

		protected override void InitializeEvents()
		{
			uploadLogoButton.clicked += OpenFileBrowser;

			createButton.clicked += async () =>
			{
				if (!AreFieldsValid())
				{
					return;
				}
				await CreateClub(clubNameInput.value, selectedCoachId.Value, selectedStadiumId.Value);
			};
		}

		private bool AreFieldsValid()
		{
			if (clubNameInput.text.Length < 3 || clubNameInput.text.Length > 30)
			{
				pagesContainer.ShowError("Довжина назви клубу має бути від 3 до 30 символів");
				return false;
			}

			if (!Regex.IsMatch(clubNameInput.text, @"^[A-Za-zА-Яа-яІіЇїЄє0-9- ]+$"))
			{
				pagesContainer.ShowError("Назва клубу введена некоректно");
				return false;
			}

			if (selectedCoachId == null)
			{
				pagesContainer.ShowError("Виберіть тренера");
				return false;
			}

			if (selectedStadiumId == null)
			{
				pagesContainer.ShowError("Виберіть стадіон");
				return false;
			}

			if (selectedImageBytes == null)
			{
				pagesContainer.ShowError("Будь ласка, завантажте логотип клубу");
				return false;
			}

			if (selectedImageBytes.Length > Utils.MAX_IMAGE_SIZE)
			{
				pagesContainer.ShowError("Файл занадто великий! Максимальний розмір — 2 МБ");
				return false;
			}

			return true;
		}

		private async Task CreateClub(string name, int coachId, int stadiumId)
		{
			string url = "https://localhost:7185/goalasso-football/clubs/create-club";

			List<IMultipartFormSection> formData = new List<IMultipartFormSection>();

			formData.Add(new MultipartFormDataSection("Name", name));
			formData.Add(new MultipartFormDataSection("CoachId", coachId.ToString()));
			formData.Add(new MultipartFormDataSection("StadiumId", stadiumId.ToString()));

			if (selectedImageBytes != null)
			{
				string fileName = Path.GetFileName(selectedImagePath);
				formData.Add(new MultipartFormFileSection("LogoFile", selectedImageBytes, fileName, "image/png"));
			}

			using (UnityWebRequest request = UnityWebRequest.Post(url, formData))
			{
				// --- ДОДАВАННЯ ТОКЕНА ---
				string token = PlayerPrefs.GetString("accessToken");
				if (!string.IsNullOrEmpty(token))
				{
					request.SetRequestHeader("Authorization", "Bearer " + token);
				}
				// ------------------------

				await request.SendWebRequest();

				if (request.result != UnityWebRequest.Result.Success)
				{
					pagesContainer.ShowError(request.downloadHandler == null || string.IsNullOrEmpty(request.downloadHandler.text) ? request.error : request.downloadHandler.text);
				}
				else
				{
					pagesContainer.ShowSuccess("Клуб створено успішно");
				}
			}
		}

		struct Temp
		{
			public string name;
			public int coachId;
			public int stadiumId;
		}
	}
}