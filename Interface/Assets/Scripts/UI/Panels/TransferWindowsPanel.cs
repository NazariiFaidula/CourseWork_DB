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
	public partial class TransferWindowsPanel : Panel
	{
		private PanelsContainer panelsContainer;
		private PagesContainer pagesContainer;

		private Button createAuctionButton;
		private Button closeWindowButton;

		private VisualElement adminOpenWindowContainer;
		private TextField newWindowNameField;
		private Button openWindowButton;

		private DropdownField windowSelectDropdown;
		private Button refreshWindowsButton;
		private Label windowStatusLabel;
		private Label windowDatesLabel;
		private Label windowAuctionsCountLabel;

		private enum CoachAuctionScope
		{
			All,
			MyBids,
			MyAuctions
		}

		private Button allAuctionsTabButton;
		private Button activeAuctionsTabButton;
		private Button pendingAuctionsTabButton;
		private Button approvedAuctionsTabButton;
		private Button completedAuctionsTabButton;
		private Button cancelledAuctionsTabButton;

		private VisualElement coachAuctionScopeContainer;
		private Button scopeAllTabButton;
		private Button scopeMyBidsTabButton;
		private Button scopeMyAuctionsTabButton;

		private ScrollView auctionsScrollView;
		private Label emptyAuctionsLabel;

		private List<TransferWindowPreviewDTO> _windows = new List<TransferWindowPreviewDTO>();
		private TransferWindowPreviewDTO _selectedWindow;
		private TransferAuctionStatus? _selectedStatus;
		private CoachAuctionScope _selectedScope = CoachAuctionScope.All;
		private bool _isUpdatingDropdown;
		private int _windowsLoadVersion;
		private int _auctionsLoadVersion;

		[UxmlAttribute] public VisualTreeAsset AuctionContainer { get; set; }
		[UxmlAttribute] public Texture2D DefaultImage { get; set; }

		protected override void InitializeOnce()
		{
			base.InitializeOnce();
			AssignTabButton("TransfersTabButton");

			panelsContainer = this.panel?.visualTree.Q<PanelsContainer>();
			pagesContainer = this.panel?.visualTree.Q<PagesContainer>();

			createAuctionButton = this.Q<Button>("CreateAuctionButton");
			closeWindowButton = this.Q<Button>("CloseWindowButton");

			adminOpenWindowContainer = this.Q<VisualElement>("AdminOpenWindowContainer");
			newWindowNameField = this.Q<TextField>("NewWindowNameField");
			openWindowButton = this.Q<Button>("OpenWindowButton");

			windowSelectDropdown = this.Q<DropdownField>("WindowSelectDropdown");
			refreshWindowsButton = this.Q<Button>("RefreshWindowsButton");
			windowStatusLabel = this.Q<Label>("WindowStatusLabel");
			windowDatesLabel = this.Q<Label>("WindowDatesLabel");
			windowAuctionsCountLabel = this.Q<Label>("WindowAuctionsCountLabel");

			allAuctionsTabButton = this.Q<Button>("AllAuctionsTabButton");
			activeAuctionsTabButton = this.Q<Button>("ActiveAuctionsTabButton");
			pendingAuctionsTabButton = this.Q<Button>("PendingAuctionsTabButton");
			approvedAuctionsTabButton = this.Q<Button>("ApprovedAuctionsTabButton");
			completedAuctionsTabButton = this.Q<Button>("CompletedAuctionsTabButton");
			cancelledAuctionsTabButton = this.Q<Button>("CancelledAuctionsTabButton");

			coachAuctionScopeContainer = this.Q<VisualElement>("CoachAuctionScopeContainer");
			scopeAllTabButton = this.Q<Button>("ScopeAllAuctionsTabButton");
			scopeMyBidsTabButton = this.Q<Button>("ScopeMyBidsTabButton");
			scopeMyAuctionsTabButton = this.Q<Button>("ScopeMyAuctionsTabButton");

			auctionsScrollView = this.Q<ScrollView>("AuctionsScrollView");
			emptyAuctionsLabel = this.Q<Label>("EmptyAuctionsLabel");

			InitializeEvents();
		}

		protected override void InitializeEvents()
		{
			if (createAuctionButton != null)
			{
				createAuctionButton.clicked += () => panelsContainer?.GoToPanel<CreateAuctionPanel>();
			}

			if (openWindowButton != null)
			{
				openWindowButton.clicked += async () => await OpenWindowAsync();
			}

			if (closeWindowButton != null)
			{
				closeWindowButton.clicked += async () => await CloseSelectedWindowAsync();
			}

			if (refreshWindowsButton != null)
			{
				refreshWindowsButton.clicked += async () => await LoadWindowsAsync(_selectedWindow?.TransferWindowId);
			}

			if (windowSelectDropdown != null)
			{
				windowSelectDropdown.RegisterValueChangedCallback(_ =>
				{
					if (_isUpdatingDropdown) return;

					int idx = windowSelectDropdown.index;
					if (idx >= 0 && idx < _windows.Count)
					{
						SelectWindow(idx);
					}
				});
			}

			RegisterStatusTab(allAuctionsTabButton, null);
			RegisterStatusTab(activeAuctionsTabButton, TransferAuctionStatus.Active);
			RegisterStatusTab(pendingAuctionsTabButton, TransferAuctionStatus.PendingApproval);
			RegisterStatusTab(approvedAuctionsTabButton, TransferAuctionStatus.Approved);
			RegisterStatusTab(completedAuctionsTabButton, TransferAuctionStatus.Completed);
			RegisterStatusTab(cancelledAuctionsTabButton, TransferAuctionStatus.Cancelled);

			RegisterScopeTab(scopeAllTabButton, CoachAuctionScope.All);
			RegisterScopeTab(scopeMyBidsTabButton, CoachAuctionScope.MyBids);
			RegisterScopeTab(scopeMyAuctionsTabButton, CoachAuctionScope.MyAuctions);
		}

		private void RegisterStatusTab(Button button, TransferAuctionStatus? status)
		{
			if (button == null) return;

			button.clicked += () =>
			{
				if (_selectedStatus == status) return;

				SelectStatusFilter(button, status);
				if (_selectedWindow != null)
				{
					_ = LoadAuctionsAsync(_selectedWindow.TransferWindowId, _selectedStatus, _selectedScope, ++_auctionsLoadVersion);
				}
			};
		}

		private void RegisterScopeTab(Button button, CoachAuctionScope scope)
		{
			if (button == null) return;

			button.clicked += () =>
			{
				if (_selectedScope == scope) return;

				SelectScopeFilter(button, scope);
				if (_selectedWindow != null)
				{
					_ = LoadAuctionsAsync(_selectedWindow.TransferWindowId, _selectedStatus, _selectedScope, ++_auctionsLoadVersion);
				}
			};
		}

		protected override async void InitializeStateChildren()
		{
			_selectedStatus = null;
			_selectedScope = CoachAuctionScope.All;
			SetActiveStatusTab(allAuctionsTabButton);
			SetActiveScopeTab(scopeAllTabButton);
			UpdateActionControls();

			await LoadWindowsAsync();
		}

		private void SelectStatusFilter(Button activeButton, TransferAuctionStatus? status)
		{
			_selectedStatus = status;
			SetActiveStatusTab(activeButton);
		}

		private void SelectScopeFilter(Button activeButton, CoachAuctionScope scope)
		{
			_selectedScope = scope;
			SetActiveScopeTab(activeButton);
		}

		private void SetActiveScopeTab(Button activeButton)
		{
			Button[] tabs =
			{
				scopeAllTabButton,
				scopeMyBidsTabButton,
				scopeMyAuctionsTabButton
			};

			foreach (Button tab in tabs)
			{
				tab?.SetActive(tab == activeButton);
			}
		}

		private void SetActiveStatusTab(Button activeButton)
		{
			Button[] tabs =
			{
				allAuctionsTabButton,
				activeAuctionsTabButton,
				pendingAuctionsTabButton,
				approvedAuctionsTabButton,
				completedAuctionsTabButton,
				cancelledAuctionsTabButton
			};

			foreach (Button tab in tabs)
			{
				tab?.SetActive(tab == activeButton);
			}
		}

		private void UpdateActionControls()
		{
			AccountType role = Utils.GetAccountType(PlayerPrefs.GetString("accessToken", string.Empty));
			bool isAdmin = role == AccountType.Admin;
			bool isCoachWithClub = role == AccountType.Coach && Utils.CoachStaticDTO?.ClubId.HasValue == true;
			bool hasOpenWindow = _windows.Any(w => w.Status == TransferWindowStatus.Open);

			adminOpenWindowContainer.Display(isAdmin && !hasOpenWindow);
			closeWindowButton.Display(isAdmin && _selectedWindow != null && _selectedWindow.Status == TransferWindowStatus.Open);
			createAuctionButton.Display(isCoachWithClub && hasOpenWindow);
			coachAuctionScopeContainer.Display(isCoachWithClub);

			if (!isCoachWithClub && _selectedScope != CoachAuctionScope.All)
			{
				SelectScopeFilter(scopeAllTabButton, CoachAuctionScope.All);
			}
		}

		private async Task LoadWindowsAsync(int? preferredWindowId = null)
		{
			int version = ++_windowsLoadVersion;
			refreshWindowsButton?.SetEnabled(false);

			try
			{
				string url = "https://localhost:7185/goalasso-football/transfers/windows";
				using (UnityWebRequest request = UnityWebRequest.Get(url))
				{
					Utils.AttachBearerToken(request);

					var operation = request.SendWebRequest();
					while (!operation.isDone) await Task.Yield();

					if (version != _windowsLoadVersion) return;

					if (request.result != UnityWebRequest.Result.Success)
					{
						pagesContainer?.ShowError(Utils.ExtractErrorMessage(request));
						SetNoWindowsState();
						return;
					}

					_windows = JsonConvert.DeserializeObject<List<TransferWindowPreviewDTO>>(request.downloadHandler.text)
						?? new List<TransferWindowPreviewDTO>();

					if (_windows.Count == 0)
					{
						SetNoWindowsState();
						return;
					}

					PopulateWindowsDropdown(preferredWindowId);
				}
			}
			finally
			{
				if (version == _windowsLoadVersion)
				{
					refreshWindowsButton?.SetEnabled(true);
				}
			}
		}

		private void PopulateWindowsDropdown(int? preferredWindowId)
		{
			List<string> labels = _windows
				.Select(w => $"{w.Name} – {w.OpenedAt.ToLocalTime():dd.MM.yyyy}")
				.ToList();

			int targetIdx = -1;
			if (preferredWindowId.HasValue)
			{
				targetIdx = _windows.FindIndex(w => w.TransferWindowId == preferredWindowId.Value);
			}
			if (targetIdx < 0)
			{
				targetIdx = _windows.FindIndex(w => w.Status == TransferWindowStatus.Open);
			}
			if (targetIdx < 0)
			{
				targetIdx = 0;
			}

			_isUpdatingDropdown = true;
			try
			{
				if (windowSelectDropdown != null)
				{
					windowSelectDropdown.SetEnabled(true);
					windowSelectDropdown.choices = labels;
					windowSelectDropdown.SetValueWithoutNotify(labels[targetIdx]);
					windowSelectDropdown.index = targetIdx;
				}
			}
			finally
			{
				_isUpdatingDropdown = false;
			}

			SelectWindow(targetIdx);
		}

		private void SelectWindow(int index)
		{
			_selectedWindow = _windows[index];

			Utils.SetWindowStatusBadge(windowStatusLabel, _selectedWindow.Status);

			if (windowDatesLabel != null)
			{
				string openedText = _selectedWindow.OpenedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm");
				string closedText = _selectedWindow.ClosedAt.HasValue
					? _selectedWindow.ClosedAt.Value.ToLocalTime().ToString("dd.MM.yyyy HH:mm")
					: "триває";
				windowDatesLabel.text = $"Період: {openedText} – {closedText}";
			}

			if (windowAuctionsCountLabel != null)
			{
				windowAuctionsCountLabel.text = $"Аукціонів: {_selectedWindow.AuctionsCount}";
			}

			UpdateActionControls();
			_ = LoadAuctionsAsync(_selectedWindow.TransferWindowId, _selectedStatus, _selectedScope, ++_auctionsLoadVersion);
		}

		private void SetNoWindowsState()
		{
			_selectedWindow = null;

			_isUpdatingDropdown = true;
			try
			{
				if (windowSelectDropdown != null)
				{
					windowSelectDropdown.choices = new List<string>();
					windowSelectDropdown.SetValueWithoutNotify(string.Empty);
					windowSelectDropdown.SetEnabled(false);
				}
			}
			finally
			{
				_isUpdatingDropdown = false;
			}

			if (windowStatusLabel != null)
			{
				windowStatusLabel.RemoveFromClassList("status-active");
				windowStatusLabel.RemoveFromClassList("status-cancelled");
				windowStatusLabel.text = "Відсутні";
			}

			if (windowDatesLabel != null)
			{
				windowDatesLabel.text = "Період: –";
			}

			if (windowAuctionsCountLabel != null)
			{
				windowAuctionsCountLabel.text = "Аукціонів: 0";
			}

			auctionsScrollView?.Clear();
			if (emptyAuctionsLabel != null)
			{
				emptyAuctionsLabel.text = "Трансферних вікон ще не створено";
				emptyAuctionsLabel.style.display = DisplayStyle.Flex;
			}
			if (auctionsScrollView != null)
			{
				auctionsScrollView.style.display = DisplayStyle.None;
			}

			UpdateActionControls();
		}

		private async Task LoadAuctionsAsync(int windowId, TransferAuctionStatus? statusFilter, CoachAuctionScope scopeFilter, int version)
		{
			var queryParams = new List<string>();
			if (statusFilter.HasValue)
			{
				queryParams.Add($"status={statusFilter.Value}");
			}
			if (scopeFilter == CoachAuctionScope.MyBids)
			{
				queryParams.Add("scope=myBids");
			}
			else if (scopeFilter == CoachAuctionScope.MyAuctions)
			{
				queryParams.Add("scope=myAuctions");
			}

			string url = $"https://localhost:7185/goalasso-football/transfers/auctions/window/{windowId}";
			if (queryParams.Count > 0)
			{
				url += "?" + string.Join("&", queryParams);
			}

			using (UnityWebRequest request = UnityWebRequest.Get(url))
			{
				Utils.AttachBearerToken(request);

				var operation = request.SendWebRequest();
				while (!operation.isDone) await Task.Yield();

				if (version != _auctionsLoadVersion) return;

				if (request.result != UnityWebRequest.Result.Success)
				{
					pagesContainer?.ShowError(Utils.ExtractErrorMessage(request));
					RenderAuctions(new List<TransferAuctionPreviewDTO>());
					return;
				}

				List<TransferAuctionPreviewDTO> auctions = JsonConvert.DeserializeObject<List<TransferAuctionPreviewDTO>>(request.downloadHandler.text)
					?? new List<TransferAuctionPreviewDTO>();

				if (!statusFilter.HasValue && scopeFilter == CoachAuctionScope.All && windowAuctionsCountLabel != null)
				{
					windowAuctionsCountLabel.text = $"Аукціонів: {auctions.Count}";
				}

				RenderAuctions(auctions);
			}
		}

		private void RenderAuctions(List<TransferAuctionPreviewDTO> auctions)
		{
			auctionsScrollView?.Clear();

			bool hasItems = auctions != null && auctions.Count > 0;
			if (emptyAuctionsLabel != null)
			{
				emptyAuctionsLabel.text = "У цьому трансферному вікні немає аукціонів за обраним фільтром";
				emptyAuctionsLabel.style.display = hasItems ? DisplayStyle.None : DisplayStyle.Flex;
			}
			if (auctionsScrollView != null)
			{
				auctionsScrollView.style.display = hasItems ? DisplayStyle.Flex : DisplayStyle.None;
			}

			if (!hasItems || auctionsScrollView == null || AuctionContainer == null)
			{
				return;
			}

			for (int i = 0; i < auctions.Count; i++)
			{
				TransferAuctionPreviewDTO auction = auctions[i];
				VisualElement card = AuctionContainer.CloneTree();

				Button cardButton = card.Q<Button>("AuctionCardButton");
				if (cardButton != null)
				{
					int auctionId = auction.TransferAuctionId;
					cardButton.clicked += () => panelsContainer?.GoToPanel<TransferAuctionPanel>(auctionId);
				}

				SetLabelText(card, "PlayerNameLabel", auction.PlayerName);
				SetLabelText(card, "PlayerPositionLabel", auction.Position.GetEnumDescription());
				SetLabelText(card, "SellerClubNameLabel", auction.SellerClubName);
				SetLabelText(card, "StartingPriceLabel", $"Старт: {Utils.FormatMoney(auction.StartingPrice)}");

				SetLabelText(card, "CurrentBidLabel", auction.CurrentHighestBid.HasValue
					? $"Ставка: {Utils.FormatMoney(auction.CurrentHighestBid.Value)}"
					: "Ставок ще немає");

				SetLabelText(card, "HighestBidderLabel", auction.BidsCount > 0 && !string.IsNullOrWhiteSpace(auction.CurrentHighestBidderClubName)
					? $"Лідер: {auction.CurrentHighestBidderClubName} ({auction.BidsCount} ст.)"
					: "Лідер: –");

				Utils.SetAuctionStatusBadge(card.Q<Label>("AuctionStatusLabel"), auction.Status);
				SetLabelText(card, "CreatedAtLabel", auction.CreatedAt.ToLocalTime().ToString("dd.MM.yyyy"));

				Utils.LoadImageAsync(card.Q<Image>("PlayerPhotoImage"), auction.PlayerPhoto, DefaultImage);
				Utils.LoadImageAsync(card.Q<Image>("SellerClubLogoImage"), auction.SellerClubLogo, DefaultImage);

				auctionsScrollView.Add(card);

				if (i < auctions.Count - 1)
				{
					auctionsScrollView.Add(Utils.CreateGap(GapDirection.Vertical, 12));
				}
			}
		}

		private async Task OpenWindowAsync()
		{
			string windowName = newWindowNameField?.value?.Trim() ?? string.Empty;
			if (string.IsNullOrWhiteSpace(windowName))
			{
				pagesContainer?.ShowError("Введіть назву трансферного вікна");
				return;
			}

			openWindowButton?.SetEnabled(false);

			try
			{
				string url = "https://localhost:7185/goalasso-football/transfers/windows/open";
				string json = JsonConvert.SerializeObject(new TransferWindowCreateDTO { Name = windowName });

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

					TransferWindowPreviewDTO created = JsonConvert.DeserializeObject<TransferWindowPreviewDTO>(request.downloadHandler.text);
					newWindowNameField?.SetValueWithoutNotify(string.Empty);
					pagesContainer?.ShowSuccess("Трансферне вікно відкрито");

					await LoadWindowsAsync(created?.TransferWindowId);
				}
			}
			finally
			{
				openWindowButton?.SetEnabled(true);
			}
		}

		private async Task CloseSelectedWindowAsync()
		{
			if (_selectedWindow == null || _selectedWindow.Status != TransferWindowStatus.Open)
			{
				return;
			}

			int targetWindowId = _selectedWindow.TransferWindowId;
			closeWindowButton?.SetEnabled(false);

			try
			{
				string url = $"https://localhost:7185/goalasso-football/transfers/windows/{targetWindowId}/close";
				using (UnityWebRequest request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
				{
					request.downloadHandler = new DownloadHandlerBuffer();
					Utils.AttachBearerToken(request);

					var operation = request.SendWebRequest();
					while (!operation.isDone) await Task.Yield();

					if (request.result != UnityWebRequest.Result.Success)
					{
						pagesContainer?.ShowError(Utils.ExtractErrorMessage(request));
						return;
					}

					pagesContainer?.ShowSuccess(Utils.ExtractMessage(request.downloadHandler?.text, "Трансферне вікно закрито"));
					await LoadWindowsAsync(targetWindowId);
				}
			}
			finally
			{
				closeWindowButton?.SetEnabled(true);
			}
		}

		private static void SetLabelText(VisualElement root, string name, string value)
		{
			Label label = root.Q<Label>(name);
			if (label != null)
			{
				label.text = value;
			}
		}

		protected override void ClearStateChildren()
		{
			_windowsLoadVersion++;
			_auctionsLoadVersion++;
			_windows.Clear();
			_selectedWindow = null;
			_selectedStatus = null;
			_selectedScope = CoachAuctionScope.All;

			if (newWindowNameField != null)
			{
				newWindowNameField.SetValueWithoutNotify(string.Empty);
			}

			SetNoWindowsState();
			if (emptyAuctionsLabel != null)
			{
				emptyAuctionsLabel.style.display = DisplayStyle.None;
			}

			adminOpenWindowContainer.Display(false);
			closeWindowButton.Display(false);
			createAuctionButton.Display(false);
			coachAuctionScopeContainer.Display(false);
		}
	}
}
