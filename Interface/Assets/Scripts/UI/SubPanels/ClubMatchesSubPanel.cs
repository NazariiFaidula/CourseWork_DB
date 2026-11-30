using DTO;
using UnityEngine;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class ClubMatchesSubPanel : SubPanel<ClubDTO>
	{
		[UxmlAttribute] public VisualTreeAsset MatchContainer { get; set; }
		[UxmlAttribute] public Texture2D DefaultImage { get; set; }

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
