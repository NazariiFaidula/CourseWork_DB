using DTO;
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

			coachResultList.makeItem = () =>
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

			coachResultList.bindItem = (element, i) =>
			{
				if (i < _filteredCoachData.Count)
				{
					(element as Label).text = _filteredCoachData[i].CoachName;
				}
			};

			coachResultList.itemsSource = _filteredCoachData;

			coachSearchInput.RegisterValueChangedCallback(evt => FilterCoachData(evt.newValue));

			coachResultList.selectionChanged += (objects) =>
			{
				var selectedCoach = objects.FirstOrDefault() as CoachPreviewDTO;
				if (selectedCoach != null)
				{
					selectedCoachId = selectedCoach.CoachId;
					coachSearchInput.SetValueWithoutNotify(selectedCoach.CoachName);
					coachResultList.style.display = DisplayStyle.None;
				}
			};

			coachSearchInput.RegisterCallback<FocusOutEvent>(evt =>
			{
				coachSearchInput.schedule.Execute(() => coachResultList.style.display = DisplayStyle.None).StartingIn(150);
			});

			stadiumSearchInput = this.Q<TextField>("StadiumSearchInput");
			stadiumResultList = this.Q<ListView>("StadiumResultList");

			stadiumResultList.makeItem = () =>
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

			stadiumResultList.bindItem = (element, i) =>
			{
				if (i < _filteredStadiumData.Count)
				{
					(element as Label).text = _filteredStadiumData[i].StadiumName;
				}
			};

			stadiumResultList.itemsSource = _filteredStadiumData;

			stadiumSearchInput.RegisterValueChangedCallback(evt => FilterStadiumData(evt.newValue));

			stadiumResultList.selectionChanged += (objects) =>
			{
				var selectedStadium = objects.FirstOrDefault() as StadiumPreviewDTO;
				if (selectedStadium != null)
				{
					selectedStadiumId = selectedStadium.StadiumId;
					stadiumSearchInput.SetValueWithoutNotify(selectedStadium.StadiumName);
					stadiumResultList.style.display = DisplayStyle.None;
				}
			};

			stadiumSearchInput.RegisterCallback<FocusOutEvent>(evt =>
			{
				stadiumSearchInput.schedule.Execute(() => stadiumResultList.style.display = DisplayStyle.None).StartingIn(150);
			});

			AssignTabButton("ClubTabButton");
			InitializeEvents();
		}

		protected override async void InitializeStateChildren()
		{
			ResetForm();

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

		protected override void ClearStateChildren()
		{
			_allCoachData?.Clear();
			_allStadiumData?.Clear();
			ResetForm();
		}

		private void ResetForm()
		{
			selectedImageBytes = null;
			selectedImagePath = null;
			if (logoPreview != null) logoPreview.image = null;

			selectedCoachId = null;
			selectedStadiumId = null;
			_filteredCoachData?.Clear();
			_filteredStadiumData?.Clear();

			if (coachResultList != null)
			{
				coachResultList.ClearSelection();
				coachResultList.style.display = DisplayStyle.None;
			}
			if (stadiumResultList != null)
			{
				stadiumResultList.ClearSelection();
				stadiumResultList.style.display = DisplayStyle.None;
			}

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
				coachSearchInput.SetValueWithoutNotify(string.Empty);
			}
			if (stadiumSearchInput != null)
			{
				stadiumSearchInput.SetValueWithoutNotify(string.Empty);
			}
			if (createButton != null)
			{
				createButton.SetEnabled(true);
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
				await CreateClub(clubNameInput.value.Trim(), selectedCoachId.Value, selectedStadiumId.Value);
			};
		}

		private bool AreFieldsValid()
		{
			if (!Utils.ValidateClubName(clubNameInput.value, pagesContainer))
			{
				return false;
			}

			if (selectedCoachId == null)
			{
				pagesContainer.ShowError("Оберіть тренера");
				return false;
			}

			if (selectedStadiumId == null)
			{
				pagesContainer.ShowError("Оберіть стадіон");
				return false;
			}

			if (selectedImageBytes == null || selectedImageBytes.Length == 0)
			{
				pagesContainer.ShowError("Будь ласка, завантажте логотип клубу");
				return false;
			}

			if (selectedImageBytes.Length > Utils.MAX_IMAGE_SIZE)
			{
				pagesContainer.ShowError("Файл занадто великий! Максимальний розмір – 2 МБ");
				return false;
			}

			return true;
		}

		private async Task CreateClub(string name, int coachId, int stadiumId)
		{
			string url = "https://localhost:7185/goalasso-football/clubs/create-club";

			List<IMultipartFormSection> formData = new List<IMultipartFormSection>
			{
				new MultipartFormDataSection("Name", name),
				new MultipartFormDataSection("CoachId", coachId.ToString()),
				new MultipartFormDataSection("StadiumId", stadiumId.ToString())
			};

			if (selectedImageBytes != null)
			{
				string fileName = Path.GetFileName(selectedImagePath);
				formData.Add(new MultipartFormFileSection("LogoFile", selectedImageBytes, fileName, "image/png"));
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
					string successMsg = Utils.ExtractMessage(request.downloadHandler?.text, "Клуб створено успішно");
					pagesContainer.ShowSuccess(successMsg);
					ResetForm();
				}
			}

			createButton.SetEnabled(true);
		}

	}
}