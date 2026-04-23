using UnityEngine;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class MainPage : Page
	{
		private PanelsContainer panelsContainer;

		protected override void InitializeOnce()
		{
			base.InitializeOnce();

			panelsContainer = this.Q<PanelsContainer>();
		}

		protected override void InitializeStateChildren()
		{
			panelsContainer.InitializeState();
		}

		public override void ClearState()
		{

		}
	}
}