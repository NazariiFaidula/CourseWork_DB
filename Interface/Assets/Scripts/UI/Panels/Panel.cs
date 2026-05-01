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

		protected void AssignTabButton(string buttonName)
		{
			NavPanel navPanel = this.panel.visualTree.Q<NavPanel>();
			TabButton = navPanel.Q<Button>(buttonName);
		}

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
