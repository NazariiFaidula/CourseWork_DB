using DTO;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class ClubTeamSubPanel : SubPanel<ClubDTO>
	{
		[UxmlAttribute] public VisualTreeAsset ClubPlayerContainer { get; set; }

		protected override void InitializeOnce()
		{
		}

		public override void SetData(ClubDTO data)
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
