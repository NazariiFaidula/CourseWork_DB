using UnityEngine;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class PanelsContainer : Page
	{
		protected override void InitializeOnce()
		{
			base.InitializeOnce();
		}

		protected override void InitializeStateChildren()
		{
			GoToPanel<MainPanel>();
		}

		public override void ClearState()
		{

		}
	}
}