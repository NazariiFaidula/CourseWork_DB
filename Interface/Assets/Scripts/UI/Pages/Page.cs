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
		private bool currentFromNavTab;

		private static Stack<(Panel panel, int? entityId, string searchQuery, bool fromNavTab)> breadcrumbs = new Stack<(Panel panel, int? entityId, string searchQuery, bool fromNavTab)>();

		protected override void InitializeOnce()
		{
			panels = this.Children().OfType<Panel>().ToList();

			foreach (Panel panel in panels)
			{
				panel.Display(false);
			}
		}

		public void GoToPanel<T>(int? entityId = null, bool isSearchPanel = false, bool clearState = true, bool fromNavTab = false, bool resetBreadcrumbs = false) where T : Panel
		{
			bool isDifferentEntity = entityId.HasValue && currentPanel is EntityPanel && currentEntityId != entityId;
			bool isDifferentNavTab = currentPanel is T && !isSearchPanel && !isDifferentEntity && currentFromNavTab != fromNavTab;

			if (panels == null || (currentPanel is T && !isSearchPanel && !isDifferentEntity && !isDifferentNavTab))
			{
				if (currentPanel != null && (resetBreadcrumbs || breadcrumbs.Count == 0))
				{
					breadcrumbs.Clear();
					breadcrumbs.Push((currentPanel, currentEntityId, null, currentFromNavTab));
				}
				return;
			}

			if (isDifferentNavTab)
			{
				currentFromNavTab = fromNavTab;
				if (breadcrumbs.Count > 0)
				{
					var top = breadcrumbs.Pop();
					breadcrumbs.Push((top.panel, top.entityId, top.searchQuery, fromNavTab));
				}
				currentPanel.SetNavTabHighlight(fromNavTab);
				return;
			}

			if (resetBreadcrumbs)
			{
				breadcrumbs.Clear();
			}

			foreach (Panel panel in panels)
			{
				if (panel is T)
				{
					if (isSearchPanel)
					{
						breadcrumbs.Push((panel, null, this.panel.visualTree.Q<TextField>("SearchField")?.text, fromNavTab));
					}

					panel.Display(true, isSearchPanel, clearState: clearState);
					panel.SetNavTabHighlight(fromNavTab);
					if(entityId != null && panel is EntityPanel entityPanel)
					{
						entityPanel.InitializeEntity(entityId.Value);
						breadcrumbs.Push((entityPanel, entityId, null, fromNavTab));
					}
					else
					{
						if (!isSearchPanel)
						{
							breadcrumbs.Push((panel, null, null, fromNavTab));
						}
					}
					currentPanel = panel;
					currentEntityId = entityId;
					currentFromNavTab = fromNavTab;
				}
				else
				{
					panel.Display(false, clearState: clearState);
					panel.SetNavTabHighlight(false);
				}
			}
		}

		public void GoBack(bool clearState = true)
		{
			if (breadcrumbs.Count <= 1)
			{
				return;
			}

			breadcrumbs.Pop();
			NavigateToBreadcrumb(breadcrumbs.Peek(), clearState);
		}

		public bool GoBackSkippingEntity<TEntityPanel>(int entityId, bool clearState = true) where TEntityPanel : EntityPanel
		{
			Panel removedPanel = currentPanel;
			if (breadcrumbs.Count > 0)
			{
				removedPanel ??= breadcrumbs.Peek().panel;
				breadcrumbs.Pop();
			}

			var remaining = new List<(Panel panel, int? entityId, string searchQuery, bool fromNavTab)>();
			while (breadcrumbs.Count > 0)
			{
				var entry = breadcrumbs.Pop();
				bool isDeletedEntityPage = entry.entityId == entityId &&
					(entry.panel is TEntityPanel || (removedPanel != null && entry.panel == removedPanel));
				if (isDeletedEntityPage)
				{
					continue;
				}

				if (remaining.Count > 0)
				{
					var prev = remaining[remaining.Count - 1];
					if (prev.panel == entry.panel && prev.entityId == entry.entityId && prev.searchQuery == entry.searchQuery)
					{
						continue;
					}
				}

				remaining.Add(entry);
			}

			for (int i = remaining.Count - 1; i >= 0; i--)
			{
				breadcrumbs.Push(remaining[i]);
			}

			if (breadcrumbs.Count == 0)
			{
				if (panels != null)
				{
					foreach (Panel panel in panels)
					{
						panel.Display(false, clearState: clearState);
						panel.SetNavTabHighlight(false);
					}
				}
				currentPanel = null;
				currentEntityId = null;
				currentFromNavTab = false;
				return false;
			}

			NavigateToBreadcrumb(breadcrumbs.Peek(), clearState);
			return true;
		}

		private void NavigateToBreadcrumb((Panel panel, int? entityId, string searchQuery, bool fromNavTab) currentPage, bool clearState)
		{
			bool isDifferentEntity = currentPage.entityId.HasValue && currentPanel is EntityPanel && currentEntityId != currentPage.entityId;
			bool isDifferentNavTab = currentPanel == currentPage.panel && !isDifferentEntity && currentFromNavTab != currentPage.fromNavTab;
			if (panels == null || (currentPanel == currentPage.panel && !isDifferentEntity && !isDifferentNavTab))
			{
				return;
			}

			foreach (Panel panel in panels)
			{
				if (panel == currentPage.panel)
				{
					if (!string.IsNullOrEmpty(currentPage.searchQuery))
					{
						var searchField = this.panel.visualTree.Q<TextField>("SearchField");
						if (searchField != null)
						{
							searchField.value = currentPage.searchQuery;
						}
					}

					panel.Display(true, clearState: clearState);
					panel.SetNavTabHighlight(currentPage.fromNavTab);
					if (currentPage.entityId != null && panel is EntityPanel entityPanel)
					{
						entityPanel.InitializeEntity(currentPage.entityId.Value);
					}
					currentPanel = panel;
					currentEntityId = currentPage.entityId;
					currentFromNavTab = currentPage.fromNavTab;
				}
				else
				{
					panel.Display(false, clearState: clearState);
					panel.SetNavTabHighlight(false);
				}
			}
		}

		public void ClearBreadcrumbs()
		{
			breadcrumbs.Clear();
		}
	}
}
