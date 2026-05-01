using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;
using DTO;
using Newtonsoft.Json;
using UnityEngine.Networking;
using System;
using System.Linq;
using OMG.UI.DatePickerUITK;

namespace UIElements
{
	[UxmlElement]
	public partial class MatchSchedulePanel : Panel
	{
		[UxmlAttribute] public VisualTreeAsset ScheduledMatchContainer { get; set; }

		private PagesContainer pagesContainer;
		private PanelsContainer panelsContainer;
		private ScrollView matchesList;
		private Button cancelButton;
		private Button confirmButton;

		private List<ProposedMatchDTO> _scheduledMatches = new List<ProposedMatchDTO>();
		private LeagueCreateRequest _league;

		protected override void InitializeOnce()
		{
			base.InitializeOnce();

			pagesContainer = this.panel.visualTree.Q<PagesContainer>();
			panelsContainer = this.panel.visualTree.Q<PanelsContainer>();
			matchesList = this.Q<ScrollView>("MatchesList");
			cancelButton = this.Q<Button>("CancelButton");
			confirmButton = this.Q<Button>("ConfirmScheduleButton");

			InitializeEvents();
		}

		public override void ClearState()
		{
			_scheduledMatches.Clear();
			matchesList.Clear();
		}

		public void SetSchedule(LeagueCreateRequest league)
		{
			_league = league;
			_scheduledMatches = league.ApprovedMatches;
			_scheduledMatches.Reverse();
			RefreshUI();
		}

		private void RefreshUI()
		{
			matchesList.Clear();

			if (_scheduledMatches.Count == 0) return;

			// Групуємо матчі по датах, щоб візуально відокремити тури (опціонально)
			for (int i = 0; i < _scheduledMatches.Count; i++)
			{
				var match = _scheduledMatches[i];
				var matchElement = ScheduledMatchContainer.CloneTree();

				// Пошук елементів у шаблоні
				var roundLabel = matchElement.Q<Label>("RoundLabel");
				var homeLabel = matchElement.Q<Label>("HomeClubLabel");
				var awayLabel = matchElement.Q<Label>("AwayClubLabel");
				var dateButton = matchElement.Q<Button>("StartDateButton");
				var dateLabel = dateButton.Q<Label>();
				var datePicker = matchElement.Q<DatePicker>("StartDateCalendar");
				var hourField = matchElement.Q<IntegerField>("HourField");
				var minuteField = matchElement.Q<IntegerField>("MinuteField");

				// Заповнення даних
				roundLabel.text = $"Тур {match.Round}";
				homeLabel.text = match.HomeClubName;
				awayLabel.text = match.AwayClubName;

				// Дата та час
				dateLabel.text = match.MatchDate.ToString("dd.MM.yyyy");
				hourField.value = match.MatchDate.Hour;
				minuteField.value = match.MatchDate.Minute;

				// Події для редагування дати
				dateButton.clicked += () => {
					datePicker.style.display = datePicker.style.display == DisplayStyle.Flex ? DisplayStyle.None : DisplayStyle.Flex;
				};

				datePicker.RegisterValueChangedCallback((newDate) => {
					match.MatchDate = new DateTime(newDate.newValue.Value.Year, newDate.newValue.Value.Month, newDate.newValue.Value.Day, match.MatchDate.Hour, match.MatchDate.Minute, 0);
					dateLabel.text = newDate.newValue.Value.ToString("dd.MM.yyyy");
					datePicker.style.display = DisplayStyle.None;
				});

				// Події для редагування часу
				hourField.RegisterValueChangedCallback(evt => {
					int h = Mathf.Clamp(evt.newValue, 0, 23);
					hourField.SetValueWithoutNotify(h);
					match.MatchDate = new DateTime(match.MatchDate.Year, match.MatchDate.Month, match.MatchDate.Day, h, match.MatchDate.Minute, 0);
				});

				minuteField.RegisterValueChangedCallback(evt => {
					int m = Mathf.Clamp(evt.newValue, 0, 59);
					minuteField.SetValueWithoutNotify(m);
					match.MatchDate = new DateTime(match.MatchDate.Year, match.MatchDate.Month, match.MatchDate.Day, match.MatchDate.Hour, m, 0);
				});

				matchesList.Add(matchElement);

				if(i < _scheduledMatches.Count - 1)
				{
					matchesList.Add(Utils.CreateGap(GapDirection.Vertical, 20));
				}
			}
		}

		private async Task ConfirmSchedule()
		{
			// Використовуємо правильний URL для фінального створення ліги з розкладом
			string url = "https://localhost:7185/goalasso-football/leagues/finalize-create-league";

			// На сервері цей метод очікує LeagueCreateDTO (назва, дати, ID клубів + затверджені матчі)
			string jsonData = JsonConvert.SerializeObject(_league);

			using (UnityWebRequest request = new UnityWebRequest(url, "POST"))
			{
				byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonData);
				request.uploadHandler = new UploadHandlerRaw(bodyRaw);
				request.downloadHandler = new DownloadHandlerBuffer();
				request.SetRequestHeader("Content-Type", "application/json");

				// Додаємо Bearer токен із PlayerPrefs
				string token = PlayerPrefs.GetString("accessToken");
				if (!string.IsNullOrEmpty(token))
				{
					request.SetRequestHeader("Authorization", "Bearer " + token);
				}

				var operation = request.SendWebRequest();
				while (!operation.isDone) await Task.Yield();

				if (request.result == UnityWebRequest.Result.Success)
				{
					// Повертаємось на головну сторінку або в список ліг
					panelsContainer.GoBack(true);
				}
				else
				{
					// Виводимо конкретну помилку валідації від сервера
					pagesContainer.ShowError(request.downloadHandler == null || string.IsNullOrEmpty(request.downloadHandler.text) ? request.error : request.downloadHandler.text);
				}
			}
		}

		protected override void InitializeEvents()
		{
			cancelButton.clicked += () =>
			{
				panelsContainer.GoBack(false);
			};

			confirmButton.clicked += async () => await ConfirmSchedule();
		}

		protected override void InitializeStateChildren()
		{
			
		}
	}
}