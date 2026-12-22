using UnityEngine;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class PanelsContainer : Page
	{
		protected override void InitializeOnce()
		{
			base.InitializeOnce();
		}

		protected override void InitializeStateChildren()
		{
			GoToPanel<MainPanel>(resetBreadcrumbs: true);
		}

		protected override void ClearStateChildren()
		{

		}

		public void GoBackAfterDelete<TEntityPanel>(int entityId, bool wasDeleted) where TEntityPanel : EntityPanel
		{
			if (!wasDeleted)
			{
				GoBack(true);
				return;
			}

			if (!GoBackSkippingEntity<TEntityPanel>(entityId, true))
			{
				GoToPanel<MainPanel>(resetBreadcrumbs: true);
			}
		}
	}
}