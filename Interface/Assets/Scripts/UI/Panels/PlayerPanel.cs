using UnityEngine;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class PlayerPanel : Panel
	{
		protected override void InitializeOnce()
		{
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