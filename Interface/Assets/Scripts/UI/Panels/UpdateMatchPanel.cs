using DTO;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;

namespace UIElements
{
	public class MatchContextDTO
	{
		public int HomeClubId { get; set; }
		public string HomeClubName { get; set; }
		public int AwayClubId { get; set; }
		public string AwayClubName { get; set; }
		public MatchStatus MatchStatus { get; set; }
		public DateTime? FirstHalfStartedAt { get; set; }
		public DateTime? HalfTimeStartedAt { get; set; }
		public DateTime? SecondHalfStartedAt { get; set; }
		public DateTime? FinishedAt { get; set; }
	}

	public class SquadPlayerMatchDTO
	{
		public int SquadPlayerId { get; set; }
		public string FullName { get; set; }
		public int ShirtNumber { get; set; }
		public bool IsOnField { get; set; }
		public MatchPosition Position { get; set; }
		public MatchPlayerType PlayerType { get; set; }
	}

	public class GoalCreateDTO
	{
		public int MatchId { get; set; }
		public int ScorerSquadPlayerId { get; set; }
		public int? AssisterSquadPlayerId { get; set; }
		public GoalType GoalType { get; set; }
		public short Minute { get; set; }
		public short? AddedMinute { get; set; }
	}

	public class CardCreateDTO
	{
		public int MatchId { get; set; }
		public int ReceiverSquadPlayerId { get; set; }
		public CardType CardType { get; set; }
		public string Reason { get; set; }
		public short Minute { get; set; }
		public short? AddedMinute { get; set; }
	}

	public class SubstitutionCreateDTO
	{
		public int MatchId { get; set; }
		public int SubbedOffSquadPlayerId { get; set; }
		public int SubbedOnSquadPlayerId { get; set; }
		public short Minute { get; set; }
		public short? AddedMinute { get; set; }
	}

	[UxmlElement]
	public partial class UpdateMatchPanel : EntityPanel
	{
		private const string DefaultChoice = "Виберіть...";
		private PagesContainer pagesContainer;
		private PanelsContainer panelsContainer;

		private DropdownField eventTypeDropdown;
		private DropdownField teamDropdown;
		private TextField mainPlayerSearch;
		private ListView mainPlayerList;
		private int? selectedMainSquadPlayerId;

		private IntegerField minuteField;
		private IntegerField addedMinuteField;

		private VisualElement goalExtra, cardExtra, subExtra;
		private TextField assistantSearch, cardReasonField, subInSearch;
		private ListView assistantList, subInList;
		private int? selectedAssistantId, selectedSubInId;

		private Button saveButton, cancelButton;

		private int _currentMatchId;
		private MatchContextDTO _matchContext;
		private string _homeName, _awayName;
		private int _homeId, _awayId;

		private List<SquadPlayerMatchDTO> _homeSquad = new();
		private List<SquadPlayerMatchDTO> _awaySquad = new();

		private List<SquadPlayerMatchDTO> _filteredMain = new();
		private List<SquadPlayerMatchDTO> _filteredAssistant = new();
		private List<SquadPlayerMatchDTO> _filteredSubIn = new();

		protected override void InitializeOnce()
		{
			base.InitializeOnce();
			pagesContainer = this.panel.visualTree.Q<PagesContainer>();
			panelsContainer = this.panel.visualTree.Q<PanelsContainer>();

			eventTypeDropdown = this.Q<DropdownField>("EventTypeDropdown");
			teamDropdown = this.Q<DropdownField>("TeamDropdown");
			mainPlayerSearch = this.Q<TextField>("MainPlayerSearchField");
			mainPlayerList = this.Q<ListView>("MainPlayerListView");

			minuteField = this.Q<IntegerField>("MinuteField");
			addedMinuteField = this.Q<IntegerField>("AddedMinuteField");
			Utils.ConfigureDigitsOnly(minuteField, maxLength: 2);
			Utils.ConfigureDigitsOnly(addedMinuteField);

			goalExtra = this.Q<VisualElement>("GoalExtraFields");
			assistantSearch = this.Q<TextField>("AssistantPlayerSearchField");
			assistantList = this.Q<ListView>("AssistantPlayerListView");

			cardExtra = this.Q<VisualElement>("CardExtraFields");
			cardReasonField = this.Q<TextField>("CardReasonField");

			subExtra = this.Q<VisualElement>("SubstitutionExtraFields");
			subInSearch = this.Q<TextField>("SubInPlayerSearchField");
			subInList = this.Q<ListView>("SubInListView");

			saveButton = this.Q<Button>("SaveEventButton");
			cancelButton = this.Q<Button>("CancelButton");

			eventTypeDropdown.choices = new List<string> { DefaultChoice, "Гол", "Пенальті", "Автогол", "Жовта картка", "Червона картка", "Заміна" };

			SetupListViews();
			InitializeEvents();
			UpdateAddedMinuteFieldState(minuteField != null ? minuteField.value : 1);
			UpdatePlayerSearchAccess();
		}

