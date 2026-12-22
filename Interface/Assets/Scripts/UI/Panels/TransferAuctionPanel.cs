using DTO;
using Newtonsoft.Json;
using OMG.UI.DatePickerUITK;
using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class TransferAuctionPanel : EntityPanel
	{
		private PanelsContainer panelsContainer;
		private PagesContainer pagesContainer;

		private Button backButton;
		private Image playerPhotoImage;
		private Button playerButton;
		private Label playerNameLabel;
		private Label positionLabel;
		private Button sellerClubButton;
		private Image sellerClubLogoImage;
		private Label sellerClubNameLabel;
		private Label startingPriceLabel;
		private Label currentHighestBidLabel;
		private Label statusLabel;
		private Label createdAtLabel;

		private Button cancelAuctionButton;
		private VisualElement adminApprovalContainer;
		private Button approveAuctionButton;
		private Button rejectAuctionButton;

		private VisualElement placeBidContainer;
		private IntegerField bidAmountField;
		private Button placeBidButton;

		private VisualElement completeTransferContainer;
		private DatePicker contractEndCalendar;
		private Button contractEndDateButton;
		private IntegerField newCostField;
		private Button completeTransferButton;

		private Button bidsTabButton;
		private Button statusHistoryTabButton;
		private VisualElement auctionTabsGap;
		private AuctionBidsSubPanel bidsSubPanel;
		private AuctionStatusHistorySubPanel statusHistorySubPanel;

		private TransferAuctionDTO _auctionData;
		private int _auctionId;
		private int _loadVersion;
		private bool _isCalendarOpened;

		[UxmlAttribute] public Texture2D DefaultImage { get; set; }

		protected override void InitializeOnce()
		{
			base.InitializeOnce();

			panelsContainer = this.panel?.visualTree.Q<PanelsContainer>();
			pagesContainer = this.panel?.visualTree.Q<PagesContainer>();

			backButton = this.Q<Button>("BackButton");
			playerPhotoImage = this.Q<Image>("PlayerPhotoImage");
			playerButton = this.Q<Button>("PlayerButton");
			playerNameLabel = this.Q<Label>("PlayerNameLabel");
			positionLabel = this.Q<Label>("PositionLabel");
			sellerClubButton = this.Q<Button>("SellerClubButton");
			sellerClubLogoImage = this.Q<Image>("SellerClubLogoImage");
			sellerClubNameLabel = this.Q<Label>("SellerClubNameLabel");
			startingPriceLabel = this.Q<Label>("StartingPriceLabel");
			currentHighestBidLabel = this.Q<Label>("CurrentHighestBidLabel");
			statusLabel = this.Q<Label>("StatusLabel");
			createdAtLabel = this.Q<Label>("CreatedAtLabel");

			cancelAuctionButton = this.Q<Button>("CancelAuctionButton");
			adminApprovalContainer = this.Q<VisualElement>("AdminApprovalContainer");
			approveAuctionButton = this.Q<Button>("ApproveAuctionButton");
			rejectAuctionButton = this.Q<Button>("RejectAuctionButton");

			placeBidContainer = this.Q<VisualElement>("PlaceBidContainer");
			bidAmountField = this.Q<IntegerField>("BidAmountField");
			Utils.ConfigureDigitsOnly(bidAmountField);
			placeBidButton = this.Q<Button>("PlaceBidButton");

			completeTransferContainer = this.Q<VisualElement>("CompleteTransferContainer");
			contractEndCalendar = this.Q<DatePicker>("ContractEndCalendar");
			contractEndDateButton = this.Q<Button>("ContractEndDateButton");
			newCostField = this.Q<IntegerField>("NewCostField");
			Utils.ConfigureDigitsOnly(newCostField);
			completeTransferButton = this.Q<Button>("CompleteTransferButton");

			bidsTabButton = this.Q<Button>("AuctionBidsTabButton");
			statusHistoryTabButton = this.Q<Button>("AuctionStatusHistoryTabButton");
			auctionTabsGap = this.Q<VisualElement>("AuctionTabs")?.Q<VisualElement>("Gap");
			bidsSubPanel = this.Q<AuctionBidsSubPanel>();
			statusHistorySubPanel = this.Q<AuctionStatusHistorySubPanel>();

			if (contractEndCalendar != null)
			{
				contractEndCalendar.ClickAgainToDeselect = false;
				contractEndCalendar.MinYear = DateTime.Today.Year;
				contractEndCalendar.MaxYear = DateTime.Today.AddYears(20).Year;
			}

			InitializeEvents();
		}

		protected override void InitializeEvents()
		{
			if (backButton != null)
			{
				backButton.clicked += () => panelsContainer?.GoBack();
			}

			if (playerButton != null)
			{
				playerButton.clicked += () =>
				{
					if (_auctionData == null || _auctionData.PlayerId <= 0) return;
					panelsContainer?.GoToPanel<PlayerPanel>(_auctionData.PlayerId);
				};
			}

			if (sellerClubButton != null)
			{
				sellerClubButton.clicked += () =>
				{
					if (_auctionData == null || _auctionData.SellerClubId <= 0) return;
					panelsContainer?.GoToPanel<ClubPanel>(_auctionData.SellerClubId);
				};
			}

			if (cancelAuctionButton != null)
			{
				cancelAuctionButton.clicked += async () => await UpdateAuctionStatusAsync(TransferAuctionStatus.Cancelled);
			}

			if (approveAuctionButton != null)
			{
				approveAuctionButton.clicked += async () => await UpdateAuctionStatusAsync(TransferAuctionStatus.Approved);
			}

			if (rejectAuctionButton != null)
			{
				rejectAuctionButton.clicked += async () => await UpdateAuctionStatusAsync(TransferAuctionStatus.Cancelled);
			}

			if (placeBidButton != null)
			{
				placeBidButton.clicked += async () => await PlaceBidAsync();
			}

			if (contractEndDateButton != null)
			{
				contractEndDateButton.clicked += () =>
				{
					if (contractEndCalendar == null) return;
					_isCalendarOpened = !_isCalendarOpened;
					contractEndCalendar.style.display = _isCalendarOpened ? DisplayStyle.Flex : DisplayStyle.None;
				};
			}

			if (contractEndCalendar != null)
			{
				contractEndCalendar.RegisterValueChangedCallback(evt =>
				{
					if (!evt.newValue.HasValue) return;
					Label buttonLabel = contractEndDateButton?.Q<Label>();
					if (buttonLabel != null)
					{
						buttonLabel.text = evt.newValue.Value.ToString("dd.MM.yyyy");
					}
					contractEndCalendar.style.display = DisplayStyle.None;
					_isCalendarOpened = false;
				});
			}

			if (completeTransferButton != null)
			{
				completeTransferButton.clicked += async () => await CompleteTransferAsync();
			}

			if (bidsTabButton != null)
			{
				bidsTabButton.clicked += () =>
				{
					if (_auctionData == null) return;
					GoToPanel<AuctionBidsSubPanel, TransferAuctionDTO>(_auctionData);
				};
			}

			if (statusHistoryTabButton != null)
			{
				statusHistoryTabButton.clicked += () =>
				{
					if (_auctionData == null || !CanViewStatusHistory()) return;
					GoToPanel<AuctionStatusHistorySubPanel, TransferAuctionDTO>(_auctionData);
				};
			}
		}

		public override void InitializeEntity(int entityId)
		{
			ClearStateChildren();
			_auctionId = entityId;
			_ = LoadAuctionAsync(entityId, _loadVersion);
		}

		protected override void InitializeStateChildren() { }

		private async Task LoadAuctionAsync(int auctionId, int version)
		{
			string url = $"https://localhost:7185/goalasso-football/transfers/auctions/{auctionId}";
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

				_auctionData = JsonConvert.DeserializeObject<TransferAuctionDTO>(request.downloadHandler.text);
				UpdateUI();
			}
		}

		private void UpdateUI()
		{
			if (_auctionData == null) return;

			SetLabelText(playerNameLabel, _auctionData.PlayerName);
			SetLabelText(positionLabel, _auctionData.Position.GetEnumDescription());
			SetLabelText(sellerClubNameLabel, _auctionData.SellerClubName);
			SetLabelText(startingPriceLabel, $"Старт: {Utils.FormatMoney(_auctionData.StartingPrice)}");
			SetLabelText(currentHighestBidLabel, _auctionData.CurrentHighestBid.HasValue
				? $"Найвища ставка: {Utils.FormatMoney(_auctionData.CurrentHighestBid.Value)}"
				: "Найвища ставка: -");
			SetLabelText(createdAtLabel, $"Створено: {_auctionData.CreatedAt.ToLocalTime():dd.MM.yyyy HH:mm}");
			Utils.SetAuctionStatusBadge(statusLabel, _auctionData.Status);

			Utils.LoadImageAsync(playerPhotoImage, _auctionData.PlayerPhoto, DefaultImage);
			Utils.LoadImageAsync(sellerClubLogoImage, _auctionData.SellerClubLogo, DefaultImage);

			UpdateActionSections();
			UpdateTabsVisibility();

			if (!HasVisibleActiveSubPanel)
			{
				SelectDefaultAuctionSubPanel();
			}
			else
			{
				bidsSubPanel?.SetData(_auctionData);
				statusHistorySubPanel?.SetData(_auctionData);
			}
		}

		private bool CanViewStatusHistory()
		{
			if (_auctionData == null) return false;

			AccountType role = Utils.GetAccountType(PlayerPrefs.GetString("accessToken", string.Empty));
			if (role == AccountType.Admin) return true;

			int? coachClubId = role == AccountType.Coach ? Utils.CoachStaticDTO?.ClubId : null;
			if (!coachClubId.HasValue) return false;

			if (coachClubId.Value == _auctionData.SellerClubId) return true;

			TransferBidDTO highestBid = _auctionData.Bids != null && _auctionData.Bids.Count > 0
				? _auctionData.Bids[0]
				: null;

			bool isFinalizedWinner = highestBid != null
				&& (_auctionData.Status == TransferAuctionStatus.Approved || _auctionData.Status == TransferAuctionStatus.Completed)
				&& highestBid.BidderClubId == coachClubId.Value;

			return isFinalizedWinner;
		}

		private void UpdateTabsVisibility()
		{
			bool canViewHistory = CanViewStatusHistory();
			bidsTabButton?.Display(true);
			statusHistoryTabButton?.Display(canViewHistory);
			auctionTabsGap?.Display(canViewHistory);
		}

		private void SelectDefaultAuctionSubPanel()
		{
			if (_auctionData == null)
			{
				HideAllSubPanels();
				return;
			}

			bool hasBids = _auctionData.Bids != null && _auctionData.Bids.Count > 0;
			bool hasHistory = CanViewStatusHistory()
				&& _auctionData.StatusHistory != null
				&& _auctionData.StatusHistory.Count > 0;

			SelectDefaultSubPanel(
				allowEmptyVisibleFallback: true,
				(bidsTabButton, hasBids, () => GoToPanel<AuctionBidsSubPanel, TransferAuctionDTO>(_auctionData)),
				(statusHistoryTabButton, hasHistory, () => GoToPanel<AuctionStatusHistorySubPanel, TransferAuctionDTO>(_auctionData))
			);
		}

		private void UpdateActionSections()
		{
			AccountType role = Utils.GetAccountType(PlayerPrefs.GetString("accessToken", string.Empty));
			int? coachClubId = role == AccountType.Coach ? Utils.CoachStaticDTO?.ClubId : null;

			bool isAdmin = role == AccountType.Admin;
			bool isSellerCoach = coachClubId.HasValue && coachClubId.Value == _auctionData.SellerClubId;

			bool canCancel = (isSellerCoach && _auctionData.Status == TransferAuctionStatus.Active)
				|| (isAdmin && (_auctionData.Status == TransferAuctionStatus.Active || _auctionData.Status == TransferAuctionStatus.Approved));
			cancelAuctionButton.Display(canCancel);

			bool canApproveOrReject = isAdmin && _auctionData.Status == TransferAuctionStatus.PendingApproval;
			adminApprovalContainer.Display(canApproveOrReject);

			bool canBid = _auctionData.Status == TransferAuctionStatus.Active
				&& coachClubId.HasValue
				&& coachClubId.Value != _auctionData.SellerClubId;
			placeBidContainer.Display(canBid);
			if (canBid && bidAmountField != null)
			{
				int suggestedAmount = _auctionData.CurrentHighestBid.HasValue
					? _auctionData.CurrentHighestBid.Value + 1
					: _auctionData.StartingPrice;
				bidAmountField.SetValueWithoutNotify(suggestedAmount);
			}

			TransferBidDTO highestBid = _auctionData.Bids != null && _auctionData.Bids.Count > 0
				? _auctionData.Bids[0]
				: null;

			bool canCompleteTransfer = _auctionData.Status == TransferAuctionStatus.Approved
				&& coachClubId.HasValue
				&& highestBid != null
				&& highestBid.BidderClubId == coachClubId.Value;

			completeTransferContainer.Display(canCompleteTransfer);
			if (canCompleteTransfer)
			{
				InitializeDefaultContractDate();
			}
		}

		private void InitializeDefaultContractDate()
		{
			if (contractEndCalendar == null || contractEndCalendar.value.HasValue) return;

			DateTime defaultContract = DateTime.Today.AddYears(1);
			contractEndCalendar.value = defaultContract;
			contractEndCalendar.CurrentDate = defaultContract;

			Label buttonLabel = contractEndDateButton?.Q<Label>();
			if (buttonLabel != null)
			{
				buttonLabel.text = defaultContract.ToString("dd.MM.yyyy");
			}
		}

		private async Task UpdateAuctionStatusAsync(TransferAuctionStatus targetStatus)
		{
			if (_auctionData == null || _auctionId <= 0) return;

			SetStatusButtonsEnabled(false);
			try
			{
				string url = "https://localhost:7185/goalasso-football/transfers/auctions/update-status";
				string json = JsonConvert.SerializeObject(new TransferAuctionStatusUpdateDTO
				{
					TransferAuctionId = _auctionId,
					Status = targetStatus
				});

				using (UnityWebRequest request = UnityWebRequest.Put(url, json))
				{
					request.SetRequestHeader("Content-Type", "application/json");
					Utils.AttachBearerToken(request);

					var operation = request.SendWebRequest();
					while (!operation.isDone) await Task.Yield();

					if (request.result != UnityWebRequest.Result.Success)
					{
						pagesContainer?.ShowError(Utils.ExtractErrorMessage(request));
						return;
					}

					pagesContainer?.ShowSuccess(Utils.ExtractMessage(request.downloadHandler?.text, "Статус аукціону оновлено"));
					await LoadAuctionAsync(_auctionId, _loadVersion);
				}
			}
			finally
			{
				SetStatusButtonsEnabled(true);
			}
		}

		private async Task PlaceBidAsync()
		{
			if (_auctionData == null || _auctionId <= 0) return;

			int? coachClubId = Utils.CoachStaticDTO?.ClubId;
			if (!coachClubId.HasValue)
			{
				pagesContainer?.ShowError("Робити ставки може лише тренер клубу");
				return;
			}

			int amount = bidAmountField != null ? bidAmountField.value : 0;
			if (amount <= 0)
			{
				pagesContainer?.ShowError("Сума ставки має бути більшою за 0");
				return;
			}

			if (!_auctionData.CurrentHighestBid.HasValue && amount < _auctionData.StartingPrice)
			{
				pagesContainer?.ShowError($"Ставка не може бути меншою за стартову ціну ({Utils.FormatMoney(_auctionData.StartingPrice)})");
				return;
			}

			if (_auctionData.CurrentHighestBid.HasValue && amount <= _auctionData.CurrentHighestBid.Value)
			{
				pagesContainer?.ShowError($"Ставка повинна бути більшою за поточну максимальну ({Utils.FormatMoney(_auctionData.CurrentHighestBid.Value)})");
				return;
			}

			placeBidButton?.SetEnabled(false);
			try
			{
				string url = "https://localhost:7185/goalasso-football/transfers/bids";
				string json = JsonConvert.SerializeObject(new TransferBidCreateDTO
				{
					TransferAuctionId = _auctionId,
					BidderClubId = coachClubId.Value,
					Amount = amount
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

					pagesContainer?.ShowSuccess(Utils.ExtractMessage(request.downloadHandler?.text, "Ставку успішно прийнято"));
					await LoadAuctionAsync(_auctionId, _loadVersion);
				}
			}
			finally
			{
				placeBidButton?.SetEnabled(true);
			}
		}

		private async Task CompleteTransferAsync()
		{
			if (_auctionData == null || _auctionId <= 0) return;

			TransferBidDTO winningBid = _auctionData.Bids != null && _auctionData.Bids.Count > 0
				? _auctionData.Bids[0]
				: null;

			if (winningBid == null)
			{
				pagesContainer?.ShowError("На цей аукціон немає жодної ставки");
				return;
			}

			if (contractEndCalendar == null || !contractEndCalendar.value.HasValue || contractEndCalendar.value.Value.Date <= DateTime.Today)
			{
				pagesContainer?.ShowError("Дата завершення контракту має бути у майбутньому");
				return;
			}

			int? newCost = newCostField != null && newCostField.value > 0
				? newCostField.value
				: (int?)null;

			completeTransferButton?.SetEnabled(false);
			try
			{
				string url = "https://localhost:7185/goalasso-football/transfers/auctions/complete";
				string json = JsonConvert.SerializeObject(new CompleteTransferDTO
				{
					TransferAuctionId = _auctionId,
					WinningBidId = winningBid.TransferBidId,
					ContractEndDate = contractEndCalendar.value.Value.ToString("yyyy-MM-dd"),
					NewCost = newCost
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

					pagesContainer?.ShowSuccess(Utils.ExtractMessage(request.downloadHandler?.text, "Контракт підписано, трансфер успішно завершено"));
					await LoadAuctionAsync(_auctionId, _loadVersion);
				}
			}
			finally
			{
				completeTransferButton?.SetEnabled(true);
			}
		}

		private void SetStatusButtonsEnabled(bool enabled)
		{
			cancelAuctionButton?.SetEnabled(enabled);
			approveAuctionButton?.SetEnabled(enabled);
			rejectAuctionButton?.SetEnabled(enabled);
		}

		private static void SetLabelText(Label label, string text)
		{
			if (label != null)
			{
				label.text = text;
			}
		}

		protected override void ClearStateChildren()
		{
			_loadVersion++;
			_auctionId = 0;
			_auctionData = null;
			_isCalendarOpened = false;

			if (playerPhotoImage != null)
			{
				playerPhotoImage.userData = null;
				playerPhotoImage.image = DefaultImage;
			}
			if (sellerClubLogoImage != null)
			{
				sellerClubLogoImage.userData = null;
				sellerClubLogoImage.image = DefaultImage;
			}

			SetLabelText(playerNameLabel, string.Empty);
			SetLabelText(positionLabel, string.Empty);
			SetLabelText(sellerClubNameLabel, string.Empty);
			SetLabelText(startingPriceLabel, string.Empty);
			SetLabelText(currentHighestBidLabel, string.Empty);
			SetLabelText(createdAtLabel, string.Empty);

			if (statusLabel != null)
			{
				statusLabel.text = string.Empty;
			}

			cancelAuctionButton.Display(false);
			adminApprovalContainer.Display(false);
			placeBidContainer.Display(false);
			completeTransferContainer.Display(false);

			bidAmountField?.SetValueWithoutNotify(0);
			newCostField?.SetValueWithoutNotify(0);

			if (contractEndCalendar != null)
			{
				contractEndCalendar.value = null;
				contractEndCalendar.style.display = DisplayStyle.None;
			}

			Label dateButtonLabel = contractEndDateButton?.Q<Label>();
			if (dateButtonLabel != null)
			{
				dateButtonLabel.text = "Оберіть дату";
			}

			bidsTabButton?.Display(false);
			statusHistoryTabButton?.Display(false);
			auctionTabsGap?.Display(false);

			HideAllSubPanels();
			bidsSubPanel?.ClearState();
			statusHistorySubPanel?.ClearState();

			SetStatusButtonsEnabled(true);
			placeBidButton?.SetEnabled(true);
			completeTransferButton?.SetEnabled(true);
		}
	}
}
