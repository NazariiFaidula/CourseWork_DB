using UnityEngine.UIElements;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace UIElements
{
	public abstract class MyVisualElement : VisualElement
	{
		protected bool isReferencesInitialized = false;

		protected MyVisualElement()
		{
#if UNITY_EDITOR
			if (!EditorApplication.isPlaying)
			{
				return;
			}
#endif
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

		public void ClearState()
		{
			if (!isReferencesInitialized)
			{
				return;
			}

			ClearStateChildren();
		}

		protected abstract void ClearStateChildren();
	}
}