using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class PagesContainer : MyVisualElement
	{
		private List<Page> pages = new List<Page>();
		private Page currentPage;

		protected override void InitializeOnce()
		{
			pages = this.Children().OfType<Page>().ToList();
		}

		protected override void InitializeStateChildren()
		{
			GoToPage<AuthPage>();
		}

		public override void ClearState()
		{
			
		}

		public void GoToPage<T>() where T : Page
		{
			if (currentPage is T)
			{
				return;
			}

			foreach (Page page in pages)
			{
				if (page is T)
				{
					page.Display(true);
					currentPage = page;
				}
				else
				{
					page.Display(false);
				}
			}
		}
	}
}