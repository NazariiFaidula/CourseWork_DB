using UnityEngine;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class MainPage : Page
	{
		private PanelsContainer panelsContainer;
		private NavPanel navPanel;

		protected override void InitializeOnce()
		{
			panelsContainer = this.Q<PanelsContainer>();
			navPanel = this.Q<NavPanel>();
		}

		protected override void InitializeStateChildren()
		{
			navPanel.InitializeStateChildrenPublic();
			panelsContainer.InitializeState();
		}

		protected override void ClearStateChildren()
		{

		}
	}
}