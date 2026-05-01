using DTO;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class LeagueStandingsSubPanel : SubPanel<LeagueDTO>
	{
		private ScrollView _scrollView;
		private List<StandingDTO> _sortedStandings = new List<StandingDTO>();

		protected override void InitializeOnce()
		{
			Debug.Log("1");
			_scrollView = this.Q<ScrollView>("StandingsScrollView");
			AssignTabButton("TableTabButton");
		}

		public override void SetData(LeagueDTO data)
		{
			if (data == null || data.Standings == null || data.Standings.Count == 0)
			{
				ClearState();
				return;
			}

			Debug.Log("2");
			_sortedStandings = data.Standings;

			PopulateRows();
		}

		private void PopulateRows()
		{
			if(_scrollView == null)
			{
				return;
			}

			_scrollView.Clear();

			for (int i = 0; i < _sortedStandings.Count; i++)
			{
				var standing = _sortedStandings[i];
				var row = new StandingRow(i + 1, standing);
				_scrollView.Add(row);
			}
		}

		public override void ClearState()
		{
			_sortedStandings?.Clear();
			_scrollView?.Clear();
		}

		protected override void InitializeStateChildren() { }
	}

	/// <summary>
	/// Клас для відображення одного рядка турнірної таблиці
	/// </summary>
	public class StandingRow : VisualElement
	{
		public StandingRow(int position, StandingDTO standing)
		{
			AddToClassList("standingRow");
			style.flexDirection = FlexDirection.Row;
			style.alignItems = Align.Center;
			style.paddingLeft = 10;
			style.paddingRight = 10;
			style.height = 50;

			// №
			var numberLabel = new Label(position.ToString());
			numberLabel.AddToClassList("white");
			numberLabel.style.width = 40;
			numberLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
			Add(numberLabel);

			// Відступ
			var gap = new VisualElement();
			gap.style.width = 20;
			Add(gap);

			// Клуб
			var nameLabel = new Label(standing.Name);
			nameLabel.AddToClassList("white");
			nameLabel.style.flexGrow = 1;
			Add(nameLabel);


			Add(CreateNumericLabel(standing.Games.ToString(), 50));
			// В
			Add(CreateNumericLabel(standing.Wins.ToString(), 50));

			// Н
			Add(CreateNumericLabel(standing.Draws.ToString(), 50));

			// П
			Add(CreateNumericLabel(standing.Loses.ToString(), 50));

			Add(CreateNumericLabel(standing.GoalsScored.ToString(), 50));

			Add(CreateNumericLabel(standing.GoalsConceded.ToString(), 50));

			Add(CreateNumericLabel(standing.GoalDifference.ToString(), 50));

			// Очки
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
			label.text = text;
			return label;
		}
	}
}
