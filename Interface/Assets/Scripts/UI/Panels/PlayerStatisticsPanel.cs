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

		private Button startDateButton;
		private Label startDateLabel;
		private DatePicker startDatePicker;

		private Button endDateButton;
		private Label endDateLabel;
		private DatePicker endDatePicker;

		private Button runAnalyticsButton;

		private VisualElement fieldPlayersRows;
		private VisualElement goalkeepersRows;

		private Label totalGoalsLabel;
		private Label totalAssistsLabel;
		private Label totalCardsLabel;
		private Label totalSubsOffLabel;
		private Label totalCleanSheetsLabel;

		private Button exportButton;
		private VisualElement analyticsContainer;
		private Label titleLabel;

		private PagesContainer pagesContainer;

		private DateTime _currentStartDate = DateTime.Today.AddMonths(-1);
		private DateTime _currentEndDate = DateTime.Today;
		private ClubAnalyticsDTO _currentAnalytics;
		private int _currentClubId;
		private int _loadVersion;

		protected override void InitializeOnce()
		{
			base.InitializeOnce();

			titleLabel = this.Q<Label>("TitleLabel");
			exportButton = this.Q<Button>("ExportButton");
			pagesContainer = this.panel.visualTree.Q<PagesContainer>();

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

			startDatePicker.ClickAgainToDeselect = false;
			endDatePicker.ClickAgainToDeselect = false;

			AssignTabButton("AnalyticsTabButton");

			InitializeEvents();
			UpdateDateLabels();
		}

		protected override void ClearStateChildren()
		{
			_loadVersion++;
			analyticsContainer?.Display(false);
			exportButton?.Display(false);

			if (startDatePicker != null) startDatePicker.style.display = DisplayStyle.None;
			if (endDatePicker != null) endDatePicker.style.display = DisplayStyle.None;

			_currentAnalytics = null;
			fieldPlayersRows?.Clear();
			goalkeepersRows?.Clear();

			if (titleLabel != null)
			{
				titleLabel.text = "Аналітика клубу";
			}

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
			_currentClubId = Utils.CoachStaticDTO?.ClubId ?? 0;
			ClearStateChildren();

			_currentStartDate = DateTime.Today.AddMonths(-1);
			_currentEndDate = DateTime.Today;
			if (startDatePicker != null)
			{
				startDatePicker.CurrentDate = _currentStartDate;
				startDatePicker.value = _currentStartDate;
			}
			if (endDatePicker != null)
			{
				endDatePicker.CurrentDate = _currentEndDate;
				endDatePicker.value = _currentEndDate;
			}

			UpdateDateLabels();
			UpdateClubTitleAsync(_loadVersion);
		}

		private async void UpdateClubTitleAsync(int version)
		{
			if (titleLabel == null) return;

			string cachedName = Utils.CoachStaticDTO?.ClubName;
			if (!string.IsNullOrWhiteSpace(cachedName))
			{
				titleLabel.text = $"Аналітика клубу \"{cachedName}\"";
				return;
			}

			if (_currentClubId <= 0)
			{
				titleLabel.text = "Аналітика клубу";
				return;
			}

			string url = $"https://localhost:7185/goalasso-football/clubs?clubId={_currentClubId}";
			using (UnityWebRequest request = UnityWebRequest.Get(url))
			{
				Utils.AttachBearerToken(request);

				var operation = request.SendWebRequest();
				while (!operation.isDone) await Task.Yield();

				if (version != _loadVersion || request.result != UnityWebRequest.Result.Success)
				{
					return;
				}

				ClubDTO club = JsonConvert.DeserializeObject<ClubDTO>(request.downloadHandler.text);
				if (club != null && !string.IsNullOrWhiteSpace(club.ClubName))
				{
					if (Utils.CoachStaticDTO != null)
					{
						Utils.CoachStaticDTO.ClubName = club.ClubName;
					}
					titleLabel.text = $"Аналітика клубу \"{club.ClubName}\"";
				}
			}
		}

		protected override void InitializeEvents()
		{
			startDateButton.clicked += () => ToggleDatePicker(startDatePicker);
			endDateButton.clicked += () => ToggleDatePicker(endDatePicker);

			startDatePicker.RegisterValueChangedCallback(evt =>
			{
				if (!evt.newValue.HasValue) return;
				_currentStartDate = evt.newValue.Value;
				UpdateDateLabels();
				startDatePicker.style.display = DisplayStyle.None;
			});

			endDatePicker.RegisterValueChangedCallback(evt =>
			{
				if (!evt.newValue.HasValue) return;
				_currentEndDate = evt.newValue.Value;
				UpdateDateLabels();
				endDatePicker.style.display = DisplayStyle.None;
			});

			runAnalyticsButton.clicked += async () => await FetchAnalyticsData();
			exportButton.clicked += ExportAnalyticsToCSV;
		}

		private void ToggleDatePicker(DatePicker picker)
		{
			bool isVisible = picker.style.display == DisplayStyle.Flex;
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
			if (_currentClubId <= 0)
			{
				pagesContainer.ShowError("Тренер не очолює жодного активного клубу.");
				return;
			}

			if (_currentEndDate.Date < _currentStartDate.Date)
			{
				pagesContainer.ShowError("Помилка: Дата 'До' не може бути раніше за 'Від'");
				return;
			}

			runAnalyticsButton.SetEnabled(false);
			runAnalyticsButton.text = "Завантаження...";

			DateTime rangeStartUtc = DateTime.SpecifyKind(_currentStartDate.Date, DateTimeKind.Local).ToUniversalTime();
			DateTime rangeEndUtc = DateTime.SpecifyKind(_currentEndDate.Date.AddDays(1).AddSeconds(-1), DateTimeKind.Local).ToUniversalTime();

			string formatStart = rangeStartUtc.ToString("yyyy-MM-ddTHH:mm:ssZ");
			string formatEnd = rangeEndUtc.ToString("yyyy-MM-ddTHH:mm:ssZ");

			string url = $"https://localhost:7185/goalasso-football/statistics/club-analytics?" +
						 $"clubId={_currentClubId}&" +
						 $"dateFrom={UnityWebRequest.EscapeURL(formatStart)}&" +
						 $"dateTo={UnityWebRequest.EscapeURL(formatEnd)}";

			using (UnityWebRequest request = UnityWebRequest.Get(url))
			{
				string token = PlayerPrefs.GetString("accessToken");
				if (!string.IsNullOrEmpty(token))
				{
					request.SetRequestHeader("Authorization", "Bearer " + token);
				}

				var operation = request.SendWebRequest();
				while (!operation.isDone) await Task.Yield();

				if (request.result == UnityWebRequest.Result.Success)
				{
					_currentAnalytics = JsonConvert.DeserializeObject<ClubAnalyticsDTO>(request.downloadHandler.text);
					RefreshUI();
				}
				else
				{
					pagesContainer.ShowError(Utils.ExtractErrorMessage(request));
				}
			}

			runAnalyticsButton.SetEnabled(true);
			runAnalyticsButton.text = "Провести статистику";
		}

		private void RefreshUI()
		{
			if (_currentAnalytics == null) return;

			if (!_currentAnalytics.GoalkeeperStatistics.Any() && !_currentAnalytics.FieldPlayerStatistics.Any())
			{
				analyticsContainer.Display(false);
				exportButton.Display(false);
				pagesContainer.ShowError("Не знайдено гравців у вибраному діапазоні");
				return;
			}

			analyticsContainer.Display(true);
			exportButton.Display(true);

			fieldPlayersRows.Clear();
			goalkeepersRows.Clear();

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

			foreach (var gk in _currentAnalytics.GoalkeeperStatistics)
			{
				var row = CreateRowContainer();
				row.Add(CreateCell(gk.FullName, 3, TextAnchor.MiddleLeft));
				row.Add(CreateCell(gk.MatchesPlayed.ToString(), 1));
				row.Add(CreateCell(gk.TotalMinutes.ToString(), 1));
				row.Add(CreateCell(gk.GoalsConceded.ToString(), 1));
				row.Add(CreateCell(gk.CleanSheets.ToString(), 1));
				goalkeepersRows.Add(row);
			}

			var sum = _currentAnalytics.ClubStatistics;
			totalGoalsLabel.text = $"Голи (забиті/пропущені): {sum.Goals}/{sum.TotalGoalsConceded}";
			totalAssistsLabel.text = $"Асисти: {sum.Assists}";
			totalCardsLabel.text = $"Картки (ж/ч): {sum.YellowCards}/{sum.RedCards}";
			totalSubsOffLabel.text = $"Виходи з поля: {sum.SubsOffCount}";
			totalCleanSheetsLabel.text = $"Сухі матчі: {sum.CleanSheets}";
		}

		private VisualElement CreateRowContainer()
		{
			var row = new VisualElement();
			row.AddToClassList("table-row");
			row.style.borderBottomColor = new StyleColor(new Color(1f, 1f, 1f, 0.05f));
			return row;
		}

		private Label CreateCell(string text, float flexWeight, TextAnchor align = TextAnchor.MiddleCenter)
		{
			var label = new Label(text);
			label.AddToClassList("white");
			label.style.flexGrow = flexWeight;
			label.style.flexShrink = 1;
			label.style.flexBasis = 0;
			label.style.overflow = Overflow.Hidden;
			label.style.textOverflow = TextOverflow.Ellipsis;
			label.style.whiteSpace = WhiteSpace.NoWrap;
			label.style.unityTextAlign = align;
			return label;
		}

		public void ExportAnalyticsToCSV()
		{
			if (_currentAnalytics == null)
			{
				pagesContainer.ShowError("Немає даних для експорту. Спочатку сформуйте статистику.");
				return;
			}

			try
			{
				StringBuilder sb = new StringBuilder();

				sb.AppendLine($"Аналітика команди за період: {_currentStartDate:dd.MM.yyyy} - {_currentEndDate:dd.MM.yyyy}");
				sb.AppendLine();

				sb.AppendLine("ПОЛЬОВІ ГРАВЦІ");
				sb.AppendLine("Гравець,Матчі,Хвилини,Голи,Паси,Жовті Картки,Червоні Картки");
				foreach (var p in _currentAnalytics.FieldPlayerStatistics)
				{
					string safeName = p.FullName.Contains(",") ? $"\"{p.FullName}\"" : p.FullName;
					sb.AppendLine($"{safeName},{p.MatchesPlayed},{p.TotalMinutes},{p.Goals},{p.Assists},{p.YellowCards},{p.RedCards}");
				}
				sb.AppendLine();

				sb.AppendLine("ВОРОТАРІ");
				sb.AppendLine("Воротар,Матчі,Хвилини,Пропущені Голи,Сухі Матчі");
				foreach (var gk in _currentAnalytics.GoalkeeperStatistics)
				{
					string safeName = gk.FullName.Contains(",") ? $"\"{gk.FullName}\"" : gk.FullName;
					sb.AppendLine($"{safeName},{gk.MatchesPlayed},{gk.TotalMinutes},{gk.GoalsConceded},{gk.CleanSheets}");
				}
				sb.AppendLine();

				sb.AppendLine("ЗАГАЛЬНА СТАТИСТИКА");
				var sum = _currentAnalytics.ClubStatistics;
				sb.AppendLine($"Голи забиті,{sum.Goals}");
				sb.AppendLine($"Голи пропущені,{sum.TotalGoalsConceded}");
				sb.AppendLine($"Асисти,{sum.Assists}");
				sb.AppendLine($"Жовті картки,{sum.YellowCards}");
				sb.AppendLine($"Червоні картки,{sum.RedCards}");
				sb.AppendLine($"Сухі матчі,{sum.CleanSheets}");
				sb.AppendLine($"Заміни,{sum.SubsOffCount}");

				string documentsPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
				string subFolderName = "GoalassoAnalytics";
				string folderPath = Path.Combine(documentsPath, subFolderName);

				if (!Directory.Exists(folderPath))
				{
					Directory.CreateDirectory(folderPath);
				}

				string fileName = $"ClubAnalytics_{_currentStartDate:yyyyMMdd}_{_currentEndDate:yyyyMMdd}.csv";
				string fullPath = Path.Combine(folderPath, fileName);

				File.WriteAllText(fullPath, sb.ToString(), new UTF8Encoding(true));

				pagesContainer.ShowSuccess($"Файл збережено в Documents/{subFolderName}");
			}
			catch (Exception ex)
			{
				Debug.LogError($"Помилка при збереженні CSV: {ex.Message}");
				pagesContainer.ShowError("Не вдалося зберегти CSV файл");
			}
		}
	}
}