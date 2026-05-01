using DTO;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;
using SimpleFileBrowser;

namespace UIElements
{
	[UxmlElement]
	public partial class UpdateClubPanel : EntityPanel
	{
		private PagesContainer pagesContainer;
		private PanelsContainer panelsContainer;
		private TextField clubNameInput;

		private TextField coachSearchInput;
		private ListView coachResultList;
		private int? selectedCoachId;

		private TextField stadiumSearchInput;
		private ListView stadiumResultList;
		private int? selectedStadiumId;

		private Image logoPreview;
		private Button uploadLogoButton;
		private byte[] selectedImageBytes;
		private string selectedImagePath;

		private Button updateButton;
		private Button deleteButton;

		private List<CoachPreviewDTO> _allCoaches = new();
		private List<CoachPreviewDTO> _filteredCoaches = new();
		private List<StadiumPreviewDTO> _allStadiums = new();
		private List<StadiumPreviewDTO> _filteredStadiums = new();

		private int _currentClubId;

		private Button cancelButton;

		protected override void InitializeOnce()
		{
			base.InitializeOnce();

			pagesContainer = this.panel.visualTree.Q<PagesContainer>();
			panelsContainer = this.panel.visualTree.Q<PanelsContainer>();
			clubNameInput = this.Q<TextField>("ClubNameInput");
			coachSearchInput = this.Q<TextField>("CoachSearchInput");
			coachResultList = this.Q<ListView>("CoachResultList");
			stadiumSearchInput = this.Q<TextField>("StadiumSearchInput");
			stadiumResultList = this.Q<ListView>("StadiumResultList");
			logoPreview = this.Q<Image>("LogoPreview");
			uploadLogoButton = this.Q<Button>("UploadLogoButton");
			updateButton = this.Q<Button>("UpdateClubButton");
			deleteButton = this.Q<Button>("DeleteClubButton");
			cancelButton = this.Q<Button>("CancelButton");

			SetupListViews();
			InitializeEvents();
		}

		public override async void InitializeEntity(int entityId)
		{
			_currentClubId = entityId;
			ClearState();

			// Завантажуємо списки для вибору
			var coaches = await Utils.LoadPreviewData<CoachPreviewDTO>("coaches");
			if (coaches != null) _allCoaches = coaches;

			var stadiums = await Utils.LoadPreviewData<StadiumPreviewDTO>("stadiums");
			if (stadiums != null) _allStadiums = stadiums;

			// Завантажуємо поточні дані клубу для заповнення полів
			await LoadCurrentClubData(entityId);
		}

		private async Task LoadCurrentClubData(int id)
		{
			string url = $"https://localhost:7185/goalasso-football/clubs?clubId={id}";
			using UnityWebRequest request = UnityWebRequest.Get(url);
			await request.SendWebRequest();

			if (request.result == UnityWebRequest.Result.Success)
			{
				var data = JsonConvert.DeserializeObject<ClubUpdateDTO>(request.downloadHandler.text);
				clubNameInput.value = data.ClubName;
				selectedCoachId = data.CoachId;
				selectedStadiumId = data.StadiumInfo.StadiumId;

				coachSearchInput.SetValueWithoutNotify(data.CoachName);
				stadiumSearchInput.SetValueWithoutNotify(data.StadiumInfo.StadiumName);

				if (!string.IsNullOrEmpty(data.LogoPhoto))
				{
					await LoadImageToElement(data.LogoPhoto, logoPreview);
				}
			}
			else
			{
				pagesContainer.ShowError(request.downloadHandler == null || string.IsNullOrEmpty(request.downloadHandler.text) ? request.error : request.downloadHandler.text);
			}
		}

		protected override void InitializeEvents()
		{
			uploadLogoButton.clicked += OpenFileBrowser;

			updateButton.clicked += async () => {
				if (!AreFieldsValid())
				{
					return;
				}
					
				await UpdateClub();
			};

			deleteButton.clicked += async () => {
				await DeactivateClub();
			};

			cancelButton.clicked += () => panelsContainer.GoBack();

			coachSearchInput.RegisterValueChangedCallback(evt => FilterData(evt.newValue, _allCoaches, _filteredCoaches, coachResultList, x => x.CoachName, ref selectedCoachId));

			stadiumSearchInput.RegisterValueChangedCallback(evt => FilterData(evt.newValue, _allStadiums, _filteredStadiums, stadiumResultList, x => x.StadiumName, ref selectedStadiumId));

			coachSearchInput.RegisterCallback<FocusOutEvent>(evt => {
				coachSearchInput.schedule.Execute(() => coachResultList.style.display = DisplayStyle.None).StartingIn(150);
			});

			stadiumSearchInput.RegisterCallback<FocusOutEvent>(evt => {
				stadiumSearchInput.schedule.Execute(() => stadiumResultList.style.display = DisplayStyle.None).StartingIn(150);
			});
		}

