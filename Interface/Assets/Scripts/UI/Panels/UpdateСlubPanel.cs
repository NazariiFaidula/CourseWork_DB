using DTO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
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
				selectedCoachId = data.CoachId;
				selectedStadiumId = data.StadiumInfo?.StadiumId;

				coachSearchInput.SetValueWithoutNotify(data.CoachName ?? string.Empty);
				stadiumSearchInput.SetValueWithoutNotify(data.StadiumInfo?.StadiumName ?? string.Empty);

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
				new MultipartFormDataSection("CoachId", selectedCoachId.ToString()),
				new MultipartFormDataSection("StadiumId", selectedStadiumId.ToString())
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
					pagesContainer.ShowError(request.downloadHandler == null || string.IsNullOrEmpty(request.downloadHandler.text) ? request.error : request.downloadHandler.text);
				}
				else
				{
					pagesContainer.ShowSuccess("Дані клубу успішно оновлено");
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
					pagesContainer.ShowError(request.downloadHandler == null || string.IsNullOrEmpty(request.downloadHandler.text) ? request.error : request.downloadHandler.text);
					deleteButton.SetEnabled(true);
				}
				else
				{
					string successMsg = ExtractMessage(request.downloadHandler?.text, "Клуб успішно деактивовано");
					pagesContainer.ShowSuccess(successMsg);
					panelsContainer.GoBack(true);
				}
			}
		}

		private static string ExtractMessage(string responseText, string fallback)
		{
			if (string.IsNullOrWhiteSpace(responseText)) return fallback;
			try
			{
				var obj = JObject.Parse(responseText);
				string msg = (string)obj["message"];
				return string.IsNullOrWhiteSpace(msg) ? fallback : msg;
			}
			catch
			{
				return responseText;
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
			string clubName = clubNameInput.value?.Trim() ?? string.Empty;
			if (clubName.Length < 3 || clubName.Length > 50)
			{
				pagesContainer.ShowError("Довжина назви клубу має бути від 3 до 50 символів");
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
			FileBrowser.SetFilters(true, new FileBrowser.Filter("Images", ".png", ".jpg", ".jpeg"));
			FileBrowser.SetDefaultFilter(".png");

			FileBrowser.ShowLoadDialog((paths) =>
			{
				selectedImagePath = paths[0];
				selectedImageBytes = File.ReadAllBytes(selectedImagePath);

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
			selectedImagePath = null;
			selectedCoachId = null;
			selectedStadiumId = null;

			if (logoPreview != null) logoPreview.image = null;
			if (clubNameInput != null) clubNameInput.value = string.Empty;
			if (coachSearchInput != null) coachSearchInput.SetValueWithoutNotify(string.Empty);
			if (stadiumSearchInput != null) stadiumSearchInput.SetValueWithoutNotify(string.Empty);
			if (deleteButton != null) deleteButton.SetEnabled(true);
			if (updateButton != null) updateButton.SetEnabled(true);
		}

		protected override void InitializeStateChildren() { }
	}
}