		public override async void InitializeEntity(int matchId)
		{
			_currentMatchId = matchId;
			ClearStateChildren();
			await LoadMatchContext(matchId);
		}

		protected override void InitializeEvents()
		{
			eventTypeDropdown.RegisterValueChangedCallback(evt => UpdateUIForEventType(evt.newValue));

			teamDropdown.RegisterValueChangedCallback(_ =>
			{
				selectedMainSquadPlayerId = null;
				selectedAssistantId = null;
				selectedSubInId = null;
				_filteredMain.Clear();
				_filteredAssistant.Clear();
				_filteredSubIn.Clear();
				mainPlayerSearch.SetValueWithoutNotify(string.Empty);
				assistantSearch.SetValueWithoutNotify(string.Empty);
				subInSearch.SetValueWithoutNotify(string.Empty);
				mainPlayerList.ClearSelection();
				assistantList.ClearSelection();
				subInList.ClearSelection();
				mainPlayerList.Rebuild();
				assistantList.Rebuild();
				subInList.Rebuild();
				mainPlayerList.Display(false);
				assistantList.Display(false);
				subInList.Display(false);
				UpdatePlayerSearchAccess();
			});

			mainPlayerSearch.RegisterValueChangedCallback(evt =>
			{
				FilterSquad(evt.newValue, GetActiveSquad(), mainPlayerList, _filteredMain, ref selectedMainSquadPlayerId);
				UpdatePlayerSearchAccess();
			});

			assistantSearch.RegisterValueChangedCallback(evt =>
				FilterSquad(evt.newValue, GetActiveSquad(), assistantList, _filteredAssistant, ref selectedAssistantId));

			subInSearch.RegisterValueChangedCallback(evt =>
				FilterSquad(evt.newValue, GetActiveSquad(), subInList, _filteredSubIn, ref selectedSubInId));

			saveButton.clicked += async () => await HandleSave();
			cancelButton.clicked += () => panelsContainer.GoBack();

			if (minuteField != null)
			{
				minuteField.RegisterValueChangedCallback(evt => UpdateAddedMinuteFieldState(evt.newValue));
			}
		}

		private void UpdateAddedMinuteFieldState(int minute)
		{
			if (addedMinuteField == null) return;

			bool isStoppageMinute = minute == 45 || minute == 90;
			addedMinuteField.SetEnabled(isStoppageMinute);
			if (!isStoppageMinute)
			{
				addedMinuteField.SetValueWithoutNotify(0);
			}
		}

		private List<SquadPlayerMatchDTO> GetActiveSquad()
		{
			if (teamDropdown.value == _homeName) return _homeSquad;
			if (teamDropdown.value == _awayName) return _awaySquad;
			return new List<SquadPlayerMatchDTO>();
		}

		private void UpdatePlayerSearchAccess()
		{
			bool hasTeam = teamDropdown != null
				&& !string.IsNullOrEmpty(teamDropdown.value)
				&& teamDropdown.value != DefaultChoice;

			mainPlayerSearch?.SetEnabled(hasTeam);
			subInSearch?.SetEnabled(hasTeam);
			assistantSearch?.SetEnabled(hasTeam && selectedMainSquadPlayerId.HasValue);

			if (!hasTeam)
			{
				selectedMainSquadPlayerId = null;
				mainPlayerSearch?.SetValueWithoutNotify(string.Empty);
				mainPlayerList?.ClearSelection();
				mainPlayerList?.Display(false);

				selectedSubInId = null;
				subInSearch?.SetValueWithoutNotify(string.Empty);
				subInList?.ClearSelection();
				subInList?.Display(false);
			}

			if (!hasTeam || !selectedMainSquadPlayerId.HasValue)
			{
				selectedAssistantId = null;
				assistantSearch?.SetValueWithoutNotify(string.Empty);
				assistantList?.ClearSelection();
				assistantList?.Display(false);
			}
		}

