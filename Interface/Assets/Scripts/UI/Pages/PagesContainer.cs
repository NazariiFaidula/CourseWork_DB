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

		private VisualElement messageStatusContainer;
		private IVisualElementScheduledItem _statusTimer;

		protected override void InitializeOnce()
		{
			pages = this.Children().OfType<Page>().ToList();
			messageStatusContainer = this.Q<VisualElement>("MessageStatusContainer");

			foreach (Page page in pages)
			{
				page.Display(false);
			}

			GoToPage<AuthPage>();

			messageStatusContainer.Display(false);
		}

		protected override void InitializeStateChildren()
		{
			GoToPage<AuthPage>();
		}

		public override void ClearState()
		{
			
		}

		public void ShowError(string text)
		{
			PrepareStatus(text, "error", "success");
		}

		public void ShowSuccess(string text)
		{
			PrepareStatus(text, "success", "error");
		}

		private void PrepareStatus(string text, string addClass, string removeClass)
		{
			// 1. ЌалаштовуЇмо в≥зуал
			messageStatusContainer.RemoveFromClassList(removeClass);
			messageStatusContainer.AddToClassList(addClass);

			// якщо у тебе всередин≥ контейнера Ї Label дл€ тексту, не забудь його оновити:
			messageStatusContainer.Q<Label>().text = text;

			messageStatusContainer.Display(true);

			// 2.  еруванн€ таймером
			// якщо пов≥домленн€ вже висить ≥ ми викликали нове Ч скидаЇмо старий таймер
			_statusTimer?.Pause();

			// «апускаЇмо виконанн€ коду через 3000 м≥л≥секунд (3 секунди)
			_statusTimer = messageStatusContainer.schedule.Execute(() =>
			{
				messageStatusContainer.Display(false);
			}).StartingIn(3000);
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