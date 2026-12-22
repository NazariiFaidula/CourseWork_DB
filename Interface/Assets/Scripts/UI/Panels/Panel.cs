using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace UIElements
{
	public abstract class Panel : MyVisualElement
	{
		public Button TabButton;

		private List<SubPanel> subPanels = new List<SubPanel>();
		private SubPanel currentSubPanel = null;

		protected override void InitializeOnce()
		{
			subPanels = this.Children().OfType<SubPanel>().ToList();

			foreach (SubPanel panel in subPanels)
			{
				panel.Display(false);
			}
		}

		public void GoToPanel<TPanel>() where TPanel : SubPanel
		{
			if (subPanels == null || currentSubPanel is TPanel)
			{
				return;
			}

			foreach (SubPanel subPanel in subPanels)
			{
				if (subPanel is TPanel)
				{
					subPanel.Display(true);
					currentSubPanel = subPanel;
				}
				else
				{
					subPanel.Display(false);
				}
			}
		}

		public void GoToPanel<TPanel, TData>(TData data) where TPanel : SubPanel<TData>
		{
			if (subPanels == null || currentSubPanel is TPanel)
			{
				return;
			}

			foreach (SubPanel subPanel in subPanels)
			{
				if (subPanel is TPanel)
				{
					subPanel.Display(true);
					if (subPanel is SubPanel<TData> subPanelWithData)
					{
						subPanelWithData.SetData(data);
					}
					currentSubPanel = subPanel;
				}
				else
				{
					subPanel.Display(false);
				}
			}
		}

		protected void HideAllSubPanels()
		{
			if (subPanels != null)
			{
				foreach (SubPanel subPanel in subPanels)
				{
					subPanel.Display(false);
				}
			}

			currentSubPanel = null;
		}

		protected static bool IsTabVisible(Button tabButton)
		{
			return tabButton == null || tabButton.style.display != DisplayStyle.None;
		}

		protected bool HasVisibleActiveSubPanel =>
			currentSubPanel != null && IsTabVisible(currentSubPanel.TabButton);

		protected void SelectDefaultSubPanel(
			bool allowEmptyVisibleFallback,
			params (Button tabButton, bool hasContent, Action openAction)[] candidates)
		{
			if (candidates == null || candidates.Length == 0)
			{
				HideAllSubPanels();
				return;
			}

			foreach (var (tabButton, hasContent, openAction) in candidates)
			{
				if (IsTabVisible(tabButton) && hasContent)
				{
					openAction?.Invoke();
					return;
				}
			}

			if (allowEmptyVisibleFallback)
			{
				foreach (var (tabButton, _, openAction) in candidates)
				{
					if (IsTabVisible(tabButton))
					{
						openAction?.Invoke();
						return;
					}
				}
			}

			HideAllSubPanels();
		}

		protected void AssignTabButton(string buttonName)
		{
			NavPanel navPanel = this.panel.visualTree.Q<NavPanel>();
			TabButton = navPanel.Q<Button>(buttonName);
		}

		public virtual void SetNavTabHighlight(bool isActive) { }

		protected abstract void InitializeEvents();
	}

	public abstract class EntityPanel : Panel
	{
		public abstract void InitializeEntity(int entityId);
	}

	public abstract class SubPanel : MyVisualElement
	{
		public Button TabButton;

		protected void AssignTabButton(string buttonName)
		{
			TabButton = this.parent.parent.Q<Button>(buttonName);
		}
	}

	public abstract class SubPanel<T> : SubPanel
	{
		public abstract void SetData(T data);
	}
}
