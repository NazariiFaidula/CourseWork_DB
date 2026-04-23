using UnityEngine.UIElements;

namespace UIElements
{
	public abstract class Panel : MyVisualElement
	{
		public Button TabButton;

		protected void AssignTabButton(string buttonName)
		{
			NavPanel navPanel = this.panel.visualTree.Q<NavPanel>();
			TabButton = navPanel.Q<Button>(buttonName);
		}

		protected abstract void InitializeEvents();
	}

	public abstract class Panel<T> : Panel
	{
		protected T data { get; private set; }

		public void Initialize(T data)
		{
			this.data = data;
			OnInitialized();
		}

		protected abstract void OnInitialized();
	}
}
