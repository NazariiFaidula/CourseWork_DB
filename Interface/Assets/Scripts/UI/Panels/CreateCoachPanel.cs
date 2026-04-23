using UnityEngine;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class CreateCoachPanel : Panel
	{
		protected override void InitializeOnce()
		{
			AssignTabButton("CoachTabButton");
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