using DTO;
using System.Linq;
using UnityEngine;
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

					eventContainerInstance.Q<Label>("MinuteLabel").text = item.Event.AddedMinute == null
						? $"{item.Event.Minute}'"
						: $"{item.Event.Minute}+{item.Event.AddedMinute}'";
					eventContainerInstance.Q<Button>("PlayerButton").text = item.Event.PlayerName;
					eventContainerInstance.Q<Label>("TooltipLabel").text = item.Event.Tooltip ?? string.Empty;

					eventContainerInstance.Q<Image>("EventImage").image = item.Event.EventType switch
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

					eventContainerInstance.Q<VisualElement>("EventContainer").AddToClassList(item.IsHome ? "home" : "away");
					eventContainerInstance.Q<Button>("PlayerButton").clicked += () => panelsContainer.GoToPanel<PlayerPanel>(item.Event.PlayerId);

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

		public override void ClearState() => allEventsContainer?.Clear();
		protected override void InitializeStateChildren() { }
	}
}