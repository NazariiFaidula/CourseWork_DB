using UnityEngine;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class TransferAuctionPanel : EntityPanel
	{
		[UxmlAttribute] public VisualTreeAsset BidContainer { get; set; }
		[UxmlAttribute] public Texture2D DefaultImage { get; set; }

		protected override void InitializeOnce()
		{
			base.InitializeOnce();
		}

		public override void InitializeEntity(int entityId)
		{
		}

		protected override void InitializeStateChildren()
		{
		}

		public override void ClearState()
		{
		}

		protected override void InitializeEvents()
		{
		}
	}
}
