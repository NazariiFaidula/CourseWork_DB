using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace UIElements
{
	public abstract class Page : MyVisualElement
	{
		private List<Panel> panels;
		private Panel currentPanel;

		private int? currentEntityId;

		private static Stack<(Panel panel, int? entityId, string searchQuery)> breadcrumbs = new Stack<(Panel panel, int? entityId, string searchQuery)>();

		protected override void InitializeOnce()
		{
			panels = this.Children().OfType<Panel>().ToList();

			foreach (Panel panel in panels)
			{
				panel.Display(false);
			}
		}

		public void GoToPanel<T>(int? entityId = null, bool isSearchPanel = false, bool clearState = true) where T : Panel
		{
			if (panels == null || (currentPanel is T && !isSearchPanel))
			{
				return;
			}

			foreach (Panel panel in panels)
			{
				if (panel is T)
				{
					if (isSearchPanel)
					{
						breadcrumbs.Push((panel, null, this.panel.visualTree.Q<TextField>("SearchField").text));
					}

					panel.Display(true, isSearchPanel, clearState: clearState);
					if(entityId != null && panel is EntityPanel entityPanel)
					{
						entityPanel.InitializeEntity(entityId.Value);
						breadcrumbs.Push((entityPanel, entityId, null));
					}
					else
					{
						if (!isSearchPanel)
						{
							breadcrumbs.Push((panel, null, null));
						}
					}
					currentPanel = panel;
				}
				else
				{
					panel.Display(false, clearState: clearState);
				}
			}
		}

		public void GoBack(bool clearState = true)
		{
			breadcrumbs.Pop();
			(Panel panel, int? entityId, string searchQuery) currentPage = breadcrumbs.Peek();

			Debug.Log(currentPage.panel);
			if (panels == null || currentPanel == currentPage.panel)
			{
				return;
			}

			foreach (Panel panel in panels)
			{
				if (panel == currentPage.panel)
				{
					if(!string.IsNullOrEmpty(currentPage.searchQuery))
					{
						this.panel.visualTree.Q<TextField>("SearchField").value = currentPage.searchQuery;
					}

					panel.Display(true, clearState: clearState);
					if (currentPage.entityId != null && panel is EntityPanel entityPanel)
					{
						entityPanel.InitializeEntity(currentPage.entityId.Value);
					}
					currentPanel = panel;
				}
				else
				{
					panel.Display(false, clearState: clearState);
				}
			}
		}

		public void ClearBreadcrumbs()
		{
			breadcrumbs.Clear();
		}
	}
}
