using DTO;
using UnityEngine;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class AuctionBidsSubPanel : SubPanel<TransferAuctionDTO>
	{
		private PanelsContainer panelsContainer;
		private VisualElement bidsTableHeader;
		private VisualElement bidsListContainer;
		private Label emptyBidsLabel;

		[UxmlAttribute] public VisualTreeAsset BidContainer { get; set; }
		[UxmlAttribute] public Texture2D DefaultImage { get; set; }

		protected override void InitializeOnce()
		{
			panelsContainer = this.panel?.visualTree.Q<PanelsContainer>();
			bidsTableHeader = this.Q<VisualElement>("BidsTableHeader");
			bidsListContainer = this.Q<VisualElement>("BidsListContainer");
			emptyBidsLabel = this.Q<Label>("EmptyBidsLabel");

			AssignTabButton("AuctionBidsTabButton");
		}

		public override void SetData(TransferAuctionDTO data)
		{
			bidsListContainer?.Clear();

			bool hasBids = data?.Bids != null && data.Bids.Count > 0;
			if (emptyBidsLabel != null)
			{
				emptyBidsLabel.style.display = hasBids ? DisplayStyle.None : DisplayStyle.Flex;
			}
			if (bidsTableHeader != null)
			{
				bidsTableHeader.style.display = hasBids ? DisplayStyle.Flex : DisplayStyle.None;
			}
			if (bidsListContainer != null)
			{
				bidsListContainer.style.display = hasBids ? DisplayStyle.Flex : DisplayStyle.None;
			}

			if (!hasBids || bidsListContainer == null)
			{
				return;
			}

			bool isFinalizedBadge = data.Status == TransferAuctionStatus.Approved
				|| data.Status == TransferAuctionStatus.Completed;

			for (int i = 0; i < data.Bids.Count; i++)
			{
				TransferBidDTO bid = data.Bids[i];
				VisualElement row = CreateBidRowElement();

				Label clubNameLabel = row.Q<Label>("BidderClubNameLabel");
				if (clubNameLabel != null) clubNameLabel.text = bid.BidderClubName;

				Label amountLabel = row.Q<Label>("BidAmountLabel");
				if (amountLabel != null) amountLabel.text = Utils.FormatMoney(bid.Amount);

				Label createdLabel = row.Q<Label>("BidCreatedAtLabel");
				if (createdLabel != null) createdLabel.text = bid.CreatedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm");

				Utils.LoadImageAsync(row.Q<Image>("BidderClubLogoImage"), bid.BidderClubLogo, DefaultImage);

				int bidderClubId = bid.BidderClubId;
				Button bidderClubButton = row.Q<Button>("BidderClubButton");
				if (bidderClubButton != null)
				{
					bidderClubButton.clicked += () =>
					{
						if (bidderClubId > 0)
						{
							panelsContainer?.GoToPanel<ClubPanel>(bidderClubId);
						}
					};
				}

				Label badgeLabel = row.Q<Label>("HighestBidBadgeLabel");
				if (badgeLabel != null)
				{
					badgeLabel.style.display = i == 0 ? DisplayStyle.Flex : DisplayStyle.None;
					badgeLabel.text = isFinalizedBadge ? "Переможна" : "Лідирує";
				}

				bidsListContainer.Add(row);
			}
		}

		private VisualElement CreateBidRowElement()
		{
			if (BidContainer != null)
			{
				return BidContainer.CloneTree();
			}

			VisualElement row = new VisualElement { name = "TransferBidContainer" };
			row.AddToClassList("table-row");
			row.style.flexDirection = FlexDirection.Row;
			row.style.alignItems = Align.Center;

			Button clubCell = new Button { name = "BidderClubButton" };
			clubCell.style.flexDirection = FlexDirection.Row;
			clubCell.style.alignItems = Align.Center;
			clubCell.style.justifyContent = Justify.FlexStart;
			clubCell.style.flexGrow = 3;
			clubCell.style.flexShrink = 1;
			clubCell.style.flexBasis = 0;
			clubCell.style.overflow = Overflow.Hidden;
			clubCell.style.backgroundColor = Color.clear;
			clubCell.style.borderTopWidth = 0;
			clubCell.style.borderBottomWidth = 0;
			clubCell.style.borderLeftWidth = 0;
			clubCell.style.borderRightWidth = 0;
			clubCell.style.paddingTop = 0;
			clubCell.style.paddingBottom = 0;
			clubCell.style.paddingLeft = 0;
			clubCell.style.paddingRight = 0;
			clubCell.style.marginTop = 0;
			clubCell.style.marginBottom = 0;
			clubCell.style.marginLeft = 0;
			clubCell.style.marginRight = 0;

			Image logo = new Image { name = "BidderClubLogoImage", scaleMode = ScaleMode.ScaleToFit, image = DefaultImage };
			logo.style.width = 40;
			logo.style.height = 40;
			logo.style.flexShrink = 0;
			clubCell.Add(logo);
			clubCell.Add(CreateHorizontalGap(12));

			Label clubNameLabel = CreateBidCellLabel("BidderClubNameLabel", "white", 1, TextAnchor.MiddleLeft, ellipsis: true);
			clubNameLabel.style.flexBasis = StyleKeyword.Auto;
			clubCell.Add(clubNameLabel);

			row.Add(clubCell);
			row.Add(CreateHorizontalGap(10));

			Label amountLabel = CreateBidCellLabel("BidAmountLabel", "yellow", 2, TextAnchor.MiddleCenter);
			amountLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
			row.Add(amountLabel);
			row.Add(CreateHorizontalGap(10));

			Label dateLabel = CreateBidCellLabel("BidCreatedAtLabel", "grey", 2, TextAnchor.MiddleCenter);
			dateLabel.style.fontSize = 21;
			row.Add(dateLabel);
			row.Add(CreateHorizontalGap(10));

			VisualElement badgeCell = new VisualElement();
			badgeCell.style.flexGrow = 1.5f;
			badgeCell.style.flexShrink = 1;
			badgeCell.style.flexBasis = 0;
			badgeCell.style.alignItems = Align.Center;
			badgeCell.style.justifyContent = Justify.Center;

			Label badgeLabel = new Label("Лідирує") { name = "HighestBidBadgeLabel" };
			badgeLabel.AddToClassList("status-badge");
			badgeLabel.AddToClassList("status-active");
			badgeLabel.style.display = DisplayStyle.None;
			badgeLabel.style.fontSize = 19;
			badgeLabel.style.marginTop = 0;
			badgeLabel.style.marginBottom = 0;
			badgeCell.Add(badgeLabel);

			row.Add(badgeCell);
			return row;
		}

		private static Label CreateBidCellLabel(string name, string colorClass, float flexGrow, TextAnchor alignment, bool ellipsis = false)
		{
			Label label = new Label { name = name };
			label.AddToClassList(colorClass);
			label.style.flexGrow = flexGrow;
			label.style.flexShrink = 1;
			label.style.flexBasis = 0;
			label.style.fontSize = 22;
			label.style.unityTextAlign = alignment;
			label.style.marginTop = 0;
			label.style.marginBottom = 0;
			label.style.paddingTop = 0;
			label.style.paddingBottom = 0;
			if (ellipsis)
			{
				label.style.textOverflow = TextOverflow.Ellipsis;
				label.style.overflow = Overflow.Hidden;
				label.style.whiteSpace = WhiteSpace.NoWrap;
			}
			return label;
		}

		private static VisualElement CreateHorizontalGap(int width)
		{
			VisualElement gap = new VisualElement { name = "Gap" };
			gap.style.width = width;
			gap.style.flexShrink = 0;
			return gap;
		}

		protected override void ClearStateChildren()
		{
			if (bidsTableHeader != null)
			{
				bidsTableHeader.style.display = DisplayStyle.Flex;
			}
			bidsListContainer?.Clear();
			if (emptyBidsLabel != null)
			{
				emptyBidsLabel.style.display = DisplayStyle.None;
			}
		}

		protected override void InitializeStateChildren() { }
	}
}
