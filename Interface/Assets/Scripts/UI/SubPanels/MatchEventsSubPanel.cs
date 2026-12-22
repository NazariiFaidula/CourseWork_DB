using DTO;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class MatchEventsSubPanel : SubPanel<MatchDTO>
	{
		private PanelsContainer panelsContainer;
		private PagesContainer pagesContainer;
		private MatchPanel matchPanel;
		private VisualElement allEventsContainer;

		[UxmlAttribute]
		public VisualTreeAsset TimeContainer { get; set; }

		[UxmlAttribute]
		public VisualTreeAsset EventContainer { get; set; }

		[UxmlAttribute]
		public Texture2D GoalImage;

		[UxmlAttribute]
		public Texture2D AutogoalImage;

		[UxmlAttribute]
		public Texture2D PenaltyImage;

		[UxmlAttribute]
		public Texture2D YellowImage;

		[UxmlAttribute]
		public Texture2D RedImage;

		[UxmlAttribute]
		public Texture2D SecondYellowImage;

		[UxmlAttribute]
		public Texture2D SubstitutionImage;

		protected override void InitializeOnce()
		{
			panelsContainer = this.panel.visualTree.Q<PanelsContainer>("PanelsContainer");
			pagesContainer = this.panel.visualTree.Q<PagesContainer>();
			matchPanel = this.GetFirstAncestorOfType<MatchPanel>();
			allEventsContainer = this.Q<VisualElement>("AllEventsContainer");

			AssignTabButton("EventsTabButton");
		}

		public override void SetData(MatchDTO data)
		{
			allEventsContainer.Clear();

			if (data?.HomeClubPreview == null || data.AwayClubPreview == null)
			{
				return;
			}

			var homeEvents = data.HomeClubPreview.Value.Events ?? Enumerable.Empty<DTO.Event>();
			var awayEvents = data.AwayClubPreview.Value.Events ?? Enumerable.Empty<DTO.Event>();

			var combined = homeEvents
				.Select(e => new { Event = e, IsHome = true })
				.Concat(awayEvents.Select(e => new { Event = e, IsHome = false }))
				.OrderBy(x => x.Event.Minute)
				.ThenBy(x => x.Event.AddedMinute ?? 0)
				.ToList();

			if (combined.Count == 0)
			{
				return;
			}

			bool isAdmin = Utils.GetAccountType(PlayerPrefs.GetString("accessToken", string.Empty)) == AccountType.Admin;
			int matchId = data.MatchId;

			var groupedEvents = combined
				.GroupBy(x => x.Event.Minute <= 45 ? "1-ий тайм" : "2-ий тайм")
				.OrderBy(g => g.Key == "1-ий тайм" ? 1 : 2)
				.ToList();

			for (int g = 0; g < groupedEvents.Count; g++)
			{
				var timeGroup = groupedEvents[g];
				VisualElement timeContainerInstance = TimeContainer.CloneTree();
				allEventsContainer.Add(timeContainerInstance);
				timeContainerInstance.Q<Label>("TimeNumberLabel").text = timeGroup.Key;

				VisualElement eventsContainer = timeContainerInstance.Q<VisualElement>("EventsContainer");

				var eventsInGroup = timeGroup.ToList();
				for (int j = 0; j < eventsInGroup.Count; j++)
				{
					var item = eventsInGroup[j];
					VisualElement eventContainerInstance = EventContainer.CloneTree();

					Label minuteLabel = eventContainerInstance.Q<Label>("MinuteLabel");
					minuteLabel.text = item.Event.AddedMinute == null
						? $"{item.Event.Minute}'"
						: $"{item.Event.Minute}+{item.Event.AddedMinute}'";

					Button playerButton = eventContainerInstance.Q<Button>("PlayerButton");
					playerButton.text = item.Event.PlayerName;
					Label tooltipLabel = eventContainerInstance.Q<Label>("TooltipLabel");
					tooltipLabel.text = item.Event.Tooltip ?? string.Empty;

					Image eventImage = eventContainerInstance.Q<Image>("EventImage");
					eventImage.image = item.Event.EventType switch
					{
						DTO.EventType.Goal => GoalImage,
						DTO.EventType.Penalty => PenaltyImage,
						DTO.EventType.Autogoal => AutogoalImage,
						DTO.EventType.Yellow => YellowImage,
						DTO.EventType.Red => RedImage,
						DTO.EventType.SecondYellow => SecondYellowImage,
						DTO.EventType.Substitution => SubstitutionImage,
						_ => GoalImage
					};

					Label cancelledLabel = eventContainerInstance.Q<Label>("CancelledLabel");
					if (item.Event.IsCancelled)
					{
						cancelledLabel?.Display(true);
						float cancelledOpacity = 0.5f;
						minuteLabel.style.opacity = cancelledOpacity;
						eventImage.style.opacity = cancelledOpacity;
						playerButton.style.opacity = cancelledOpacity;
						tooltipLabel.style.opacity = cancelledOpacity;
					}
					else
					{
						cancelledLabel?.Display(false);
					}

					VisualElement adminActionsContainer = eventContainerInstance.Q<VisualElement>("AdminActionsContainer");
					DropdownField goalActionDropdown = eventContainerInstance.Q<DropdownField>("GoalActionDropdown");
					Button eventActionButton = eventContainerInstance.Q<Button>("EventActionButton");

					if (isAdmin && item.Event.EventId > 0 && adminActionsContainer != null && eventActionButton != null)
					{
						adminActionsContainer.Display(true);
						bool isGoal = item.Event.EventType == DTO.EventType.Goal
									  || item.Event.EventType == DTO.EventType.Penalty
									  || item.Event.EventType == DTO.EventType.Autogoal;

						if (isGoal && !item.Event.IsCancelled && goalActionDropdown != null)
						{
							goalActionDropdown.Display(true);
							goalActionDropdown.choices = new List<string> { "Скасувати", "Видалити" };
							goalActionDropdown.SetValueWithoutNotify("Скасувати");
							eventActionButton.text = "ОК";
						}
						else
						{
							goalActionDropdown?.Display(false);
							eventActionButton.text = "Видалити";
						}

						int capturedEventId = item.Event.EventId;
						DTO.EventType capturedEventType = item.Event.EventType;
						bool capturedIsCancelled = item.Event.IsCancelled;

						eventActionButton.clicked += async () =>
						{
							bool shouldCancelGoal = isGoal && !capturedIsCancelled && goalActionDropdown?.value == "Скасувати";
							eventActionButton.SetEnabled(false);
							bool ok = await ExecuteAdminEventActionAsync(matchId, capturedEventId, capturedEventType, shouldCancelGoal);
							if (!ok)
							{
								eventActionButton.SetEnabled(true);
							}
						};
					}
					else
					{
						adminActionsContainer?.Display(false);
					}

					eventContainerInstance.Q<VisualElement>("EventContainer").AddToClassList(item.IsHome ? "home" : "away");

					if (item.Event.PlayerId > 0)
					{
						int playerId = item.Event.PlayerId;
						playerButton.clicked += () => panelsContainer.GoToPanel<PlayerPanel>(playerId);
					}

					eventsContainer.Add(eventContainerInstance);

					if (j < eventsInGroup.Count - 1)
					{
						eventsContainer.Add(Utils.CreateGap(GapDirection.Vertical, 10));
					}
				}

				if (g < groupedEvents.Count - 1)
				{
					allEventsContainer.Add(Utils.CreateGap(GapDirection.Vertical, 25));
				}
			}
		}

		private async Task<bool> ExecuteAdminEventActionAsync(int matchId, int eventId, DTO.EventType eventType, bool cancelGoal)
		{
			string endpoint = eventType switch
			{
				DTO.EventType.Goal or DTO.EventType.Penalty or DTO.EventType.Autogoal =>
					cancelGoal ? $"goals/{eventId}/cancel" : $"goals/{eventId}",
				DTO.EventType.Yellow or DTO.EventType.SecondYellow or DTO.EventType.Red => $"cards/{eventId}",
				DTO.EventType.Substitution => $"substitutions/{eventId}",
				_ => null
			};

			if (endpoint == null) return false;

			string url = $"https://localhost:7185/goalasso-football/matches/{matchId}/{endpoint}";
			using UnityWebRequest request = cancelGoal
				? new UnityWebRequest(url, "POST") { downloadHandler = new DownloadHandlerBuffer() }
				: new UnityWebRequest(url, "DELETE") { downloadHandler = new DownloadHandlerBuffer() };

			Utils.AttachBearerToken(request);

			var operation = request.SendWebRequest();
			while (!operation.isDone) await Task.Yield();

			if (request.result != UnityWebRequest.Result.Success)
			{
				pagesContainer?.ShowError(Utils.ExtractErrorMessage(request));
				return false;
			}

			string fallback = cancelGoal ? "Гол скасовано" : "Подію видалено";
			pagesContainer?.ShowSuccess(Utils.ExtractMessage(request.downloadHandler?.text, fallback));

			if (matchPanel == null)
			{
				matchPanel = this.GetFirstAncestorOfType<MatchPanel>();
			}
			if (matchPanel != null)
			{
				await matchPanel.RefreshMatchAsync();
			}

			return true;
		}

		protected override void ClearStateChildren() => allEventsContainer?.Clear();
		protected override void InitializeStateChildren() { }
	}
}