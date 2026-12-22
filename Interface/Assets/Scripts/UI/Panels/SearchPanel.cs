using DTO;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class SearchPanel : Panel
	{
		private PagesContainer pagesContainer;
		private PanelsContainer panelsContainer;
		private ListView searchListView;
		private Label emptySearchLabel;
		private Button loadMoreButton;

		private Button allEntitiesTabButton;
		private Button clubEntitiesTabButton;
		private Button playerEntitiesTabButton;
		private Button leagueEntitiesTabButton;
		private Button coachEntitiesTabButton;
		private Button stadiumEntitiesTabButton;
		private Button refereeEntitiesTabButton;

		private List<MainEntityDTO> _allEntitiesData = new List<MainEntityDTO>();
		private int _currentPage = 1;
		private const int PAGE_SIZE = 20;
		private string _currentSearchName = string.Empty;
		private string _selectedEntityType;
		private int _loadVersion;
		private Texture2D _templateDefaultImage;

		[UxmlAttribute]
		public VisualTreeAsset EntityContainer { get; set; }

		[UxmlAttribute]
		public Texture2D DefaultImage { get; set; }

		protected override void InitializeOnce()
		{
			base.InitializeOnce();

			pagesContainer = this.panel.visualTree.Q<PagesContainer>();
			panelsContainer = this.panel.visualTree.Q<PanelsContainer>();
			searchListView = this.Q<ListView>("SearchListView");
			emptySearchLabel = this.Q<Label>("EmptySearchLabel");
			loadMoreButton = this.Q<Button>("LoadMoreButton");

			allEntitiesTabButton = this.Q<Button>("AllEntitiesTabButton");
			clubEntitiesTabButton = this.Q<Button>("ClubEntitiesTabButton");
			playerEntitiesTabButton = this.Q<Button>("PlayerEntitiesTabButton");
			leagueEntitiesTabButton = this.Q<Button>("LeagueEntitiesTabButton");
			coachEntitiesTabButton = this.Q<Button>("CoachEntitiesTabButton");
			stadiumEntitiesTabButton = this.Q<Button>("StadiumEntitiesTabButton");
			refereeEntitiesTabButton = this.Q<Button>("RefereeEntitiesTabButton");

			if (searchListView != null)
			{
				SetupListView();
			}

			if (loadMoreButton != null)
			{
				loadMoreButton.clicked += LoadNextPage;
				loadMoreButton.style.display = DisplayStyle.None;
			}

			InitializeEvents();
		}

		private void SetupListView()
		{
			searchListView.itemsSource = _allEntitiesData;

			searchListView.makeItem = () =>
			{
				VisualElement parent = new VisualElement();
				VisualElement entityInstance = EntityContainer.CloneTree();
				entityInstance.name = "EntityInstance";
				_templateDefaultImage ??= entityInstance.Q<Image>("EntityPhotoImage")?.image as Texture2D;
				parent.Add(entityInstance);

				parent.Add(Utils.CreateGap(GapDirection.Vertical, 15));
				return parent;
			};

			searchListView.bindItem = BindEntityItem;
			searchListView.selectionType = SelectionType.None;
			searchListView.virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight;
		}

		private void BindEntityItem(VisualElement element, int index)
		{
			if (index < 0 || index >= _allEntitiesData.Count) return;

			var entity = _allEntitiesData[index];
			var container = element.Q<Button>("EntityContainer");
			if (container == null) return;

			var label = container.Q<Label>("EntityNameLabel");
			var photoImage = container.Q<Image>("EntityPhotoImage");
			var gap = container.Q<VisualElement>("Gap");

			if (label != null) label.text = entity.EntityName ?? string.Empty;

			bool isAdminEntity = entity.Type == "Стадіон" || entity.Type == "Тренер" || entity.Type == "Суддя";

			if (isAdminEntity)
			{
				if (photoImage != null)
				{
					photoImage.userData = null;
					photoImage.image = null;
					photoImage.style.display = DisplayStyle.None;
				}
				if (gap != null)
				{
					gap.style.display = DisplayStyle.None;
				}
			}
			else
			{
				if (photoImage != null)
				{
					photoImage.style.display = DisplayStyle.Flex;
				}
				if (gap != null)
				{
					gap.style.display = DisplayStyle.Flex;
				}

				Utils.LoadImageAsync(photoImage, entity.Photo, DefaultImage ?? _templateDefaultImage);
			}

			container.clickable = new Clickable(() =>
			{
				bool isAdmin = Utils.GetAccountType(PlayerPrefs.GetString("accessToken", string.Empty)) == AccountType.Admin;

				switch (entity.Type)
				{
					case "Гравець":
						panelsContainer.GoToPanel<PlayerPanel>(entity.EntityId);
						break;
					case "Клуб":
						panelsContainer.GoToPanel<ClubPanel>(entity.EntityId);
						break;
					case "Ліга":
						panelsContainer.GoToPanel<LeaguePanel>(entity.EntityId);
						break;
					case "Тренер":
						if (isAdmin)
						{
							panelsContainer.GoToPanel<UpdateCoachPanel>(entity.EntityId);
						}
						break;
					case "Стадіон":
						if (isAdmin)
						{
							panelsContainer.GoToPanel<UpdateStadiumPanel>(entity.EntityId);
						}
						break;
					case "Суддя":
						if (isAdmin)
						{
							panelsContainer.GoToPanel<UpdateRefereePanel>(entity.EntityId);
						}
						break;
				}
			});
		}

		protected override async void InitializeStateChildren()
		{
			var searchField = this.panel.visualTree.Q<TextField>("SearchField");
			_currentSearchName = searchField?.value ?? string.Empty;

			UpdateAdminFilterVisibility();
			_selectedEntityType = null;
			SetActiveFilterTab(allEntitiesTabButton);

			_currentPage = 1;
			_allEntitiesData.Clear();
			searchListView.Rebuild();
			UpdateEmptyState(isEmpty: false);

			await LoadSearch(_currentSearchName, append: false);
		}

		private void UpdateAdminFilterVisibility()
		{
			bool isAdmin = Utils.GetAccountType(PlayerPrefs.GetString("accessToken", string.Empty)) == AccountType.Admin;
			coachEntitiesTabButton?.Display(isAdmin);
			stadiumEntitiesTabButton?.Display(isAdmin);
			refereeEntitiesTabButton?.Display(isAdmin);
		}

		private async void LoadNextPage()
		{
			_currentPage++;
			await LoadSearch(_currentSearchName, append: true);
		}

		private async Task LoadSearch(string searchName, bool append)
		{
			int version = ++_loadVersion;
			if (loadMoreButton != null) loadMoreButton.SetEnabled(false);

			bool isAdmin = Utils.GetAccountType(PlayerPrefs.GetString("accessToken", string.Empty)) == AccountType.Admin;
			string endpoint = isAdmin ? "search/admin" : "search";
			string escapedQuery = UnityWebRequest.EscapeURL(searchName ?? string.Empty);
			string url = $"https://localhost:7185/goalasso-football/{endpoint}?searchName={escapedQuery}&page={_currentPage}&pageSize={PAGE_SIZE}";
			if (!string.IsNullOrEmpty(_selectedEntityType))
			{
				url += $"&entityType={UnityWebRequest.EscapeURL(_selectedEntityType)}";
			}

			using (UnityWebRequest request = UnityWebRequest.Get(url))
			{
				if (isAdmin)
				{
					Utils.AttachBearerToken(request);
				}

				var operation = request.SendWebRequest();
				while (!operation.isDone) await Task.Yield();

				if (version != _loadVersion) return;

				if (request.result == UnityWebRequest.Result.Success)
				{
					List<MainEntityDTO> entities = JsonConvert.DeserializeObject<List<MainEntityDTO>>(request.downloadHandler.text);

					if (entities != null && entities.Count > 0)
					{
						if (!append) _allEntitiesData.Clear();

						_allEntitiesData.AddRange(entities);
						searchListView.Rebuild();

						if (loadMoreButton != null)
						{
							loadMoreButton.style.display = entities.Count < PAGE_SIZE ? DisplayStyle.None : DisplayStyle.Flex;
						}
					}
					else
					{
						if (!append)
						{
							_allEntitiesData.Clear();
							searchListView.Rebuild();
						}
						if (loadMoreButton != null) loadMoreButton.style.display = DisplayStyle.None;
					}

					UpdateEmptyState(_allEntitiesData.Count == 0);
				}
				else
				{
					string errorMsg = Utils.ExtractErrorMessage(request);
					Debug.LogError($"Search Error: {errorMsg}");
					pagesContainer?.ShowError(errorMsg);
				}
			}

			if (loadMoreButton != null) loadMoreButton.SetEnabled(true);
		}

		protected override void ClearStateChildren()
		{
			_loadVersion++;
			_selectedEntityType = null;
			SetActiveFilterTab(allEntitiesTabButton);
			_allEntitiesData.Clear();
			if (loadMoreButton != null)
			{
				loadMoreButton.style.display = DisplayStyle.None;
			}

			UpdateEmptyState(isEmpty: false);
			searchListView?.Rebuild();
		}

		private void UpdateEmptyState(bool isEmpty)
		{
			if (searchListView != null)
			{
				searchListView.style.display = isEmpty ? DisplayStyle.None : DisplayStyle.Flex;
			}
			if (emptySearchLabel != null)
			{
				emptySearchLabel.style.display = isEmpty ? DisplayStyle.Flex : DisplayStyle.None;
			}
		}

		protected override void InitializeEvents()
		{
			RegisterFilterTab(allEntitiesTabButton, null);
			RegisterFilterTab(clubEntitiesTabButton, "Клуб");
			RegisterFilterTab(playerEntitiesTabButton, "Гравець");
			RegisterFilterTab(leagueEntitiesTabButton, "Ліга");
			RegisterFilterTab(coachEntitiesTabButton, "Тренер");
			RegisterFilterTab(stadiumEntitiesTabButton, "Стадіон");
			RegisterFilterTab(refereeEntitiesTabButton, "Суддя");
		}

		private void RegisterFilterTab(Button button, string entityType)
		{
			if (button == null) return;

			button.clicked += async () =>
			{
				if (_selectedEntityType == entityType) return;

				_selectedEntityType = entityType;
				SetActiveFilterTab(button);

				_currentPage = 1;
				_allEntitiesData.Clear();
				searchListView?.Rebuild();
				UpdateEmptyState(isEmpty: false);

				await LoadSearch(_currentSearchName, append: false);
			};
		}

		private void SetActiveFilterTab(Button activeButton)
		{
			allEntitiesTabButton?.SetActive(allEntitiesTabButton == activeButton);
			clubEntitiesTabButton?.SetActive(clubEntitiesTabButton == activeButton);
			playerEntitiesTabButton?.SetActive(playerEntitiesTabButton == activeButton);
			leagueEntitiesTabButton?.SetActive(leagueEntitiesTabButton == activeButton);
			coachEntitiesTabButton?.SetActive(coachEntitiesTabButton == activeButton);
			stadiumEntitiesTabButton?.SetActive(stadiumEntitiesTabButton == activeButton);
			refereeEntitiesTabButton?.SetActive(refereeEntitiesTabButton == activeButton);
		}
	}
}