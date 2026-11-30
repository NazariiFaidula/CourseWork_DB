using UnityEngine;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class TransferWindowsPanel : Panel
	{
		[UxmlAttribute] public VisualTreeAsset AuctionContainer { get; set; }
		[UxmlAttribute] public Texture2D DefaultImage { get; set; }

		protected override void InitializeOnce()
		{
			base.InitializeOnce();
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
