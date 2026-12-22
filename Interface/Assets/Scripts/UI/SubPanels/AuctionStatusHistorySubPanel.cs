using DTO;
using UnityEngine;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class AuctionStatusHistorySubPanel : SubPanel<TransferAuctionDTO>
	{
		private VisualElement statusHistoryListContainer;
		private Label emptyStatusHistoryLabel;

		protected override void InitializeOnce()
		{
			statusHistoryListContainer = this.Q<VisualElement>("StatusHistoryListContainer");
			emptyStatusHistoryLabel = this.Q<Label>("EmptyStatusHistoryLabel");

			AssignTabButton("AuctionStatusHistoryTabButton");
		}

		public override void SetData(TransferAuctionDTO data)
		{
			statusHistoryListContainer?.Clear();

			bool hasHistory = data?.StatusHistory != null && data.StatusHistory.Count > 0;
			if (emptyStatusHistoryLabel != null)
			{
				emptyStatusHistoryLabel.style.display = hasHistory ? DisplayStyle.None : DisplayStyle.Flex;
			}
			if (statusHistoryListContainer != null)
			{
				statusHistoryListContainer.style.display = hasHistory ? DisplayStyle.Flex : DisplayStyle.None;
			}

			if (!hasHistory || statusHistoryListContainer == null)
			{
				return;
			}

			foreach (TransferAuctionStatusHistoryDTO entry in data.StatusHistory)
			{
				VisualElement row = new VisualElement();
				row.AddToClassList("table-row");
				row.style.flexDirection = FlexDirection.Row;
				row.style.alignItems = Align.Center;
				row.style.justifyContent = Justify.FlexStart;
				row.style.paddingTop = 10;
				row.style.paddingBottom = 10;

				Label badge = new Label();
				badge.AddToClassList("status-badge");
				badge.style.marginTop = 0;
				badge.style.marginBottom = 0;
				badge.style.marginLeft = 0;
				badge.style.marginRight = 16;
				Utils.SetAuctionStatusBadge(badge, entry.Status);

				Label timeLabel = new Label(entry.ChangedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm"));
				timeLabel.AddToClassList("grey");
				timeLabel.style.fontSize = 20;
				timeLabel.style.marginTop = 0;
				timeLabel.style.marginBottom = 0;
				timeLabel.style.paddingTop = 0;
				timeLabel.style.paddingBottom = 0;
				timeLabel.style.unityTextAlign = TextAnchor.MiddleLeft;

				row.Add(badge);
				row.Add(timeLabel);
				statusHistoryListContainer.Add(row);
			}
		}

		protected override void ClearStateChildren()
		{
			statusHistoryListContainer?.Clear();
			if (emptyStatusHistoryLabel != null)
			{
				emptyStatusHistoryLabel.style.display = DisplayStyle.None;
			}
		}

		protected override void InitializeStateChildren() { }
	}
}
