using DTO;
using Newtonsoft.Json;
using SimpleFileBrowser;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;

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
		private Button cancelButton;

		private List<CoachPreviewDTO> _allCoaches = new();
		private List<CoachPreviewDTO> _filteredCoaches = new();
		private List<StadiumPreviewDTO> _allStadiums = new();
		private List<StadiumPreviewDTO> _filteredStadiums = new();

		private int _currentClubId;

		[UxmlAttribute]
		public Texture2D defaultLogo;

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
			ClearStateChildren();

			var coaches = await Utils.LoadPreviewData<CoachPreviewDTO>("coaches");
			if (coaches != null) _allCoaches = coaches;

			var stadiums = await Utils.LoadPreviewData<StadiumPreviewDTO>("stadiums");
			if (stadiums != null) _allStadiums = stadiums;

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
				if (data == null) return;

				clubNameInput.value = data.ClubName ?? string.Empty;
				selectedCoachId = data.CoachId > 0 ? data.CoachId : null;
				selectedStadiumId = data.StadiumInfo != null && data.StadiumInfo.StadiumId > 0
					? data.StadiumInfo.StadiumId
					: null;

				coachSearchInput.SetValueWithoutNotify(data.CoachName ?? string.Empty);
				stadiumSearchInput.SetValueWithoutNotify(data.StadiumInfo?.StadiumName ?? string.Empty);

				if (logoPreview != null)
				{
					Utils.LoadImageAsync(logoPreview, data.LogoPhoto, defaultLogo);
				}
			}
			else
			{
				pagesContainer.ShowError(Utils.ExtractErrorMessage(request));
			}
		}

		protected override void InitializeEvents()
		{
			uploadLogoButton.clicked += OpenFileBrowser;

			updateButton.clicked += async () =>
			{
				if (!AreFieldsValid()) return;
				await UpdateClub();
			};

			deleteButton.clicked += async () => await DeactivateClub();

			cancelButton.clicked += () => panelsContainer.GoBack();

			coachSearchInput.RegisterValueChangedCallback(evt => FilterData(evt.newValue, _allCoaches, _filteredCoaches, coachResultList, x => x.CoachName, ref selectedCoachId));
			stadiumSearchInput.RegisterValueChangedCallback(evt => FilterData(evt.newValue, _allStadiums, _filteredStadiums, stadiumResultList, x => x.StadiumName, ref selectedStadiumId));

			coachSearchInput.RegisterCallback<FocusOutEvent>(evt =>
				coachSearchInput.schedule.Execute(() => coachResultList.style.display = DisplayStyle.None).StartingIn(150));

			stadiumSearchInput.RegisterCallback<FocusOutEvent>(evt =>
				stadiumSearchInput.schedule.Execute(() => stadiumResultList.style.display = DisplayStyle.None).StartingIn(150));
		}

		private async Task UpdateClub()
		{
			string url = "https://localhost:7185/goalasso-football/clubs/update-club";

			List<IMultipartFormSection> formData = new List<IMultipartFormSection>
			{
				new MultipartFormDataSection("ClubId", _currentClubId.ToString()),
				new MultipartFormDataSection("Name", clubNameInput.value.Trim()),
				new MultipartFormDataSection("CoachId", selectedCoachId.Value.ToString()),
				new MultipartFormDataSection("StadiumId", selectedStadiumId.Value.ToString())
			};

			if (selectedImageBytes != null)
			{
				string fileName = Path.GetFileName(selectedImagePath);
				formData.Add(new MultipartFormFileSection("LogoFile", selectedImageBytes, fileName, "image/png"));
			}

			updateButton.SetEnabled(false);

			using (UnityWebRequest request = UnityWebRequest.Post(url, formData))
			{
				request.method = "PUT";
				request.SetRequestHeader("Authorization", "Bearer " + PlayerPrefs.GetString("accessToken"));

				await request.SendWebRequest();

				if (request.result != UnityWebRequest.Result.Success)
				{
					pagesContainer.ShowError(Utils.ExtractErrorMessage(request));
				}
				else
				{
					string successMsg = Utils.ExtractMessage(request.downloadHandler?.text, "Дані клубу успішно оновлено");
					pagesContainer.ShowSuccess(successMsg);
				}
			}

			updateButton.SetEnabled(true);
		}

		private async Task DeactivateClub()
		{
			string url = $"https://localhost:7185/goalasso-football/clubs/deactivate/{_currentClubId}";
			deleteButton.SetEnabled(false);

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
					string successMsg = Utils.ExtractMessage(responseText, wasDeleted ? "Клуб успішно видалено" : "Клуб успішно деактивовано");
					pagesContainer.ShowSuccess(successMsg);
					panelsContainer.GoBackAfterDelete<ClubPanel>(_currentClubId, wasDeleted);
				}
			}
		}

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

			list.bindItem = (el, i) =>
			{
				if (i < filteredSource.Count)
				{
					(el as Label).text = labelSelector(filteredSource[i]);
				}
			};

			list.itemsSource = filteredSource;

			list.selectionChanged += (objs) =>
			{
				if (objs.Any()) onSelection(objs.First() as T);
			};
		}

		private bool AreFieldsValid()
		{
			if (!Utils.ValidateClubName(clubNameInput.value, pagesContainer))
			{
				return false;
			}
			if (selectedCoachId == null) { pagesContainer.ShowError("Оберіть тренера"); return false; }
			if (selectedStadiumId == null) { pagesContainer.ShowError("Оберіть стадіон"); return false; }

			if (selectedImageBytes != null && selectedImageBytes.Length > Utils.MAX_IMAGE_SIZE)
			{
				pagesContainer.ShowError("Файл занадто великий! Максимальний розмір – 2 МБ");
				return false;
			}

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
			list.style.display = filtered.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
		}

		private void SetupListViews()
		{
			SetupSearchList(coachResultList, _filteredCoaches, x => x.CoachName, (item) =>
			{
				selectedCoachId = item.CoachId;
				coachSearchInput.SetValueWithoutNotify(item.CoachName);
				coachResultList.style.display = DisplayStyle.None;
				coachResultList.ClearSelection();
			});

			SetupSearchList(stadiumResultList, _filteredStadiums, x => x.StadiumName, (item) =>
			{
				selectedStadiumId = item.StadiumId;
				stadiumSearchInput.SetValueWithoutNotify(item.StadiumName);
				stadiumResultList.style.display = DisplayStyle.None;
				stadiumResultList.ClearSelection();
			});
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
			FileBrowser.PickMode.Files, false, null, null, "Виберіть логотип", "Завантажити");
		}

		protected override void ClearStateChildren()
		{
			selectedImageBytes = null;
			selectedImagePath = null;
			selectedCoachId = null;
			selectedStadiumId = null;

			if (logoPreview != null) logoPreview.image = null;
			if (clubNameInput != null) clubNameInput.value = string.Empty;
			if (coachSearchInput != null) coachSearchInput.SetValueWithoutNotify(string.Empty);
			if (stadiumSearchInput != null) stadiumSearchInput.SetValueWithoutNotify(string.Empty);
			if (coachResultList != null) coachResultList.style.display = DisplayStyle.None;
			if (stadiumResultList != null) stadiumResultList.style.display = DisplayStyle.None;
			if (deleteButton != null) deleteButton.SetEnabled(true);
			if (updateButton != null) updateButton.SetEnabled(true);
		}

		protected override void InitializeStateChildren() { }
	}
}