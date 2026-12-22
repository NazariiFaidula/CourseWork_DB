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
	public class PendingSquadRequestDTO
	{
		public int RequestId { get; set; }
		public int PlayerId { get; set; }
		public string PlayerName { get; set; }
		public MatchPosition Position { get; set; }
		public MatchPlayerType PlayerType { get; set; }
		public int MatchId { get; set; }
		public string MatchName { get; set; }
		public DateTime MatchPlannedDate { get; set; }
		public SquadPlayerStatus PlayerStatus { get; set; }
	}

	[UxmlElement]
	public partial class AcceptSquadPanel : Panel
	{
		[UxmlAttribute] public VisualTreeAsset PendingPlayerRowTemplate { get; set; }

		private PagesContainer pagesContainer;
		private PanelsContainer panelsContainer;
		private TextField playerSearchField;
		private TextField matchSearchField;
		private Button calendarButton;
		private Button clearDateButton;
		private DatePicker dateFilterCalendar;
		private VisualElement tableHeader;
		private ScrollView pendingPlayersList;
		private Button confirmButton;

		private List<PendingSquadRequestDTO> _pendingRequests = new List<PendingSquadRequestDTO>();
		private DateTime? _selectedDate;
		private bool _isCalendarOpened;

		protected override void InitializeOnce()
		{
			base.InitializeOnce();

			playerSearchField = this.Q<TextField>("PlayerSearchField");
			matchSearchField = this.Q<TextField>("MatchSearchField");
			calendarButton = this.Q<Button>("CalendarButton");
			clearDateButton = this.Q<Button>("ClearDateButton");
			dateFilterCalendar = this.Q<DatePicker>("DateFilterCalendar");
			tableHeader = this.Q<VisualElement>("PendingTableHeader");
			pendingPlayersList = this.Q<ScrollView>("PendingPlayersList");
			pendingPlayersList?.contentViewport?.RegisterCallback<GeometryChangedEvent>(_ => SyncHeaderRightPadding());
			pendingPlayersList?.verticalScroller?.RegisterCallback<GeometryChangedEvent>(_ => SyncHeaderRightPadding());
			confirmButton = this.Q<Button>("ConfirmButton");
			pagesContainer = this.panel.visualTree.Q<PagesContainer>();
			panelsContainer = this.panel.visualTree.Q<PanelsContainer>();

			if (dateFilterCalendar != null)
			{
				dateFilterCalendar.ClickAgainToDeselect = true;
			}

			AssignTabButton("SquadTabButton");
			InitializeEvents();
		}

		protected override async void InitializeStateChildren()
		{
			ClearStateChildren();

			var allRequests = await FetchPendingRequests();
			if (allRequests != null)
			{
				_pendingRequests = allRequests
					.Where(r => r.PlayerStatus != SquadPlayerStatus.Accepted)
					.OrderBy(r => r.MatchPlannedDate)
					.ThenBy(r => r.MatchId)
					.ThenBy(r => r.PlayerName)
					.ToList();
				RefreshUI();
			}
		}

		protected override void ClearStateChildren()
		{
			_pendingRequests?.Clear();
			_selectedDate = null;
			_isCalendarOpened = false;
			playerSearchField?.SetValueWithoutNotify(string.Empty);
			matchSearchField?.SetValueWithoutNotify(string.Empty);
			dateFilterCalendar?.SetValueWithoutNotify(null);
			if (dateFilterCalendar != null)
			{
				dateFilterCalendar.style.display = DisplayStyle.None;
			}
			UpdateDateFilterUI();
			pendingPlayersList?.Clear();
			confirmButton?.SetEnabled(false);
		}

		private void SyncHeaderRightPadding()
		{
			if (tableHeader == null || pendingPlayersList?.contentViewport == null) return;

			float listWidth = pendingPlayersList.resolvedStyle.width;
			float viewportWidth = pendingPlayersList.contentViewport.resolvedStyle.width;
			if (float.IsNaN(listWidth) || float.IsNaN(viewportWidth) || listWidth <= 0f) return;

			float scrollerOffset = Mathf.Max(0f, listWidth - viewportWidth);
			tableHeader.style.paddingRight = 10f + scrollerOffset;
		}

		private void UpdateDateFilterUI()
		{
			var label = calendarButton?.Q<Label>();
			if (label != null)
			{
				label.text = _selectedDate.HasValue ? _selectedDate.Value.ToString("dd.MM.yyyy") : "Усі дати";
			}

			if (clearDateButton != null)
			{
				clearDateButton.style.display = _selectedDate.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
			}
		}

		private void RefreshUI()
		{
			pendingPlayersList.Clear();

			if (_pendingRequests.Count == 0)
			{
				AddEmptyStateLabel("Немає заявок для розгляду.");
				confirmButton.SetEnabled(false);
				return;
			}

			confirmButton.SetEnabled(true);

			string playerQuery = playerSearchField?.value?.Trim() ?? string.Empty;
			string matchQuery = matchSearchField?.value?.Trim() ?? string.Empty;

			IEnumerable<PendingSquadRequestDTO> filtered = _pendingRequests;
			if (!string.IsNullOrEmpty(playerQuery))
			{
				filtered = filtered.Where(r =>
					!string.IsNullOrEmpty(r.PlayerName) &&
					r.PlayerName.Contains(playerQuery, StringComparison.OrdinalIgnoreCase));
			}
			if (!string.IsNullOrEmpty(matchQuery))
			{
				filtered = filtered.Where(r =>
					!string.IsNullOrEmpty(r.MatchName) &&
					r.MatchName.Contains(matchQuery, StringComparison.OrdinalIgnoreCase));
			}
			if (_selectedDate.HasValue)
			{
				DateTime targetDate = _selectedDate.Value.Date;
				filtered = filtered.Where(r =>
					r.MatchPlannedDate != default &&
					r.MatchPlannedDate.ToLocalTime().Date == targetDate);
			}

			var filteredList = filtered
				.OrderBy(r => r.MatchPlannedDate)
				.ThenBy(r => r.MatchId)
				.ThenBy(r => r.PlayerName)
				.ToList();
			if (filteredList.Count == 0)
			{
				AddEmptyStateLabel("Заявок за заданим пошуком не знайдено.");
				return;
			}

			foreach (var request in filteredList)
			{
				RenderPlayerRow(request);
			}
		}

		private void AddEmptyStateLabel(string text)
		{
			var emptyLabel = new Label(text)
			{
				style =
				{
					fontSize = 20,
					marginTop = 20,
					unityTextAlign = TextAnchor.MiddleCenter
				}
			};
			emptyLabel.AddToClassList("white");
			pendingPlayersList.Add(emptyLabel);
		}

		private void RenderPlayerRow(PendingSquadRequestDTO request)
		{
			var row = PendingPlayerRowTemplate.Instantiate();

			var playerNameLabel = row.Q<Label>("PlayerNameLabel");
			var positionLabel = row.Q<Label>("PositionLabel");
			var lineupTypeLabel = row.Q<Label>("LineupTypeLabel");
			var matchDateLabel = row.Q<Label>("MatchDateLabel");
			var matchNameLabel = row.Q<Label>("MatchNameLabel");

			if (playerNameLabel != null) playerNameLabel.text = request.PlayerName;
			if (positionLabel != null) positionLabel.text = request.Position.GetEnumDescription();
			if (lineupTypeLabel != null)
			{
				bool isStarting = request.PlayerType == MatchPlayerType.Starting;
				lineupTypeLabel.text = isStarting ? "Старт." : "Замін.";
				lineupTypeLabel.EnableInClassList("white", true);
			}
			if (matchDateLabel != null)
			{
				matchDateLabel.text = request.MatchPlannedDate != default
					? request.MatchPlannedDate.ToLocalTime().ToString("dd.MM.yyyy HH:mm")
					: string.Empty;
			}
			if (matchNameLabel != null) matchNameLabel.text = request.MatchName;

			int playerId = request.PlayerId;
			var playerButton = row.Q<Button>("PlayerButton");
			if (playerButton != null)
			{
				playerButton.clicked += () =>
				{
					if (playerId > 0)
					{
						panelsContainer?.GoToPanel<PlayerPanel>(playerId);
					}
				};
			}

			int matchId = request.MatchId;
			var matchButton = row.Q<Button>("MatchButton");
			if (matchButton != null)
			{
				matchButton.clicked += () =>
				{
					if (matchId > 0)
					{
						panelsContainer?.GoToPanel<MatchPanel>(matchId);
					}
				};
			}

			var decisionDropdown = row.Q<DropdownField>("DecisionDropdown");
			if (decisionDropdown == null) return;

			decisionDropdown.value = request.PlayerStatus switch
			{
				SquadPlayerStatus.InReview => "У розгляді",
				SquadPlayerStatus.Rejected => "Не підтверджений",
				_ => "Підтверджений"
			};

			decisionDropdown.RegisterValueChangedCallback(evt =>
			{
				request.PlayerStatus = evt.newValue switch
				{
					"У розгляді" => SquadPlayerStatus.InReview,
					"Підтверджений" => SquadPlayerStatus.Accepted,
					"Не підтверджений" => SquadPlayerStatus.Rejected,
					_ => request.PlayerStatus
				};
			});

			pendingPlayersList.Add(row);
		}

		private async Task SubmitDecisions()
		{
			if (_pendingRequests.Count == 0) return;

			confirmButton.SetEnabled(false);

			string url = "https://localhost:7185/goalasso-football/matches/review-squads";
			string jsonData = JsonConvert.SerializeObject(_pendingRequests);

			using (UnityWebRequest request = UnityWebRequest.Post(url, jsonData, "application/json"))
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
					pagesContainer.ShowSuccess("Ваш вибір успішно підтверджено");
					InitializeStateChildren();
				}
				else
				{
					pagesContainer.ShowError(Utils.ExtractErrorMessage(request));
					confirmButton.SetEnabled(true);
				}
			}
		}

		private async Task<List<PendingSquadRequestDTO>> FetchPendingRequests()
		{
			string url = "https://localhost:7185/goalasso-football/matches/pending-squads";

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
					return JsonConvert.DeserializeObject<List<PendingSquadRequestDTO>>(request.downloadHandler.text);
				}

				pagesContainer?.ShowError(Utils.ExtractErrorMessage(request));
				return new List<PendingSquadRequestDTO>();
			}
		}

		protected override void InitializeEvents()
		{
			confirmButton.clicked += async () => await SubmitDecisions();
			playerSearchField?.RegisterValueChangedCallback(_ => RefreshUI());
			matchSearchField?.RegisterValueChangedCallback(_ => RefreshUI());

			if (calendarButton != null && dateFilterCalendar != null)
			{
				calendarButton.clicked += () =>
				{
					_isCalendarOpened = !_isCalendarOpened;
					if (_isCalendarOpened && !_selectedDate.HasValue)
					{
						dateFilterCalendar.CurrentDate = DateTime.Today;
					}
					dateFilterCalendar.style.display = _isCalendarOpened ? DisplayStyle.Flex : DisplayStyle.None;
				};

				dateFilterCalendar.RegisterValueChangedCallback(evt =>
				{
					_selectedDate = evt.newValue.HasValue ? evt.newValue.Value.Date : (DateTime?)null;
					_isCalendarOpened = false;
					dateFilterCalendar.style.display = DisplayStyle.None;
					UpdateDateFilterUI();
					RefreshUI();
				});
			}

			if (clearDateButton != null)
			{
				clearDateButton.clicked += () =>
				{
					_selectedDate = null;
					_isCalendarOpened = false;
					dateFilterCalendar?.SetValueWithoutNotify(null);
					if (dateFilterCalendar != null)
					{
						dateFilterCalendar.style.display = DisplayStyle.None;
					}
					UpdateDateFilterUI();
					RefreshUI();
				};
			}
		}
	}
}