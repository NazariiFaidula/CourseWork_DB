using DTO;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class LeagueMatchesSubPanel : SubPanel<LeagueDTO>
	{
		private MultiColumnListView tableListView;
		private List<StandingDTO> _sortedStandings = new List<StandingDTO>();

		protected override void InitializeOnce()
		{
			// Прив'язуємо кнопку вкладки (якщо вона є в батьківському Panel)
			AssignTabButton("TableTabButton");

			// Знаходимо MultiColumnListView за іменем з UXML
			tableListView = this.Q<MultiColumnListView>("TablePanel");

			if (tableListView != null)
			{
				SetupColumns();
			}
		}

		private void SetupColumns()
		{
			// Налаштування колонки "№" (Number)
			tableListView.columns["Number"].makeCell = () => new Label { name = "NumberLabel" };
			tableListView.columns["Number"].bindCell = (element, index) =>
			{
				var label = element as Label;
				label.text = (index + 1).ToString();
				label.AddToClassList("white");
				label.style.unityTextAlign = TextAnchor.MiddleCenter;
			};

			// Налаштування колонки "Клуб" (Name + Logo)
			tableListView.columns["Name"].makeCell = () =>
			{
				var container = new VisualElement();
				container.style.flexDirection = FlexDirection.Row;
				container.style.alignItems = Align.Center;

				var logo = new Image { name = "ClubLogo" };
				logo.style.width = 25;
				logo.style.height = 25;

				var gap = new VisualElement { name = "Gap" };
				gap.style.width = 10;

				var label = new Label { name = "ClubNameLabel" };
				label.AddToClassList("white");
				label.AddToClassList("left");

				container.Add(logo);
				container.Add(gap);
				container.Add(label);
				return container;
			};
			tableListView.columns["Name"].bindCell = (element, index) =>
			{
				var item = _sortedStandings[index];
				//element.Q<Image>("ClubLogo").image = item.Logo;
				element.Q<Label>("ClubNameLabel").text = item.Name;
			};

			// Універсальний метод для числових колонок
			SetupNumericColumn("Wins", (item) => item.Wins.ToString());
			SetupNumericColumn("Draws", (item) => item.Draws.ToString());
			SetupNumericColumn("Loses", (item) => item.Loses.ToString());
			SetupNumericColumn("Points", (item) => item.Points.ToString());

			// Вирівнювання заголовка другої колонки по лівому краю
			var nameColumn = tableListView.columns["Name"];
			nameColumn.makeHeader = () =>
			{
				var headerLabel = new Label(nameColumn.title);
				headerLabel.style.unityTextAlign = TextAnchor.MiddleLeft;
				headerLabel.style.paddingLeft = 40; // Відступ для логотипа
				return headerLabel;
			};
		}

		private void SetupNumericColumn(string columnName, System.Func<StandingDTO, string> getValue)
		{
			if (tableListView.columns[columnName] == null) return;

			tableListView.columns[columnName].makeCell = () => new Label();
			tableListView.columns[columnName].bindCell = (element, index) =>
			{
				var label = element as Label;
				label.text = getValue(_sortedStandings[index]);
				label.AddToClassList("white");
				label.style.unityTextAlign = TextAnchor.MiddleCenter;
			};
		}

		public override void SetData(LeagueDTO data)
		{
			if (data == null || data.Standings == null)
			{
				ClearState();
				return;
			}

			// Сортуємо дані перед відображенням (Очки -> Різниця голів -> Забиті голи)
			_sortedStandings = data.Standings
				.OrderByDescending(s => s.Points)
				.ThenByDescending(s => s.GoalDifference)
				.ThenByDescending(s => s.GoalsScored)
				.ToList();

			tableListView.itemsSource = _sortedStandings;
			tableListView.RefreshItems();
		}

		public override void ClearState()
		{
			_sortedStandings.Clear();
			if (tableListView != null)
			{
				tableListView.itemsSource = null;
				tableListView.RefreshItems();
			}
		}

		protected override void InitializeStateChildren() { }
	}
}