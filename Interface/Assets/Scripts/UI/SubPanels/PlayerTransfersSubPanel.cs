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
	public partial class PlayerTransfersSubPanel : SubPanel<int>
	{
		private PagesContainer pagesContainer;
		private VisualElement transfersTableHeader;
		private ScrollView transfersScrollView;
		private Label emptyTransfersLabel;

		private int _loadVersion;

		[UxmlAttribute] public VisualTreeAsset TransferHistoryContainer { get; set; }

		protected override void InitializeOnce()
		{
			TabButton = this.parent?.Q<Button>("TransfersTabButton");

			pagesContainer = this.panel?.visualTree.Q<PagesContainer>();
			transfersTableHeader = this.Q<VisualElement>("TransfersTableHeader");
			transfersScrollView = this.Q<ScrollView>("TransfersScrollView");
			emptyTransfersLabel = this.Q<Label>("EmptyTransfersLabel");
		}

		public override void SetData(int playerId)
		{
			ClearStateChildren();

			if (transfersScrollView == null || playerId <= 0)
			{
				SetEmptyState(true);
				return;
			}

			_ = LoadTransferHistoryAsync(playerId, _loadVersion);
		}

		private async Task LoadTransferHistoryAsync(int playerId, int version)
		{
			string url = $"https://localhost:7185/goalasso-football/transfers/history/player/{playerId}";
			using (UnityWebRequest request = UnityWebRequest.Get(url))
			{
				Utils.AttachBearerToken(request);

				var operation = request.SendWebRequest();
				while (!operation.isDone) await Task.Yield();

				if (version != _loadVersion) return;

				if (request.result != UnityWebRequest.Result.Success)
				{
					SetEmptyState(true);
					if (this.resolvedStyle.display == DisplayStyle.Flex)
					{
						pagesContainer?.ShowError(Utils.ExtractErrorMessage(request));
					}
					return;
				}

				List<TransferHistoryDTO> history = JsonConvert.DeserializeObject<List<TransferHistoryDTO>>(request.downloadHandler.text);
				RenderHistory(history);
			}
		}

		private void RenderHistory(List<TransferHistoryDTO> history)
		{
			transfersScrollView?.Clear();

			bool hasItems = history != null && history.Count > 0;
			SetEmptyState(!hasItems);

			if (!hasItems || transfersScrollView == null)
			{
				return;
			}

			foreach (TransferHistoryDTO item in history)
			{
				VisualElement row = CreateHistoryRowElement();

				Label dateLabel = row.Q<Label>("ContractSignedAtLabel");
				if (dateLabel != null)
				{
					dateLabel.text = item.ContractSignedAt.ToLocalTime().ToString("dd.MM.yyyy");
				}

				Label fromClubLabel = row.Q<Label>("FromClubLabel");
				if (fromClubLabel != null)
				{
					fromClubLabel.text = !item.FromClubId.HasValue
						? "Вільний агент"
						: string.IsNullOrWhiteSpace(item.FromClubName)
							? "–"
							: item.FromClubName;
				}

				Label toClubLabel = row.Q<Label>("ToClubLabel");
				if (toClubLabel != null)
				{
					toClubLabel.text = !item.ToClubId.HasValue
						? "Вільний агент"
						: string.IsNullOrWhiteSpace(item.ToClubName)
							? "–"
							: item.ToClubName;
				}

				Label feeLabel = row.Q<Label>("TransferFeeLabel");
				if (feeLabel != null)
				{
					feeLabel.text = !item.ToClubId.HasValue
						? "–"
						: item.TransferFee > 0
							? Utils.FormatMoney(item.TransferFee)
							: "Безкоштовно";
				}

				Label typeLabel = row.Q<Label>("TransferTypeLabel");
				if (typeLabel != null)
				{
					typeLabel.text = item.TransferAuctionId.HasValue
						? "Аукціон"
						: !item.ToClubId.HasValue
							? "Розірвання контракту"
							: "Вільний трансфер";
				}

				transfersScrollView.Add(row);
			}
		}

		private VisualElement CreateHistoryRowElement()
		{
			if (TransferHistoryContainer != null)
			{
				return TransferHistoryContainer.CloneTree();
			}

			VisualElement row = new VisualElement
			{
				name = "TransferHistoryContainer"
			};
			row.AddToClassList("table-row");
			row.style.flexDirection = FlexDirection.Row;
			row.style.alignItems = Align.Center;

			row.Add(CreateCellLabel("ContractSignedAtLabel", "grey", 1.5f, TextAnchor.MiddleLeft));
			row.Add(CreateHorizontalGap(10));
			row.Add(CreateCellLabel("FromClubLabel", "white", 2.5f, TextAnchor.MiddleLeft, ellipsis: true));
			row.Add(CreateHorizontalGap(10));
			row.Add(CreateCellLabel("ToClubLabel", "white", 2.5f, TextAnchor.MiddleLeft, ellipsis: true));
			row.Add(CreateHorizontalGap(10));
			Label feeLabel = CreateCellLabel("TransferFeeLabel", "yellow", 1.8f, TextAnchor.MiddleCenter);
			feeLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
			row.Add(feeLabel);
			row.Add(CreateHorizontalGap(10));
			row.Add(CreateCellLabel("TransferTypeLabel", "grey", 1.5f, TextAnchor.MiddleRight));

			return row;
		}

		private static Label CreateCellLabel(string name, string colorClass, float flexGrow, TextAnchor alignment, bool ellipsis = false)
		{
			Label label = new Label { name = name };
			label.AddToClassList(colorClass);
			label.style.flexGrow = flexGrow;
			label.style.flexShrink = 1;
			label.style.flexBasis = 0;
			label.style.fontSize = 21;
			label.style.unityTextAlign = alignment;
			label.style.marginTop = 0;
			label.style.marginBottom = 0;
			label.style.paddingTop = 0;
			label.style.paddingBottom = 0;
			if (ellipsis)
			{
				label.style.textOverflow = TextOverflow.Ellipsis;
				label.style.overflow = Overflow.Hidden;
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

		private void SetEmptyState(bool isEmpty)
		{
			if (emptyTransfersLabel != null)
			{
				emptyTransfersLabel.style.display = isEmpty ? DisplayStyle.Flex : DisplayStyle.None;
			}

			if (transfersTableHeader != null)
			{
				transfersTableHeader.style.display = isEmpty ? DisplayStyle.None : DisplayStyle.Flex;
			}

			if (transfersScrollView != null)
			{
				transfersScrollView.style.display = isEmpty ? DisplayStyle.None : DisplayStyle.Flex;
			}
		}

		protected override void InitializeStateChildren() { }

		protected override void ClearStateChildren()
		{
			_loadVersion++;
			transfersScrollView?.Clear();

			if (emptyTransfersLabel != null)
			{
				emptyTransfersLabel.style.display = DisplayStyle.None;
			}

			if (transfersTableHeader != null)
			{
				transfersTableHeader.style.display = DisplayStyle.Flex;
			}
		}
	}
}
