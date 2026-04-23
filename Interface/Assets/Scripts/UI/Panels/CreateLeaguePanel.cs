using UnityEngine;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class CreateLeaguePanel : Panel
	{
		protected override void InitializeOnce()
		{
			AssignTabButton("LeagueTabButton");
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