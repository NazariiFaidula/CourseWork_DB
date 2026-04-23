using UnityEngine.UIElements;

namespace UIElements
{
	public abstract class MyVisualElement : VisualElement
	{
		protected bool isReferencesInitialized = false;

		protected MyVisualElement()
		{
			RegisterCallback<AttachToPanelEvent>(OnAttach);
		}

		private void OnAttach(AttachToPanelEvent evt)
		{
			UnregisterCallback<AttachToPanelEvent>(OnAttach);

			if (!isReferencesInitialized)
			{
				isReferencesInitialized = true;
				InitializeOnce();
			}
			InitializeState();
		}

		protected abstract void InitializeOnce();

		public void InitializeState()
		{
			if (!isReferencesInitialized)
			{
				isReferencesInitialized = true;
				InitializeOnce();
			}

			InitializeStateChildren();
		}

		protected abstract void InitializeStateChildren();

		public abstract void ClearState();
	}
}
