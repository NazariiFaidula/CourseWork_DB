using DTO;
using Newtonsoft.Json;
using OMG.UI.DatePickerUITK;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class PlayerStatisticsPanel : Panel
	{
		public class ClubAnalyticsDTO
		{
			public List<AggregatedFieldPlayerDTO> FieldPlayerStatistics { get; set; } = new();
			public List<AggregatedGoalkeeperDTO> GoalkeeperStatistics { get; set; } = new();
			public ClubTotalSummary ClubStatistics { get; set; } = new();
		}

		public class AggregatedFieldPlayerDTO
		{
			public int PlayerId { get; set; }
			public string FullName { get; set; }
			public int MatchesPlayed { get; set; }
			public int TotalMinutes { get; set; }
			public long Goals { get; set; }
			public long Assists { get; set; }
			public long YellowCards { get; set; }
			public long RedCards { get; set; }
		}

		public class AggregatedGoalkeeperDTO
		{
			public int PlayerId { get; set; }
			public string FullName { get; set; }
			public int MatchesPlayed { get; set; }
			public int TotalMinutes { get; set; }
			public long GoalsConceded { get; set; }
			public int CleanSheets { get; set; }
		}

		public class ClubTotalSummary
		{
			public long Goals { get; set; }
			public long Assists { get; set; }
			public long YellowCards { get; set; }
			public long RedCards { get; set; }
			public long SubsOffCount { get; set; }
			public long TotalGoalsConceded { get; set; }
			public long CleanSheets { get; set; }
		}

		// UI Елементи Фільтрів
		private Button startDateButton;
		private Label startDateLabel;
		private DatePicker startDatePicker;

		private Button endDateButton;
		private Label endDateLabel;
		private DatePicker endDatePicker;

		private Button runAnalyticsButton;

		// UI Елементи Таблиць та Підсумків
		private VisualElement fieldPlayersRows;
		private VisualElement goalkeepersRows;

		private Label totalGoalsLabel;
		private Label totalAssistsLabel;
		private Label totalCardsLabel;
		private Label totalSubsOffLabel;
		private Label totalCleanSheetsLabel;

		private Button exportButton;
		private VisualElement analyticsContainer;

		private PagesContainer pagesContainer;
		// Стан
		private DateTime _currentStartDate = new DateTime(2026, 1, 1);
		private DateTime _currentEndDate = new DateTime(2026, 1, 31);
		private ClubAnalyticsDTO _currentAnalytics;
		private int _currentClubId;

		protected override void InitializeOnce()
		{
			base.InitializeOnce();

			// Прив'язка нових елементів
			exportButton = this.Q<Button>("ExportButton");
			pagesContainer = this.panel.visualTree.Q<PagesContainer>();

			// Існуючі прив'язки
			startDateButton = this.Q<Button>("StartDateButton");
			startDateLabel = startDateButton.Q<Label>();
			startDatePicker = this.Q<DatePicker>("StartDatePicker");
			endDateButton = this.Q<Button>("EndDateButton");
			endDateLabel = endDateButton.Q<Label>();
			endDatePicker = this.Q<DatePicker>("EndDatePicker");
			runAnalyticsButton = this.Q<Button>("RunAnalyticsButton");
			fieldPlayersRows = this.Q<VisualElement>("FieldPlayersRows");
			goalkeepersRows = this.Q<VisualElement>("GoalkeepersRows");
			totalGoalsLabel = this.Q<Label>("TotalGoals");
			totalAssistsLabel = this.Q<Label>("TotalAssists");
			totalCardsLabel = this.Q<Label>("TotalCards");
			totalSubsOffLabel = this.Q<Label>("TotalSubsOff");
			totalCleanSheetsLabel = this.Q<Label>("TotalCleanSheets");

			analyticsContainer = this.Q<VisualElement>("AnalyticsContainer");

			AssignTabButton("AnalyticsTabButton");

			InitializeEvents();
			UpdateDateLabels();
		}

		public override void ClearState()
		{
			if(analyticsContainer != null)
			{
				analyticsContainer.Display(false);
			}
			if(exportButton != null)
			{
				exportButton.Display(false);
			}
			_currentAnalytics = null;
			fieldPlayersRows?.Clear();
			goalkeepersRows?.Clear();

			if (totalGoalsLabel != null)
			{
				totalGoalsLabel.text = "Голи (забиті/пропущені): 0/0";
				totalAssistsLabel.text = "Асисти: 0";
				totalCardsLabel.text = "Картки (ж/ч): 0/0";
				totalSubsOffLabel.text = "Виходи з поля: 0";
				totalCleanSheetsLabel.text = "Сухі матчі: 0";
			}
		}

		protected override void InitializeStateChildren()
		{
			// Отримуємо ID клубу з вашого статичного контексту або параметрів
			_currentClubId = Utils.CoachStaticDTO != null ? Utils.CoachStaticDTO.ClubId : 1;
			ClearState();
		}

		protected override void InitializeEvents()
		{
			// Вибір дат
			startDateButton.clicked += () => ToggleDatePicker(startDatePicker);
			endDateButton.clicked += () => ToggleDatePicker(endDatePicker);

			startDatePicker.RegisterValueChangedCallback(evt => {
				_currentStartDate = evt.newValue.Value;
				UpdateDateLabels();
				startDatePicker.style.display = DisplayStyle.None;
			});

			endDatePicker.RegisterValueChangedCallback(evt => {
				_currentEndDate = evt.newValue.Value;
				UpdateDateLabels();
				endDatePicker.style.display = DisplayStyle.None;
			});

			// Основна логіка кнопок
			runAnalyticsButton.clicked += async () => await FetchAnalyticsData();
			exportButton.clicked += ExportAnalyticsToCSV;
		}

		private void ToggleDatePicker(DatePicker picker)
		{
			bool isVisible = picker.style.display == DisplayStyle.Flex;
			// Ховаємо обидва перед тим як відкрити потрібний
			startDatePicker.style.display = DisplayStyle.None;
			endDatePicker.style.display = DisplayStyle.None;

			picker.style.display = isVisible ? DisplayStyle.None : DisplayStyle.Flex;
		}

		private void UpdateDateLabels()
		{
			startDateLabel.text = $"Від: {_currentStartDate:dd.MM.yyyy}";
			endDateLabel.text = $"До: {_currentEndDate:dd.MM.yyyy}";
		}

		private async Task FetchAnalyticsData()
		{
			// 1. Валідація дат
			if (_currentEndDate < _currentStartDate)
			{
				pagesContainer.ShowError("Помилка: Дата 'До' не може бути раніше за 'Від'");
				return;
			}

			runAnalyticsButton.SetEnabled(false);
			runAnalyticsButton.text = "Завантаження...";

			// Форматування для API
			string formatStart = _currentStartDate.ToString("yyyy-MM-ddTHH:mm:ssZ");
			string formatEnd = _currentEndDate.ToString("yyyy-MM-ddTHH:mm:ssZ");

			// URL згідно з твоїм StatisticsController
			string url = $"https://localhost:7185/goalasso-football/statistics/club-analytics?" +
						 $"clubId={_currentClubId}&" +
						 $"dateFrom={UnityWebRequest.EscapeURL(formatStart)}&" +
						 $"dateTo={UnityWebRequest.EscapeURL(formatEnd)}";

			using (UnityWebRequest request = UnityWebRequest.Get(url))
			{
				// Додай токен, якщо він потрібен (Roles = "Coach")
				request.SetRequestHeader("Authorization", "Bearer " + PlayerPrefs.GetString("accessToken"));

				var operation = request.SendWebRequest();
				while (!operation.isDone) await Task.Yield();

				if (request.result == UnityWebRequest.Result.Success)
				{
					_currentAnalytics = JsonConvert.DeserializeObject<ClubAnalyticsDTO>(request.downloadHandler.text);
					RefreshUI();
				}
				else
				{
					string errorMsg = request.downloadHandler.text;
					pagesContainer.ShowError(request.downloadHandler == null || string.IsNullOrEmpty(request.downloadHandler.text) ? request.error : request.downloadHandler.text);
					Debug.LogError($"Статистика Error: {request.error} | {errorMsg}");
				}
			}

			runAnalyticsButton.SetEnabled(true);
			runAnalyticsButton.text = "Провести статистику";
		}

		private void RefreshUI()
		{
			if (_currentAnalytics == null) return;

			if(_currentAnalytics.GoalkeeperStatistics.Count() <= 0 && _currentAnalytics.FieldPlayerStatistics.Count() <= 0)
			{
				pagesContainer.ShowError("Не знайдено гравців у вибраному діапазоні");
				return;
			}

			analyticsContainer.Display(true);
			if (_currentAnalytics.GoalkeeperStatistics.Count() > 0 || _currentAnalytics.FieldPlayerStatistics.Count() > 0)
			{
				exportButton.Display(true);
			}

			fieldPlayersRows.Clear();
			goalkeepersRows.Clear();

			// 1. Польові гравці
			foreach (var player in _currentAnalytics.FieldPlayerStatistics)
			{
				var row = CreateRowContainer();
				row.Add(CreateCell(player.FullName, 3, TextAnchor.MiddleLeft));
				row.Add(CreateCell(player.MatchesPlayed.ToString(), 1));
				row.Add(CreateCell(player.TotalMinutes.ToString(), 1));
				row.Add(CreateCell(player.Goals.ToString(), 1));
				row.Add(CreateCell(player.Assists.ToString(), 1));
				row.Add(CreateCell(player.YellowCards.ToString(), 0.5f));
				row.Add(CreateCell(player.RedCards.ToString(), 0.5f));
				fieldPlayersRows.Add(row);
			}

			// 2. Воротарі
			foreach (var gk in _currentAnalytics.GoalkeeperStatistics)
			{
				var row = CreateRowContainer();
				row.Add(CreateCell(gk.FullName, 3, TextAnchor.MiddleLeft));
				row.Add(CreateCell(gk.MatchesPlayed.ToString(), 1));
				row.Add(CreateCell(gk.GoalsConceded.ToString(), 1));
				row.Add(CreateCell(gk.CleanSheets.ToString(), 1));
				goalkeepersRows.Add(row);
			}

			// 3. Підсумки
			var sum = _currentAnalytics.ClubStatistics;
			totalGoalsLabel.text = $"Голи (забиті/пропущені): {sum.Goals}/{sum.TotalGoalsConceded}";
			totalAssistsLabel.text = $"Асисти: {sum.Assists}";
			totalCardsLabel.text = $"Картки (ж/ч): {sum.YellowCards}/{sum.RedCards}";
			totalSubsOffLabel.text = $"Виходи з поля: {sum.SubsOffCount}";
			totalCleanSheetsLabel.text = $"Сухі матчі: {sum.CleanSheets}";
		}

		// Хелпери для динамічного створення розмітки
		private VisualElement CreateRowContainer()
		{
			var row = new VisualElement();
			row.style.flexDirection = FlexDirection.Row;
			row.style.paddingTop = 10;
			row.style.paddingBottom = 10;
			row.style.paddingLeft = 10;
			row.style.paddingRight = 10;
			row.style.borderBottomWidth = 1;
			row.style.borderBottomColor = new StyleColor(new Color(1f, 1f, 1f, 0.05f));
			return row;
		}

		private Label CreateCell(string text, float flexWeight, TextAnchor align = TextAnchor.MiddleCenter)
		{
			var label = new Label(text);
			label.AddToClassList("white");
			label.style.flexGrow = flexWeight;
			label.style.flexShrink = 1;
			// Усуваємо фіксовану ширину, щоб flexGrow працював коректно
			label.style.width = new StyleLength(StyleKeyword.Auto);
			label.style.unityTextAlign = align;
			return label;
		}

		// ==========================================
		// МЕТОД ЕКСПОРТУ В CSV
		// Викличте цей метод з події вашої майбутньої кнопки
		// ==========================================
		public void ExportAnalyticsToCSV()
		{
			if (_currentAnalytics == null)
			{
				Debug.LogWarning("Немає даних для експорту. Спочатку проведіть статистику.");
				return;
			}

			try
			{
				// Використовуємо UTF8 з BOM (Byte Order Mark), щоб Excel правильно розумів кирилицю
				StringBuilder sb = new StringBuilder();

				// Заголовок
				sb.AppendLine($"Аналітика команди за період: {_currentStartDate:dd.MM.yyyy} - {_currentEndDate:dd.MM.yyyy}");
				sb.AppendLine();

				// Польові гравці
				sb.AppendLine("ПОЛЬОВІ ГРАВЦІ");
				sb.AppendLine("Гравець,Матчі,Хвилини,Голи,Паси,Жовті Картки,Червоні Картки");
				foreach (var p in _currentAnalytics.FieldPlayerStatistics)
				{
					// Escape коми у іменах (якщо є)
					string safeName = p.FullName.Contains(",") ? $"\"{p.FullName}\"" : p.FullName;
					sb.AppendLine($"{safeName},{p.MatchesPlayed},{p.TotalMinutes},{p.Goals},{p.Assists},{p.YellowCards},{p.RedCards}");
				}
				sb.AppendLine();

				// Воротарі
				sb.AppendLine("ВОРОТАРІ");
				sb.AppendLine("Воротар,Матчі,Пропущені Голи,Сухі Матчі");
				foreach (var gk in _currentAnalytics.GoalkeeperStatistics)
				{
					string safeName = gk.FullName.Contains(",") ? $"\"{gk.FullName}\"" : gk.FullName;
					sb.AppendLine($"{safeName},{gk.MatchesPlayed},{gk.GoalsConceded},{gk.CleanSheets}");
				}
				sb.AppendLine();

				// Загальна статистика
				sb.AppendLine("ЗАГАЛЬНА СТАТИСТИКА");
				var sum = _currentAnalytics.ClubStatistics;
				sb.AppendLine($"Голи забиті,{sum.Goals}");
				sb.AppendLine($"Голи пропущені,{sum.TotalGoalsConceded}");
				sb.AppendLine($"Асисти,{sum.Assists}");
				sb.AppendLine($"Жовті картки,{sum.YellowCards}");
				sb.AppendLine($"Червоні картки,{sum.RedCards}");
				sb.AppendLine($"Сухі матчі,{sum.CleanSheets}");
				sb.AppendLine($"Заміни,{sum.SubsOffCount}");

				// Збереження файлу у стандартну папку (Документи або PersistentDataPath)
				string documentsPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

				// 2. Визначаємо назву підпапки (наприклад, назва вашого проекту)
				string subFolderName = "GoalassoAnalytics";
				string folderPath = Path.Combine(documentsPath, subFolderName);

				// 3. Створюємо папку, якщо її ще не існує
				if (!Directory.Exists(folderPath))
				{
					Directory.CreateDirectory(folderPath);
				}

				// 4. Формуємо повний шлях до файлу
				string fileName = $"ClubAnalytics_{_currentStartDate:yyyyMMdd}_{_currentEndDate:yyyyMMdd}.csv";
				string fullPath = Path.Combine(folderPath, fileName);

				// 5. Записуємо файл
				File.WriteAllText(fullPath, sb.ToString(), new UTF8Encoding(true));

				// Виводимо успіх у UI та консоль
				pagesContainer.ShowSuccess($"Файл збережено в Documents/{subFolderName}");
				Debug.Log($"Аналітика успішно експортована до: {fullPath}");
				// Тут можна додати UI повідомлення про успішний експорт
			}
			catch (Exception ex)
			{
				Debug.LogError($"Помилка при збереженні CSV: {ex.Message}");
			}
		}
	}
}