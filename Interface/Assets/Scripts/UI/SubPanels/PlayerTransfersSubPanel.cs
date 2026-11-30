using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class PlayerTransfersSubPanel : SubPanel<int>
	{
		[UxmlAttribute] public VisualTreeAsset TransferHistoryContainer { get; set; }

		protected override void InitializeOnce()
		{
		}

		public override void SetData(int data)
		{
		}

		protected override void InitializeStateChildren()
		{
		}

		public override void ClearState()
		{
		}
	}
}