		private void UpdateUIForEventType(string type)
		{
			bool isGoal = type == "Гол" || type == "Пенальті" || type == "Автогол";
			goalExtra.Display(type == "Гол");
			cardExtra.Display(type == "Жовта картка" || type == "Червона картка");
			subExtra.Display(type == "Заміна");

			if (!isGoal)
			{
				selectedAssistantId = null;
				assistantSearch?.SetValueWithoutNotify(string.Empty);
			}
		}

		private void SetupListViews()
		{
			Action<ListView, List<SquadPlayerMatchDTO>, Action<SquadPlayerMatchDTO>> setup = (list, source, onSelect) =>
			{
				list.itemsSource = source;
				list.makeItem = () => new Label { style = { color = Color.white, paddingLeft = 12, height = 40, justifyContent = Justify.Center, fontSize = 22 } };
				list.bindItem = (el, i) =>
				{
					if (i < source.Count)
						(el as Label).text = $"{source[i].ShirtNumber}. {source[i].FullName} ({source[i].Position.GetEnumDescription()}, {source[i].PlayerType.GetEnumDescription()})";
				};
				list.selectionChanged += (objs) =>
				{
					if (objs.Any()) onSelect(objs.First() as SquadPlayerMatchDTO);
				};
			};

			setup(mainPlayerList, _filteredMain, p =>
			{
				selectedMainSquadPlayerId = p.SquadPlayerId;
				mainPlayerSearch.SetValueWithoutNotify(p.FullName);
				mainPlayerList.Display(false);
				UpdatePlayerSearchAccess();
			});
			setup(assistantList, _filteredAssistant, p => { selectedAssistantId = p.SquadPlayerId; assistantSearch.SetValueWithoutNotify(p.FullName); assistantList.Display(false); });
			setup(subInList, _filteredSubIn, p => { selectedSubInId = p.SquadPlayerId; subInSearch.SetValueWithoutNotify(p.FullName); subInList.Display(false); });
		}

		private void FilterSquad(string term, List<SquadPlayerMatchDTO> source, ListView list, List<SquadPlayerMatchDTO> targetList, ref int? targetId)
		{
			targetId = null;
			targetList.Clear();
			if (!string.IsNullOrEmpty(term) && term.Length >= 1)
			{
				targetList.AddRange(source.Where(p => p.FullName.Contains(term, StringComparison.OrdinalIgnoreCase)));
			}
			list.ClearSelection();
			list.Rebuild();
			list.Display(targetList.Count > 0);
		}

		private async Task HandleSave()
		{
			if (!Validate()) return;

			string type = eventTypeDropdown.value;
			bool success = false;

			if (type == "Гол" || type == "Пенальті" || type == "Автогол")
				success = await SendGoal();
			else if (type == "Жовта картка" || type == "Червона картка")
				success = await SendCard();
			else if (type == "Заміна")
				success = await SendSubstitution();

			if (success)
			{
				pagesContainer?.ShowSuccess("Подію матчу успішно додано");
				panelsContainer.GoBack();
			}
		}

		private short GetMinute() => (short)minuteField.value;

		private short? GetAddedMinute() =>
			addedMinuteField != null && addedMinuteField.value > 0
				? (short?)addedMinuteField.value
				: null;

		private async Task<bool> SendGoal()
		{
			var dto = new GoalCreateDTO
			{
				MatchId = _currentMatchId,
				ScorerSquadPlayerId = selectedMainSquadPlayerId.Value,
				AssisterSquadPlayerId = eventTypeDropdown.value == "Гол" ? selectedAssistantId : null,
				GoalType = eventTypeDropdown.value switch
				{
					"Пенальті" => GoalType.Penalty,
					"Автогол" => GoalType.OwnGoal,
					_ => GoalType.Normal
				},
				Minute = GetMinute(),
				AddedMinute = GetAddedMinute()
			};
			return await PostEvent("goals", dto);
		}

