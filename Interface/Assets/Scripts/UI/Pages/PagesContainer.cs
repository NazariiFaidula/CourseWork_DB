using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class PagesContainer : MyVisualElement
	{
		private const long MinStatusDurationMs = 3000;
		private const long MaxStatusDurationMs = 12000;
		private const int BaseStatusLength = 35;
		private const long MsPerExtraChar = 60;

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

		protected override void ClearStateChildren()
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
			messageStatusContainer.RemoveFromClassList(removeClass);
			messageStatusContainer.AddToClassList(addClass);

			messageStatusContainer.Q<Label>().text = text;

			messageStatusContainer.Display(true);

			_statusTimer?.Pause();

			long durationMs = CalculateStatusDurationMs(text);
			_statusTimer = messageStatusContainer.schedule.Execute(() =>
			{
				messageStatusContainer.Display(false);
			}).StartingIn(durationMs);
		}

		private static long CalculateStatusDurationMs(string text)
		{
			int length = text?.Trim().Length ?? 0;
			long duration = MinStatusDurationMs + Math.Max(0, length - BaseStatusLength) * MsPerExtraChar;
			return Math.Clamp(duration, MinStatusDurationMs, MaxStatusDurationMs);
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