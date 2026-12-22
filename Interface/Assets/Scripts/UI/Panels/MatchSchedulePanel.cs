using DTO;
using Newtonsoft.Json;
using OMG.UI.DatePickerUITK;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;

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
		private readonly Dictionary<string, Task<Texture2D>> _logoTasks = new Dictionary<string, Task<Texture2D>>();
		private int _renderVersion;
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

		protected override void ClearStateChildren()
		{
			_renderVersion++;
			_logoTasks.Clear();
			_scheduledMatches.Clear();
			matchesList.Clear();
		}

		public void SetSchedule(LeagueCreateRequest league)
		{
			_league = league;
			_scheduledMatches = league.ApprovedMatches != null
				? league.ApprovedMatches.AsEnumerable().Reverse().ToList()
				: new List<ProposedMatchDTO>();
			RefreshUI();
		}

		private void RefreshUI()
		{
			int renderVersion = ++_renderVersion;
			_logoTasks.Clear();
			matchesList.Clear();

			if (_scheduledMatches.Count == 0) return;

			for (int i = 0; i < _scheduledMatches.Count; i++)
			{
				var match = _scheduledMatches[i];
				var matchElement = ScheduledMatchContainer.CloneTree();

				var roundLabel = matchElement.Q<Label>("RoundLabel");
				var homeLabel = matchElement.Q<Label>("HomeClubLabel");
				var awayLabel = matchElement.Q<Label>("AwayClubLabel");
				var homeLogoImage = matchElement.Q<Image>("HomeLogoImage");
				var awayLogoImage = matchElement.Q<Image>("AwayLogoImage");
				var dateButton = matchElement.Q<Button>("StartDateButton");
				var dateLabel = dateButton.Q<Label>();
				var datePicker = matchElement.Q<DatePicker>("StartDateCalendar");
				var hourField = matchElement.Q<IntegerField>("HourField");
				var minuteField = matchElement.Q<IntegerField>("MinuteField");

				roundLabel.text = $"Тур {match.Round}";
				homeLabel.text = match.HomeClubName;
				awayLabel.text = match.AwayClubName;
				ApplyClubLogo(homeLogoImage, match.HomeClubLogo, renderVersion);
				ApplyClubLogo(awayLogoImage, match.AwayClubLogo, renderVersion);

				DateTime localDate = match.PlannedDate.ToLocalTime();

				dateLabel.text = localDate.ToString("dd.MM.yyyy");
				datePicker.ClickAgainToDeselect = false;
				datePicker.value = localDate.Date;

				Utils.ConfigureDigitsOnly(hourField, maxLength: 2, formatString: "00");
				Utils.ConfigureDigitsOnly(minuteField, maxLength: 2, formatString: "00");
				hourField.SetValueWithoutNotify(localDate.Hour);
				minuteField.SetValueWithoutNotify(localDate.Minute);

				dateButton.clicked += () =>
				{
					datePicker.style.display = datePicker.style.display == DisplayStyle.Flex
						? DisplayStyle.None
						: DisplayStyle.Flex;
				};

				datePicker.RegisterValueChangedCallback(newDate =>
				{
					if (!newDate.newValue.HasValue) return;

					DateTime currentLocal = match.PlannedDate.ToLocalTime();
					DateTime picked = newDate.newValue.Value;
					DateTime updatedLocal = new DateTime(picked.Year, picked.Month, picked.Day, currentLocal.Hour, currentLocal.Minute, 0, DateTimeKind.Local);
					match.PlannedDate = updatedLocal.ToUniversalTime();

					dateLabel.text = updatedLocal.ToString("dd.MM.yyyy");
					datePicker.style.display = DisplayStyle.None;
				});

				hourField.RegisterValueChangedCallback(evt =>
				{
					int h = Mathf.Clamp(evt.newValue, 0, 23);
					hourField.SetValueWithoutNotify(h);

					DateTime currentLocal = match.PlannedDate.ToLocalTime();
					DateTime updatedLocal = new DateTime(currentLocal.Year, currentLocal.Month, currentLocal.Day, h, currentLocal.Minute, 0, DateTimeKind.Local);
					match.PlannedDate = updatedLocal.ToUniversalTime();
				});

				minuteField.RegisterValueChangedCallback(evt =>
				{
					int m = Mathf.Clamp(evt.newValue, 0, 59);
					minuteField.SetValueWithoutNotify(m);

					DateTime currentLocal = match.PlannedDate.ToLocalTime();
					DateTime updatedLocal = new DateTime(currentLocal.Year, currentLocal.Month, currentLocal.Day, currentLocal.Hour, m, 0, DateTimeKind.Local);
					match.PlannedDate = updatedLocal.ToUniversalTime();
				});

				matchesList.Add(matchElement);

				if (i < _scheduledMatches.Count - 1)
				{
					matchesList.Add(Utils.CreateGap(GapDirection.Vertical, 20));
				}
			}
		}

		private async void ApplyClubLogo(Image targetImage, string url, int renderVersion)
		{
			if (targetImage == null || string.IsNullOrWhiteSpace(url)) return;

			Texture2D fallbackLogo = targetImage.image as Texture2D;
			if (!_logoTasks.TryGetValue(url, out Task<Texture2D> loadTask))
			{
				loadTask = LoadTextureAsync(url);
				_logoTasks[url] = loadTask;
			}

			Texture2D texture = await loadTask;
			if (renderVersion != _renderVersion) return;

			targetImage.image = texture != null ? texture : fallbackLogo;
		}

		private static async Task<Texture2D> LoadTextureAsync(string url)
		{
			using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(url))
			{
				var operation = request.SendWebRequest();
				while (!operation.isDone) await Task.Yield();

				if (request.result == UnityWebRequest.Result.Success)
				{
					return DownloadHandlerTexture.GetContent(request);
				}

				return null;
			}
		}

		private async Task ConfirmSchedule()
		{
			if (_league == null || _league.ApprovedMatches == null || _league.ApprovedMatches.Count == 0)
			{
				pagesContainer.ShowError("Розклад не сформовано.");
				return;
			}

			if (_league.LogoFileBytes == null || _league.LogoFileBytes.Length == 0)
			{
				pagesContainer.ShowError("Будь ласка, завантажте логотип ліги");
				return;
			}

			confirmButton.SetEnabled(false);

			string url = "https://localhost:7185/goalasso-football/leagues/finalize-create-league";
			string jsonData = JsonConvert.SerializeObject(_league);

			List<IMultipartFormSection> formData = new List<IMultipartFormSection>
			{
				new MultipartFormDataSection("PayloadJson", jsonData)
			};

			if (_league.LogoFileBytes != null && _league.LogoFileBytes.Length > 0)
			{
				string fileName = string.IsNullOrEmpty(_league.LogoFileName) ? "league_logo.png" : _league.LogoFileName;
				formData.Add(new MultipartFormFileSection("LogoFile", _league.LogoFileBytes, fileName, "image/png"));
			}

			using (UnityWebRequest request = UnityWebRequest.Post(url, formData))
			{
				Utils.AttachBearerToken(request);

				var operation = request.SendWebRequest();
				while (!operation.isDone) await Task.Yield();

				if (request.result == UnityWebRequest.Result.Success)
				{
					pagesContainer.ShowSuccess("Лігу та розклад успішно створено");
					panelsContainer.GoBack(true);
				}
				else
				{
					pagesContainer.ShowError(Utils.ExtractErrorMessage(request));
				}
			}

			confirmButton.SetEnabled(true);
		}

		protected override void InitializeEvents()
		{
			cancelButton.clicked += () => panelsContainer.GoBack(false);
			confirmButton.clicked += async () => await ConfirmSchedule();
		}

		protected override void InitializeStateChildren() { }
	}
}