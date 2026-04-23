using UnityEngine;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class CreateClubPanel : Panel
	{
		protected override void InitializeOnce()
		{
			AssignTabButton("ClubTabButton");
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