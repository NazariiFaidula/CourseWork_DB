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
		}

		public override async void InitializeEntity(int matchId)
		{
			_currentMatchId = matchId;
			ClearState();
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
				mainPlayerSearch.SetValueWithoutNotify(string.Empty);
				assistantSearch.SetValueWithoutNotify(string.Empty);
				subInSearch.SetValueWithoutNotify(string.Empty);
				mainPlayerList.Display(false);
				assistantList.Display(false);
				subInList.Display(false);
			});

			mainPlayerSearch.RegisterValueChangedCallback(evt =>
				FilterSquad(evt.newValue, GetActiveSquad().Where(p => p.IsOnField).ToList(), mainPlayerList, _filteredMain, ref selectedMainSquadPlayerId));

			assistantSearch.RegisterValueChangedCallback(evt =>
				FilterSquad(evt.newValue, GetActiveSquad().Where(p => p.IsOnField && p.SquadPlayerId != selectedMainSquadPlayerId).ToList(), assistantList, _filteredAssistant, ref selectedAssistantId));

			subInSearch.RegisterValueChangedCallback(evt =>
				FilterSquad(evt.newValue, GetActiveSquad().Where(p => !p.IsOnField).ToList(), subInList, _filteredSubIn, ref selectedSubInId));

			saveButton.clicked += async () => await HandleSave();
			cancelButton.clicked += () => panelsContainer.GoBack();
		}

		private List<SquadPlayerMatchDTO> GetActiveSquad()
		{
			if (teamDropdown.value == _homeName) return _homeSquad;
			if (teamDropdown.value == _awayName) return _awaySquad;
			return new List<SquadPlayerMatchDTO>();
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
						(el as Label).text = $"{source[i].ShirtNumber}. {source[i].FullName} ({source[i].Position.GetEnumDescription()})";
				};
				list.selectionChanged += (objs) =>
				{
					if (objs.Any()) onSelect(objs.First() as SquadPlayerMatchDTO);
				};
			};

			setup(mainPlayerList, _filteredMain, p => { selectedMainSquadPlayerId = p.SquadPlayerId; mainPlayerSearch.SetValueWithoutNotify(p.FullName); mainPlayerList.Display(false); });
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
				string err = req.downloadHandler == null || string.IsNullOrEmpty(req.downloadHandler.text)
					? req.error
					: req.downloadHandler.text;
				pagesContainer?.ShowError(err);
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
				var context = JsonConvert.DeserializeObject<MatchContextDTO>(req.downloadHandler.text);
				_homeId = context.HomeClubId;
				_homeName = context.HomeClubName;
				_awayId = context.AwayClubId;
				_awayName = context.AwayClubName;

				teamDropdown.choices = new List<string> { DefaultChoice, _homeName, _awayName };
				teamDropdown.value = DefaultChoice;

				await LoadSquads();
			}
			else
			{
				pagesContainer?.ShowError("Не вдалося завантажити контекст матчу");
			}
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

			if (cardExtra.resolvedStyle.display == DisplayStyle.Flex && string.IsNullOrWhiteSpace(cardReasonField.value))
			{
				pagesContainer?.ShowError("Вкажіть причину картки");
				return false;
			}

			if (subExtra.resolvedStyle.display == DisplayStyle.Flex && selectedSubInId == null)
			{
				pagesContainer?.ShowError("Оберіть гравця, який виходить на заміну");
				return false;
			}

			return true;
		}

		public override void ClearState()
		{
			selectedMainSquadPlayerId = null;
			selectedAssistantId = null;
			selectedSubInId = null;
			_filteredMain?.Clear();
			_filteredAssistant?.Clear();
			_filteredSubIn?.Clear();

			if (mainPlayerSearch != null) mainPlayerSearch.value = string.Empty;
			if (assistantSearch != null) assistantSearch.value = string.Empty;
			if (subInSearch != null) subInSearch.value = string.Empty;
			if (cardReasonField != null) cardReasonField.value = string.Empty;
			if (minuteField != null) minuteField.value = 1;
			if (addedMinuteField != null) addedMinuteField.value = 0;

			if (eventTypeDropdown != null) eventTypeDropdown.value = DefaultChoice;
			if (teamDropdown != null) teamDropdown.value = DefaultChoice;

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