		private async Task<bool> SendCard()
		{
			var dto = new CardCreateDTO
			{
				MatchId = _currentMatchId,
				ReceiverSquadPlayerId = selectedMainSquadPlayerId.Value,
				CardType = eventTypeDropdown.value == "Жовта картка" ? CardType.Yellow : CardType.Red,
				Reason = cardReasonField.value.Trim(),
				Minute = GetMinute(),
				AddedMinute = GetAddedMinute()
			};
			return await PostEvent("cards", dto);
		}

		private async Task<bool> SendSubstitution()
		{
			var dto = new SubstitutionCreateDTO
			{
				MatchId = _currentMatchId,
				SubbedOffSquadPlayerId = selectedMainSquadPlayerId.Value,
				SubbedOnSquadPlayerId = selectedSubInId.Value,
				Minute = GetMinute(),
				AddedMinute = GetAddedMinute()
			};
			return await PostEvent("substitutions", dto);
		}

		private async Task<bool> PostEvent(string endpoint, object data)
		{
			string url = $"https://localhost:7185/goalasso-football/matches/{_currentMatchId}/{endpoint}";
			string json = JsonConvert.SerializeObject(data);

			using UnityWebRequest req = new UnityWebRequest(url, "POST");
			byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(json);
			req.uploadHandler = new UploadHandlerRaw(bodyRaw);
			req.downloadHandler = new DownloadHandlerBuffer();
			req.SetRequestHeader("Content-Type", "application/json");
			req.SetRequestHeader("Authorization", "Bearer " + PlayerPrefs.GetString("accessToken"));

			await req.SendWebRequest();

			if (req.result != UnityWebRequest.Result.Success)
			{
				pagesContainer?.ShowError(Utils.ExtractErrorMessage(req));
				return false;
			}
			return true;
		}

		private async Task LoadMatchContext(int matchId)
		{
			string url = $"https://localhost:7185/goalasso-football/matches/{matchId}/context";
			using UnityWebRequest req = UnityWebRequest.Get(url);
			req.SetRequestHeader("Authorization", "Bearer " + PlayerPrefs.GetString("accessToken"));

			await req.SendWebRequest();

			if (req.result == UnityWebRequest.Result.Success)
			{
				_matchContext = JsonConvert.DeserializeObject<MatchContextDTO>(req.downloadHandler.text);
				_homeId = _matchContext.HomeClubId;
				_homeName = _matchContext.HomeClubName;
				_awayId = _matchContext.AwayClubId;
				_awayName = _matchContext.AwayClubName;

				teamDropdown.choices = new List<string> { DefaultChoice, _homeName, _awayName };
				teamDropdown.SetValueWithoutNotify(DefaultChoice);
				UpdatePlayerSearchAccess();

				InitializeDefaultMinuteFromContext();
				await LoadSquads();
			}
			else
			{
				pagesContainer?.ShowError("Не вдалося завантажити контекст матчу");
			}
		}

		private void InitializeDefaultMinuteFromContext()
		{
			if (_matchContext == null || minuteField == null) return;

			int defaultMinute;
			if (_matchContext.MatchStatus == MatchStatus.FirstHalf && _matchContext.FirstHalfStartedAt.HasValue)
			{
				int elapsed = Math.Max(1, (int)Math.Ceiling((DateTime.UtcNow - _matchContext.FirstHalfStartedAt.Value.ToUniversalTime()).TotalMinutes));
				defaultMinute = Math.Min(45, elapsed);
			}
			else if (_matchContext.MatchStatus == MatchStatus.HalfTime)
			{
				defaultMinute = 45;
			}
			else if (_matchContext.MatchStatus == MatchStatus.SecondHalf)
			{
				if (_matchContext.SecondHalfStartedAt.HasValue)
				{
					int elapsed = Math.Max(1, (int)Math.Ceiling((DateTime.UtcNow - _matchContext.SecondHalfStartedAt.Value.ToUniversalTime()).TotalMinutes));
					defaultMinute = Math.Min(90, 45 + elapsed);
				}
				else
				{
					defaultMinute = 46;
				}
			}
			else if (_matchContext.MatchStatus == MatchStatus.Finished)
			{
				defaultMinute = _matchContext.SecondHalfStartedAt.HasValue ? 90 : 45;
			}
			else
			{
				defaultMinute = 1;
			}

			minuteField.SetValueWithoutNotify(defaultMinute);
			UpdateAddedMinuteFieldState(defaultMinute);
		}

