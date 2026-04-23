using UnityEngine;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class MainPanel : Panel
	{
		private MainPage mainPage;

		protected override void InitializeOnce()
		{
			mainPage = this.panel.visualTree.Q<MainPage>("MainPage");

			AssignTabButton("HomeTabButton");

			InitializeEvents();
		}

		protected override void InitializeStateChildren()
		{
			
		}

		public override void ClearState()
		{
			InitializeState();
		}

		protected override void InitializeEvents()
		{
			
		}
	}
}