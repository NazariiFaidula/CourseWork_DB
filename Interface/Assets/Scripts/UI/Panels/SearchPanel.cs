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
		private Button loadMoreButton;

		private List<MainEntityDTO> _allEntitiesData = new List<MainEntityDTO>();
		private int _currentPage = 1;
		private const int PAGE_SIZE = 20;
		private string _currentSearchName = string.Empty;

		[UxmlAttribute]
		public VisualTreeAsset EntityContainer { get; set; }

		protected override void InitializeOnce()
		{
			base.InitializeOnce();

			pagesContainer = this.panel.visualTree.Q<PagesContainer>();
			panelsContainer = this.panel.visualTree.Q<PanelsContainer>();
			searchListView = this.Q<ListView>("SearchListView");
			loadMoreButton = this.Q<Button>("LoadMoreButton");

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
			var entity = _allEntitiesData[index];
			var container = element.Q<Button>("EntityContainer");
			var label = element.Q<Label>("EntityNameLabel");
			var photoImage = element.Q<Image>("EntityPhotoImage");
			var gap = element.Q<VisualElement>("Gap");

			label.text = entity.EntityName;

			photoImage.image = null;
			photoImage.userData = entity.Photo;

			if (entity.Type == "Стадіон" || entity.Type == "Тренер")
			{
				photoImage.Display(false);
				gap.Display(false);
			}
			else
			{
				photoImage.Display(true);
				gap.Display(true);

				if (!string.IsNullOrEmpty(entity.Photo))
				{
					LoadEntityImage(entity.Photo, photoImage);
				}
			}

			container.clickable = new Clickable(() =>
			{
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
						panelsContainer.GoToPanel<CoachPanel>(entity.EntityId);
						break;
					case "Стадіон":
						if (Utils.GetAccountType(PlayerPrefs.GetString("accessToken", string.Empty)) == AccountType.Admin)
						{
							panelsContainer.GoToPanel<UpdateStadiumPanel>(entity.EntityId);
						}
						else
						{
							pagesContainer?.ShowError("Детальний перегляд стадіону недоступний");
						}
						break;
				}
			});
		}

		private async void LoadEntityImage(string url, Image targetImage)
		{
			using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(url))
			{
				var operation = request.SendWebRequest();

				while (!operation.isDone) await Task.Yield();

				if (request.result == UnityWebRequest.Result.Success)
				{
					if (targetImage.userData != null && targetImage.userData.ToString() == url)
					{
						Texture2D texture = DownloadHandlerTexture.GetContent(request);
						targetImage.image = texture;
					}
				}
			}
		}

		protected override async void InitializeStateChildren()
		{
			var searchField = this.panel.visualTree.Q<TextField>("SearchField");
			_currentSearchName = searchField?.value ?? string.Empty;

			_currentPage = 1;
			_allEntitiesData.Clear();
			searchListView.Rebuild();

			await LoadSearch(_currentSearchName, append: false);
		}

		private async void LoadNextPage()
		{
			_currentPage++;
			await LoadSearch(_currentSearchName, append: true);
		}

		private async Task LoadSearch(string searchName, bool append)
		{
			if (loadMoreButton != null) loadMoreButton.SetEnabled(false);

			string escapedQuery = UnityWebRequest.EscapeURL(searchName ?? string.Empty);
			string url = $"https://localhost:7185/goalasso-football/search?searchName={escapedQuery}&page={_currentPage}&pageSize={PAGE_SIZE}";

			using (UnityWebRequest request = UnityWebRequest.Get(url))
			{
				var operation = request.SendWebRequest();
				while (!operation.isDone) await Task.Yield();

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
				}
				else
				{
					Debug.LogError($"Search Error: {request.error}");
				}
			}

			if (loadMoreButton != null) loadMoreButton.SetEnabled(true);
		}

		public override void ClearState()
		{
			_allEntitiesData.Clear();
			searchListView?.Clear();
			if (loadMoreButton != null)
			{
				loadMoreButton.style.display = DisplayStyle.None;
			}

			if (searchListView != null)
			{
				searchListView.itemsSource = null;
				searchListView.Rebuild();
				searchListView.itemsSource = _allEntitiesData;
			}
		}

		protected override void InitializeEvents() { }
	}
}