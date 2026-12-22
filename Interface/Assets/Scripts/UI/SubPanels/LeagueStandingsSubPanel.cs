using DTO;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class LeagueStandingsSubPanel : SubPanel<LeagueDTO>
	{
		private PanelsContainer panelsContainer;
		private ScrollView _scrollView;
		private List<StandingDTO> _sortedStandings = new List<StandingDTO>();

		protected override void InitializeOnce()
		{
			panelsContainer = this.panel?.visualTree.Q<PanelsContainer>();
			_scrollView = this.Q<ScrollView>("StandingsScrollView");
			AssignTabButton("TableTabButton");
		}

		public override void SetData(LeagueDTO data)
		{
			if (data == null || data.Standings == null || data.Standings.Count == 0)
			{
				ClearStateChildren();
				return;
			}

			_sortedStandings = new List<StandingDTO>(data.Standings);

			PopulateRows();
		}

		private void PopulateRows()
		{
			if (_scrollView == null)
			{
				return;
			}

			_scrollView.Clear();

			for (int i = 0; i < _sortedStandings.Count; i++)
			{
				StandingDTO standing = _sortedStandings[i];
				int clubId = standing.ClubId;
				var row = new StandingRow(i + 1, standing, () =>
				{
					if (clubId > 0)
					{
						panelsContainer?.GoToPanel<ClubPanel>(clubId);
					}
				});
				_scrollView.Add(row);
			}
		}

		protected override void ClearStateChildren()
		{
			_sortedStandings?.Clear();
			_scrollView?.Clear();
		}

		protected override void InitializeStateChildren() { }
	}

	public class StandingRow : Button
	{
		public StandingRow(int position, StandingDTO standing, Action onClick = null)
		{
			AddToClassList("standingRow");
			style.flexDirection = FlexDirection.Row;
			style.alignItems = Align.Center;
			style.paddingLeft = 10;
			style.paddingRight = 10;
			style.paddingTop = 0;
			style.paddingBottom = 0;
			style.marginLeft = 0;
			style.marginRight = 0;
			style.marginTop = 0;
			style.marginBottom = 0;
			style.height = 50;
			style.backgroundColor = Color.clear;
			style.borderLeftWidth = 0;
			style.borderRightWidth = 0;
			style.borderTopWidth = 0;
			style.borderBottomWidth = 0;

			if (onClick != null)
			{
				clicked += onClick;
			}

			var numberLabel = new Label(position.ToString());
			numberLabel.AddToClassList("white");
			numberLabel.style.width = 40;
			numberLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
			Add(numberLabel);

			var gap = new VisualElement();
			gap.style.width = 20;
			Add(gap);

			var nameLabel = new Label(standing.Name);
			nameLabel.AddToClassList("white");
			nameLabel.style.flexGrow = 1;
			nameLabel.style.unityTextAlign = TextAnchor.MiddleLeft;
			Add(nameLabel);

			Add(CreateNumericLabel(standing.Games.ToString(), 50));
			Add(CreateNumericLabel(standing.Wins.ToString(), 50));
			Add(CreateNumericLabel(standing.Draws.ToString(), 50));
			Add(CreateNumericLabel(standing.Loses.ToString(), 50));
			Add(CreateNumericLabel(standing.GoalsScored.ToString(), 50));
			Add(CreateNumericLabel(standing.GoalsConceded.ToString(), 50));
			Add(CreateNumericLabel(standing.GoalDifference.ToString(), 50));

			var pointsLabel = CreateNumericLabel(standing.Points.ToString(), 70);
			pointsLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
			Add(pointsLabel);
		}

		private Label CreateNumericLabel(string text, float width)
		{
			var label = new Label(text);
			label.AddToClassList("white");
			label.style.width = width;
			label.style.unityTextAlign = TextAnchor.MiddleCenter;
			label.style.paddingBottom = 0;
			label.style.paddingLeft = 0;
			label.style.paddingRight = 0;
			label.style.paddingTop = 0;
			label.style.marginBottom = 0;
			label.style.marginLeft = 0;
			label.style.marginRight = 0;
			label.style.marginTop = 0;
			return label;
		}
	}
}