		private async Task UpdateClub()
		{
			string url = "https://localhost:7185/goalasso-football/clubs/update-club";

			// Створюємо список секцій форми (Multipart)
			List<IMultipartFormSection> formData = new List<IMultipartFormSection>();

			// Текстові поля (мають збігатися з властивостями ClubUpdateRequest на бекенді)
			formData.Add(new MultipartFormDataSection("ClubId", _currentClubId.ToString()));
			formData.Add(new MultipartFormDataSection("Name", clubNameInput.value));
			formData.Add(new MultipartFormDataSection("CoachId", selectedCoachId.ToString()));
			formData.Add(new MultipartFormDataSection("StadiumId", selectedStadiumId.ToString()));

			// Додаємо файл логотипу, якщо вибрано нове зображення
			if (selectedImageBytes != null)
			{
				string fileName = Path.GetFileName(selectedImagePath);
				formData.Add(new MultipartFormFileSection("LogoFile", selectedImageBytes, fileName, "image/png"));
			}

			// Створюємо запит через Post (для коректної підготовки Multipart), але міняємо метод на PUT
			using (UnityWebRequest request = UnityWebRequest.Post(url, formData))
			{
				request.method = "PUT"; // Вказуємо серверу, що це PUT запит
				request.SetRequestHeader("Authorization", "Bearer " + PlayerPrefs.GetString("accessToken"));

				await request.SendWebRequest();

				if (request.result != UnityWebRequest.Result.Success)
				{
					pagesContainer.ShowError(request.downloadHandler == null || string.IsNullOrEmpty(request.downloadHandler.text) ? request.error : request.downloadHandler.text);
				}
				else
				{
					pagesContainer.ShowSuccess("Дані клубу успішно оновлено");
				}
			}
		}

		private async Task DeactivateClub()
		{
			string url = $"https://localhost:7185/goalasso-football/clubs/deactivate/{_currentClubId}";

			using (UnityWebRequest request = UnityWebRequest.Delete(url))
			{
				// Додаємо токен авторизації, оскільки видалення зазвичай вимагає прав адміна
				request.SetRequestHeader("Authorization", "Bearer " + PlayerPrefs.GetString("accessToken"));

				await request.SendWebRequest();

				if (request.result != UnityWebRequest.Result.Success)
				{
					pagesContainer.ShowError(request.downloadHandler == null || string.IsNullOrEmpty(request.downloadHandler.text) ? request.error : request.downloadHandler.text);
				}
				else
				{
					pagesContainer.ShowSuccess(request.downloadHandler.text);
				}
			}
		}

		// Додаємо параметр Func<T, string> labelSelector
		private void SetupSearchList<T>(ListView list, List<T> filteredSource, Func<T, string> labelSelector, Action<T> onSelection) where T : class
		{
			list.makeItem = () =>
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

			list.bindItem = (el, i) => {
				if (i < filteredSource.Count)
				{
					(el as Label).text = labelSelector(filteredSource[i]);
				}
			};

			list.itemsSource = filteredSource;

			list.selectionChanged += (objs) => {
				if (objs.Any()) onSelection(objs.First() as T);
			};
		}

		private async Task LoadImageToElement(string url, Image element)
		{
			using (UnityWebRequest req = UnityWebRequestTexture.GetTexture(url))
			{
				await req.SendWebRequest();
				if (req.result == UnityWebRequest.Result.Success)
					element.image = DownloadHandlerTexture.GetContent(req);
			}
		}

		private bool AreFieldsValid()
		{
			if (string.IsNullOrEmpty(clubNameInput.value) || clubNameInput.value.Length < 3)
			{
				pagesContainer.ShowError("Мінімум 3 символи");
				return false;
			}
			if (selectedCoachId == null) { pagesContainer.ShowError("Оберіть тренера"); return false; }
			if (selectedStadiumId == null) { pagesContainer.ShowError("Оберіть стадіон"); return false; }

			return true;
		}

		private void FilterData<T>(string term, List<T> all, List<T> filtered, ListView list, Func<T, string> labelSelector, ref int? selectedId) where T : class
		{
			selectedId = null;
			filtered.Clear();

			if (!string.IsNullOrEmpty(term))
			{
				var matches = all
					.Where(x => labelSelector(x).Contains(term, StringComparison.OrdinalIgnoreCase))
					.ToList();
				filtered.AddRange(matches);
			}

			list.Rebuild();
			// Використовуємо стиль прямо, як у робочому прикладі
			list.style.display = filtered.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
		}

		private void SetupListViews()
		{
			SetupSearchList(coachResultList, _filteredCoaches, x => x.CoachName, (item) => {
				selectedCoachId = item.CoachId;
				coachSearchInput.SetValueWithoutNotify(item.CoachName);
				coachResultList.style.display = DisplayStyle.None;
			});

			SetupSearchList(stadiumResultList, _filteredStadiums, x => x.StadiumName, (item) => {
				selectedStadiumId = item.StadiumId;
				stadiumSearchInput.SetValueWithoutNotify(item.StadiumName);
				stadiumResultList.style.display = DisplayStyle.None;
			});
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

		public override void ClearState()
		{
			selectedImageBytes = null;
			logoPreview.image = null;
		}

		protected override void InitializeStateChildren()
		{
			
		}
	}
}