		private async Task LoadSquads()
		{
			_homeSquad = await FetchSquad(_homeId);
			_awaySquad = await FetchSquad(_awayId);
		}

		private async Task<List<SquadPlayerMatchDTO>> FetchSquad(int clubId)
		{
			string url = $"https://localhost:7185/goalasso-football/matches/{_currentMatchId}/squad/{clubId}";
			using UnityWebRequest req = UnityWebRequest.Get(url);
			req.SetRequestHeader("Authorization", "Bearer " + PlayerPrefs.GetString("accessToken"));

			await req.SendWebRequest();
			return req.result == UnityWebRequest.Result.Success
				? JsonConvert.DeserializeObject<List<SquadPlayerMatchDTO>>(req.downloadHandler.text)
				: new List<SquadPlayerMatchDTO>();
		}

		private bool Validate()
		{
			if (eventTypeDropdown.value == DefaultChoice)
			{
				pagesContainer?.ShowError("Оберіть тип події");
				return false;
			}

			if (teamDropdown.value == DefaultChoice)
			{
				pagesContainer?.ShowError("Оберіть команду");
				return false;
			}

			if (selectedMainSquadPlayerId == null)
			{
				pagesContainer?.ShowError("Оберіть основного гравця зі списку");
				return false;
			}

			int min = minuteField.value;
			if (min < 1 || min > 90)
			{
				pagesContainer?.ShowError("Хвилина матчу має бути в межах від 1 до 90");
				return false;
			}

			int added = addedMinuteField != null ? addedMinuteField.value : 0;
			if (added < 0)
			{
				pagesContainer?.ShowError("Додана хвилина не може бути від'ємною");
				return false;
			}

			if (added > 0 && min != 45 && min != 90)
			{
				pagesContainer?.ShowError("Компенсований час дозволений лише на 45-й або 90-й хвилині");
				return false;
			}

			if (_matchContext != null)
			{
				string timeError = ValidateMatchContextTime(min, added);
				if (timeError != null)
				{
					pagesContainer?.ShowError(timeError);
					return false;
				}
			}

			if (goalExtra.resolvedStyle.display == DisplayStyle.Flex &&
				selectedAssistantId.HasValue &&
				selectedAssistantId.Value == selectedMainSquadPlayerId.Value)
			{
				pagesContainer?.ShowError("Гравець не може асистувати сам собі");
				return false;
			}

			if (cardExtra.resolvedStyle.display == DisplayStyle.Flex && string.IsNullOrWhiteSpace(cardReasonField.value))
			{
				pagesContainer?.ShowError("Вкажіть причину картки");
				return false;
			}

			if (subExtra.resolvedStyle.display == DisplayStyle.Flex)
			{
				if (selectedSubInId == null)
				{
					pagesContainer?.ShowError("Оберіть гравця, який виходить на заміну");
					return false;
				}

				if (selectedSubInId.Value == selectedMainSquadPlayerId.Value)
				{
					pagesContainer?.ShowError("Гравець не може замінити самого себе");
					return false;
				}

				var subInPlayer = GetActiveSquad().FirstOrDefault(p => p.SquadPlayerId == selectedSubInId.Value);
				if (subInPlayer != null && subInPlayer.PlayerType != MatchPlayerType.Substitute)
				{
					pagesContainer?.ShowError("На заміну може вийти лише гравець зі статусом \"На заміні\"");
					return false;
				}
			}

			return true;
		}

