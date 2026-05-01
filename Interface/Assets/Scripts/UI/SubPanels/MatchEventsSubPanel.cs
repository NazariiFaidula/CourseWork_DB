using DTO;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SocialPlatforms;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class MatchEventsSubPanel : SubPanel<MatchDTO>
	{
		private PanelsContainer panelsContainer;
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
			allEventsContainer = this.Q<VisualElement>("AllEventsContainer");

			AssignTabButton("EventsTabButton");
		}

		public override void SetData(MatchDTO data)
		{
			allEventsContainer.Clear();

			if(data.HomeClubPreview == null || data.AwayClubPreview == null)
			{
				return;
			}

			if(data.HomeClubPreview.Value.Events.Count() <= 0 && data.AwayClubPreview.Value.Events.Count() <= 0)
			{
				return;
			}

			var groupedEvents = data.HomeClubPreview.Value.Events
				.Select(e => new { Event = e, IsHome = true })
				.Concat(data.AwayClubPreview.Value.Events.Select(e => new { Event = e, IsHome = false }))
				.GroupBy(x => {
					int min = x.Event.Minute;
					if (min <= 45) return "1-θι ςΰιμ";
					if (min <= 90) return "2-θι ςΰιμ";
					if (min <= 105) return "3-³ι ςΰιμ";
					return "4-θι ςΰιμ";
				})
				.OrderBy(g => g.Key switch
				{
					"1-θι ςΰιμ" => 1,
					"2-θι ςΰιμ" => 2,
					"3-³ι ςΰιμ" => 3,
					"4-θι ςΰιμ" => 4,
					_ => 5
				});

			int totalGroups = groupedEvents.Count();
			int groupIndex = 0;

			foreach (var timeGroup in groupedEvents)
			{
				VisualElement timeContainerInstance = TimeContainer.CloneTree();
				allEventsContainer.Add(timeContainerInstance);
				timeContainerInstance.Q<Label>("TimeNumberLabel").text = timeGroup.Key;

				VisualElement eventsContainer = timeContainerInstance.Q<VisualElement>("EventsContainer");

				var eventsInGroup = timeGroup.ToList();
				for (int j = 0; j < eventsInGroup.Count; j++)
				{
					var item = eventsInGroup[j];
					VisualElement eventContainerInstance = EventContainer.CloneTree();

					eventContainerInstance.Q<Label>("MinuteLabel").text = item.Event.AddedMinute == null ? $"{item.Event.Minute}'" : $"{item.Event.Minute}+{item.Event.AddedMinute}'";
					eventContainerInstance.Q<Button>("PlayerButton").text = item.Event.PlayerName;
					eventContainerInstance.Q<Label>("TooltipLabel").text = item.Event.Tooltip;
					if(item.Event.EventType == DTO.EventType.Goal)
					{
						eventContainerInstance.Q<Image>("EventImage").image = GoalImage;
					}
					else if (item.Event.EventType == DTO.EventType.Penalty)
					{
						eventContainerInstance.Q<Image>("EventImage").image = PenaltyImage;
					}
					else if (item.Event.EventType == DTO.EventType.Autogoal)
					{
						eventContainerInstance.Q<Image>("EventImage").image = AutogoalImage;
					}
					else if (item.Event.EventType == DTO.EventType.Yellow)
					{
						eventContainerInstance.Q<Image>("EventImage").image = YellowImage;
					}
					else if (item.Event.EventType == DTO.EventType.Red)
					{
						eventContainerInstance.Q<Image>("EventImage").image = RedImage;
					}
					else if (item.Event.EventType == DTO.EventType.SecondYellow)
					{
						eventContainerInstance.Q<Image>("EventImage").image = SecondYellowImage;
					}
					else if (item.Event.EventType == DTO.EventType.Substitution)
					{
						eventContainerInstance.Q<Image>("EventImage").image = SubstitutionImage;
					}

					eventContainerInstance.Q<VisualElement>("EventContainer").AddToClassList(item.IsHome ? "home" : "away");
					eventContainerInstance.Q<Button>("PlayerButton").clicked += () => panelsContainer.GoToPanel<PlayerPanel>(item.Event.PlayerId);

					eventsContainer.Add(eventContainerInstance);

					if (j < eventsInGroup.Count - 1)
					{
						eventsContainer.Add(Utils.CreateGap(GapDirection.Vertical, 10));
					}
				}

				if (groupIndex < totalGroups - 1)
				{
					allEventsContainer.Add(Utils.CreateGap(GapDirection.Vertical, 25));
				}

				groupIndex++;
			}
		}

		public override void ClearState() => allEventsContainer?.Clear();
		protected override void InitializeStateChildren() { }
	}
}