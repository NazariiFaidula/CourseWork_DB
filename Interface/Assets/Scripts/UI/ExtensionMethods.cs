using System.Collections.Generic;
using UnityEngine.UIElements;
using System.Linq;

namespace UIElements
{
	public static class ExtensionMethods
	{
		public static void Display(this VisualElement visualElement, bool display)
		{
			if(visualElement == null)
			{
				return;
			}

			bool currentDisplay = visualElement.resolvedStyle.display == DisplayStyle.Flex ? true : false;
			if(display == currentDisplay)
			{
				return;
			}

			visualElement.style.display = display ? DisplayStyle.Flex : DisplayStyle.None;
			if(visualElement is MyVisualElement myVisualElement)
			{
				if (display)
				{
					myVisualElement.InitializeState();
					if(myVisualElement is Panel panel)
					{
						panel.TabButton?.SetActive(true);
					}
				}
				else
				{
					myVisualElement.ClearState();
					if (myVisualElement is Panel panel)
					{
						panel.TabButton?.SetActive(false);
					}
				}
			}
		}

		public static void SetActive(this Button button, bool isActive)
		{
			string myButtonClass = button.GetClasses().Where(c=>c!="unity-button" && c!="unity-text-element").FirstOrDefault();
			
			if(myButtonClass == null)
			{
				return;
			}

			bool currentActive = myButtonClass.EndsWith("-active");
			if(isActive == currentActive)
			{
				return;
			}


			if (currentActive)
			{
				myButtonClass = myButtonClass.Substring(0, myButtonClass.Length - 7);
			}

			if(isActive)
			{
				button.RemoveFromClassList(myButtonClass);
				button.AddToClassList(myButtonClass+"-active");
			}
			else
			{
				button.RemoveFromClassList(myButtonClass + "-active");
				button.AddToClassList(myButtonClass);
			}
		}

		public static void ShowError(this Label label, string error)
		{
			label.Display(true);
			label.text = error;
		}
	}
}
