using UnityEngine;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class CreatePlayerPanel : Panel
	{
		protected override void InitializeOnce()
		{
			AssignTabButton("PlayerTabButton");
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