using DTO;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class CreateAuctionPanel : Panel
	{
		private PanelsContainer panelsContainer;
		private PagesContainer pagesContainer;

		private Button backButton;
		private TextField playerSearchInput;
		private ListView playerResultList;
		private Label selectedPlayerInfoLabel;
		private IntegerField startingPriceField;
		private Button cancelButton;
		private Button createAuctionSubmitButton;

		private readonly List<PlayerPreviewDTO> _allClubPlayers = new List<PlayerPreviewDTO>();
		private readonly List<PlayerPreviewDTO> _filteredPlayers = new List<PlayerPreviewDTO>();
		private PlayerPreviewDTO _selectedPlayer;
		private int? _clubId;
		private int _loadVersion;

		protected override void InitializeOnce()
		{
			base.InitializeOnce();

			panelsContainer = this.panel?.visualTree.Q<PanelsContainer>();
			pagesContainer = this.panel?.visualTree.Q<PagesContainer>();

			backButton = this.Q<Button>("BackButton");
			playerSearchInput = this.Q<TextField>("PlayerSearchInput");
			playerResultList = this.Q<ListView>("PlayerResultList");
			selectedPlayerInfoLabel = this.Q<Label>("SelectedPlayerInfoLabel");
			startingPriceField = this.Q<IntegerField>("StartingPriceField");
			Utils.ConfigureDigitsOnly(startingPriceField);
			cancelButton = this.Q<Button>("CancelButton");
			createAuctionSubmitButton = this.Q<Button>("CreateAuctionSubmitButton");

			SetupPlayerListView();
			InitializeEvents();
		}

		private void SetupPlayerListView()
		{
			if (playerResultList == null) return;

			playerResultList.fixedItemHeight = 45;
			playerResultList.makeItem = () =>
			{
				Label label = new Label();
				label.style.paddingLeft = 15;
				label.style.paddingRight = 15;
				label.style.justifyContent = Justify.Center;
				label.style.height = Length.Percent(100);
				label.style.fontSize = 18;
				label.style.color = Color.white;
				return label;
			};

			playerResultList.bindItem = (element, i) =>
			{
				if (i < _filteredPlayers.Count && element is Label label)
				{
					PlayerPreviewDTO player = _filteredPlayers[i];
					label.text = $"{player.PlayerName} ({player.Position.GetEnumDescription()})";
				}
			};

			playerResultList.itemsSource = _filteredPlayers;
			playerResultList.style.display = DisplayStyle.None;
		}

		protected override void InitializeEvents()
		{
			if (backButton != null)
			{
				backButton.clicked += () => panelsContainer?.GoBack();
			}

			if (cancelButton != null)
			{
				cancelButton.clicked += () => panelsContainer?.GoBack();
			}

			if (playerSearchInput != null)
			{
				playerSearchInput.RegisterValueChangedCallback(evt => FilterPlayers(evt.newValue, showWhenEmpty: false));

				playerSearchInput.RegisterCallback<FocusInEvent>(_ =>
				{
					if (_allClubPlayers.Count > 0 && string.IsNullOrWhiteSpace(playerSearchInput.value))
					{
						FilterPlayers(string.Empty, showWhenEmpty: true);
					}
				});

				playerSearchInput.RegisterCallback<FocusOutEvent>(_ =>
				{
					playerSearchInput.schedule.Execute(() =>
					{
						if (playerResultList != null)
						{
							playerResultList.style.display = DisplayStyle.None;
						}
					}).StartingIn(150);
				});
			}

			if (playerResultList != null)
			{
				playerResultList.selectionChanged += objects =>
				{
					PlayerPreviewDTO selected = objects.FirstOrDefault() as PlayerPreviewDTO;
					if (selected == null) return;

					SelectPlayer(selected);
				};
			}

			if (createAuctionSubmitButton != null)
			{
				createAuctionSubmitButton.clicked += async () => await CreateAuctionAsync();
			}
		}

		protected override async void InitializeStateChildren()
		{
			ResetForm();
			int version = _loadVersion;

			AccountType accountType = Utils.GetAccountType(PlayerPrefs.GetString("accessToken", string.Empty));
			int? clubId = Utils.CoachStaticDTO?.ClubId;

			if (accountType != AccountType.Coach || !clubId.HasValue)
			{
				_clubId = null;
				SetSelectedInfo("Виставляти гравців на аукціон може лише тренер клубу", isSelected: false);
				createAuctionSubmitButton?.SetEnabled(false);
				return;
			}

			_clubId = clubId.Value;
			createAuctionSubmitButton?.SetEnabled(true);
			await LoadClubPlayersAsync(_clubId.Value, version);
		}

		private async Task LoadClubPlayersAsync(int clubId, int version)
		{
			string url = $"https://localhost:7185/goalasso-football/matches/club-players/{clubId}";
			using (UnityWebRequest request = UnityWebRequest.Get(url))
			{
				Utils.AttachBearerToken(request);

				var operation = request.SendWebRequest();
				while (!operation.isDone) await Task.Yield();

				if (version != _loadVersion) return;

				if (request.result != UnityWebRequest.Result.Success)
				{
					pagesContainer?.ShowError(Utils.ExtractErrorMessage(request));
					return;
				}

				List<PlayerPreviewDTO> players = JsonConvert.DeserializeObject<List<PlayerPreviewDTO>>(request.downloadHandler.text)
					?? new List<PlayerPreviewDTO>();

				_allClubPlayers.Clear();
				_allClubPlayers.AddRange(players);

				if (_allClubPlayers.Count == 0)
				{
					SetSelectedInfo("У вашому клубі немає доступних гравців", isSelected: false);
				}
			}
		}

		private void FilterPlayers(string searchTerm, bool showWhenEmpty)
		{
			if (_selectedPlayer != null && !string.Equals(searchTerm, _selectedPlayer.PlayerName, StringComparison.Ordinal))
			{
				_selectedPlayer = null;
				SetSelectedInfo("Оберіть гравця вашого клубу зі списку нижче", isSelected: false);
			}

			_filteredPlayers.Clear();

			if (string.IsNullOrWhiteSpace(searchTerm))
			{
				if (showWhenEmpty)
				{
					_filteredPlayers.AddRange(_allClubPlayers);
				}
			}
			else
			{
				string query = searchTerm.Trim();
				_filteredPlayers.AddRange(_allClubPlayers.Where(p =>
					!string.IsNullOrEmpty(p.PlayerName) &&
					p.PlayerName.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0));
			}

			if (playerResultList != null)
			{
				playerResultList.ClearSelection();
				playerResultList.Rebuild();
				playerResultList.style.display = _filteredPlayers.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
			}
		}

		private void SelectPlayer(PlayerPreviewDTO player)
		{
			_selectedPlayer = player;
			playerSearchInput?.SetValueWithoutNotify(player.PlayerName);
			SetSelectedInfo($"Обрано: {player.PlayerName} ({player.Position.GetEnumDescription()})", isSelected: true);

			if (playerResultList != null)
			{
				playerResultList.style.display = DisplayStyle.None;
				playerResultList.ClearSelection();
			}
		}

		private async Task CreateAuctionAsync()
		{
			if (!_clubId.HasValue)
			{
				pagesContainer?.ShowError("Виставляти гравців на аукціон може лише тренер клубу");
				return;
			}

			if (_selectedPlayer == null)
			{
				pagesContainer?.ShowError("Оберіть гравця вашого клубу зі списку");
				return;
			}

			int startingPrice = startingPriceField != null ? startingPriceField.value : 0;
			if (startingPrice <= 0)
			{
				pagesContainer?.ShowError("Початкова ціна має бути більшою за 0");
				return;
			}

			createAuctionSubmitButton?.SetEnabled(false);

			try
			{
				string url = "https://localhost:7185/goalasso-football/transfers/auctions/create";
				string json = JsonConvert.SerializeObject(new TransferAuctionCreateDTO
				{
					PlayerId = _selectedPlayer.PlayerId,
					SellerClubId = _clubId.Value,
					StartingPrice = startingPrice
				});

				using (UnityWebRequest request = UnityWebRequest.Post(url, json, "application/json"))
				{
					Utils.AttachBearerToken(request);

					var operation = request.SendWebRequest();
					while (!operation.isDone) await Task.Yield();

					if (request.result != UnityWebRequest.Result.Success)
					{
						pagesContainer?.ShowError(Utils.ExtractErrorMessage(request));
						return;
					}

					pagesContainer?.ShowSuccess(Utils.ExtractMessage(request.downloadHandler?.text, "Гравця успішно виставлено на аукціон"));
					panelsContainer?.GoBack();
				}
			}
			finally
			{
				createAuctionSubmitButton?.SetEnabled(true);
			}
		}

		private void SetSelectedInfo(string message, bool isSelected)
		{
			if (selectedPlayerInfoLabel == null) return;

			selectedPlayerInfoLabel.text = message;
			selectedPlayerInfoLabel.EnableInClassList("white", isSelected);
			selectedPlayerInfoLabel.EnableInClassList("grey", !isSelected);
		}

		private void ResetForm()
		{
			_loadVersion++;
			_allClubPlayers.Clear();
			_filteredPlayers.Clear();
			_selectedPlayer = null;
			_clubId = null;

			playerSearchInput?.SetValueWithoutNotify(string.Empty);
			startingPriceField?.SetValueWithoutNotify(0);

			if (playerResultList != null)
			{
				playerResultList.ClearSelection();
				playerResultList.Rebuild();
				playerResultList.style.display = DisplayStyle.None;
			}

			SetSelectedInfo("Оберіть гравця вашого клубу зі списку нижче", isSelected: false);
			createAuctionSubmitButton?.SetEnabled(true);
		}

		protected override void ClearStateChildren()
		{
			ResetForm();
		}
	}
}