		private string ValidateMatchContextTime(int minute, int addedMinute)
		{
			if (_matchContext.MatchStatus == MatchStatus.Scheduled)
			{
				return "Події матчу не можна додавати до початку матчу";
			}

			if (minute <= 45)
			{
				if (!_matchContext.FirstHalfStartedAt.HasValue)
				{
					return "Неможливо додати подію 1-го тайму, оскільки 1-й тайм не відбувся";
				}

				DateTime firstHalfEnd = _matchContext.HalfTimeStartedAt
					?? _matchContext.SecondHalfStartedAt
					?? _matchContext.FinishedAt
					?? DateTime.UtcNow;

				return ValidateHalfWindow(
					minute,
					addedMinute,
					baseMinute: 0,
					limitMinute: 45,
					halfLabel: "1-го тайму",
					halfStart: _matchContext.FirstHalfStartedAt.Value,
					halfEnd: firstHalfEnd,
					isLiveHalf: _matchContext.MatchStatus == MatchStatus.FirstHalf);
			}

			if (_matchContext.MatchStatus == MatchStatus.FirstHalf || _matchContext.MatchStatus == MatchStatus.HalfTime)
			{
				return "Події 2-го тайму можна додавати лише після початку 2-го тайму";
			}

			if (!_matchContext.SecondHalfStartedAt.HasValue)
			{
				return "Неможливо додати подію 2-го тайму, оскільки 2-й тайм не відбувся";
			}

			DateTime secondHalfEnd = _matchContext.FinishedAt ?? DateTime.UtcNow;
			return ValidateHalfWindow(
				minute,
				addedMinute,
				baseMinute: 45,
				limitMinute: 90,
				halfLabel: "2-го тайму",
				halfStart: _matchContext.SecondHalfStartedAt.Value,
				halfEnd: secondHalfEnd,
				isLiveHalf: _matchContext.MatchStatus == MatchStatus.SecondHalf);
		}

		private static string ValidateHalfWindow(
			int minute,
			int addedMinute,
			int baseMinute,
			int limitMinute,
			string halfLabel,
			DateTime halfStart,
			DateTime halfEnd,
			bool isLiveHalf)
		{
			int elapsed = Math.Max(1, (int)Math.Ceiling((halfEnd.ToUniversalTime() - halfStart.ToUniversalTime()).TotalMinutes));
			int currentTotal = baseMinute + elapsed;

			if (isLiveHalf)
			{
				if (currentTotal <= limitMinute)
				{
					if (minute > currentTotal || (minute == limitMinute && addedMinute > 0))
					{
						return $"Не можна вибрати час матчу, який ще не настав (зараз триває {currentTotal}-а хвилина)";
					}
				}
				else
				{
					int maxAdded = currentTotal - limitMinute;
					if (minute == limitMinute && addedMinute > maxAdded)
					{
						return $"Не можна вибрати час матчу, який ще не настав (зараз {limitMinute}+{maxAdded}' хвилина)";
					}
				}
			}
			else if (minute == limitMinute && addedMinute > 0)
			{
				int maxAdded = Math.Max(0, currentTotal - limitMinute);
				if (addedMinute > maxAdded)
				{
					return maxAdded == 0
						? $"У {halfLabel} не було компенсованого часу"
						: $"Компенсований час {halfLabel} не може перевищувати {maxAdded} хв";
				}
			}

			return null;
		}

		protected override void ClearStateChildren()
		{
			_matchContext = null;
			_homeSquad.Clear();
			_awaySquad.Clear();
			selectedMainSquadPlayerId = null;
			selectedAssistantId = null;
			selectedSubInId = null;
			_filteredMain?.Clear();
			_filteredAssistant?.Clear();
			_filteredSubIn?.Clear();

			mainPlayerList?.ClearSelection();
			assistantList?.ClearSelection();
			subInList?.ClearSelection();
			mainPlayerList?.Rebuild();
			assistantList?.Rebuild();
			subInList?.Rebuild();

			mainPlayerSearch?.SetValueWithoutNotify(string.Empty);
			assistantSearch?.SetValueWithoutNotify(string.Empty);
			subInSearch?.SetValueWithoutNotify(string.Empty);
			cardReasonField?.SetValueWithoutNotify(string.Empty);
			if (minuteField != null) minuteField.SetValueWithoutNotify(1);
			if (addedMinuteField != null) addedMinuteField.SetValueWithoutNotify(0);
			UpdateAddedMinuteFieldState(1);

			if (eventTypeDropdown != null) eventTypeDropdown.value = DefaultChoice;
			if (teamDropdown != null) teamDropdown.SetValueWithoutNotify(DefaultChoice);
			UpdatePlayerSearchAccess();

			goalExtra?.Display(false);
			cardExtra?.Display(false);
			subExtra?.Display(false);
			mainPlayerList?.Display(false);
			assistantList?.Display(false);
			subInList?.Display(false);
		}

		protected override void InitializeStateChildren() { }
	}
}
