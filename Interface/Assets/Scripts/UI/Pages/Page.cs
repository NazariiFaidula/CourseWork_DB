using System.Collections.Generic;
using System.Linq;

namespace UIElements
{
	public abstract class Page : MyVisualElement
	{
		protected List<Panel> panels { get; private set; }
		protected Panel currentPanel { get; private set; }

		protected override void InitializeOnce()
		{
			panels = this.Children().OfType<Panel>().ToList();
		}

		public void GoToPanel<T>() where T : Panel
		{
			if (panels == null || currentPanel is T)
			{
				return;
			}

			foreach (Panel panel in panels)
			{
				if (panel is T)
				{
					panel.Display(true);
					currentPanel = panel;
				}
				else
				{
					panel.Display(false);
				}
			}
		}
	}
}
