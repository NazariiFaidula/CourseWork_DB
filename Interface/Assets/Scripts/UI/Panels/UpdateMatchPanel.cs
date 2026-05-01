using DTO;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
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
		public int SquadPlayerId { get; set; } // ID для створення подій
		public string FullName { get; set; }
		public int ShirtNumber { get; set; }
		public bool IsOnField { get; set; } // Розраховується на сервері: (Starting + SubbedIn - SubbedOff)
		public MatchPosition Position { get; set; } // MatchPosition
		public MatchPlayerType PlayerType { get; set; } // MatchPlayerType (Starting/Substitute)
	}

	// DTO для створення Голу
	public class GoalCreateDTO
	{
		public int MatchId { get; set; }
		public int ScorerSquadPlayerId { get; set; }
		public int? AssisterSquadPlayerId { get; set; }
		public GoalType GoalType { get; set; } // Normal, Penalty, OwnGoal
		public DateTime OccurredAt { get; set; }
	}

	// DTO для створення Картки
	public class CardCreateDTO
	{
		public int MatchId { get; set; }
		public int ReceiverSquadPlayerId { get; set; }
		public CardType CardType { get; set; } // Red, Yellow
		public string Reason { get; set; }
		public DateTime OccurredAt { get; set; }
	}

	// DTO для створення Заміни
	public class SubstitutionCreateDTO
	{
		public int MatchId { get; set; }
		public int SubbedOffSquadPlayerId { get; set; }
		public int SubbedOnSquadPlayerId { get; set; }
		public DateTime OccurredAt { get; set; }
	}

	[UxmlElement]
	public partial class UpdateMatchPanel : EntityPanel
	{
		private const string DefaultChoice = "Виберіть...";
		private PanelsContainer panelsContainer;

		// Основні елементи керування
		private DropdownField eventTypeDropdown;
		private DropdownField teamDropdown;
		private TextField mainPlayerSearch;
		private ListView mainPlayerList;
		private int? selectedMainSquadPlayerId;

		// Додаткові поля для різних подій
		private VisualElement goalExtra, cardExtra, subExtra;
		private TextField assistantSearch, cardReasonField, subInSearch;
		private ListView assistantList, subInList;
		private int? selectedAssistantId, selectedSubInId;

		private Button saveButton, cancelButton;

		// Дані матчу
		private int _currentMatchId;
		private string _homeName, _awayName;
		private int _homeId, _awayId;

		private List<SquadPlayerMatchDTO> _homeSquad = new();
		private List<SquadPlayerMatchDTO> _awaySquad = new();

		// Списки для фільтрації (розділені, щоб ListView працювали коректно)
		private List<SquadPlayerMatchDTO> _filteredMain = new();
		private List<SquadPlayerMatchDTO> _filteredAssistant = new();
		private List<SquadPlayerMatchDTO> _filteredSubIn = new();

		protected override void InitializeOnce()
		{
			base.InitializeOnce();
			panelsContainer = this.panel.visualTree.Q<PanelsContainer>();

			// Пошук елементів в UXML
			eventTypeDropdown = this.Q<DropdownField>("EventTypeDropdown");
			teamDropdown = this.Q<DropdownField>("TeamDropdown");
			mainPlayerSearch = this.Q<TextField>("MainPlayerSearchField");
			mainPlayerList = this.Q<ListView>("MainPlayerListView");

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

			// Початкове налаштування типів подій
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

			// Пошук основного гравця (має бути на полі)
			mainPlayerSearch.RegisterValueChangedCallback(evt =>
				FilterSquad(evt.newValue, GetActiveSquad().Where(p => p.IsOnField).ToList(), mainPlayerList, _filteredMain, ref selectedMainSquadPlayerId));

			// Пошук асистента (має бути на полі і не бути автором голу)
			assistantSearch.RegisterValueChangedCallback(evt =>
				FilterSquad(evt.newValue, GetActiveSquad().Where(p => p.IsOnField && p.SquadPlayerId != selectedMainSquadPlayerId).ToList(), assistantList, _filteredAssistant, ref selectedAssistantId));

			// Пошук гравця на заміну (має бути в запасі)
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
			goalExtra.Display(isGoal);
			assistantSearch.parent.Display(type == "Гол");
			cardExtra.Display(type == "Жовта картка" || type == "Червона картка");
			subExtra.Display(type == "Заміна");
		}

		private void SetupListViews()
		{
			// Налаштування кожного списку: makeItem, bindItem ТА ПРИВ'ЯЗКА itemsSource
			Action<ListView, List<SquadPlayerMatchDTO>, Action<SquadPlayerMatchDTO>> setup = (list, source, onSelect) => {
				list.itemsSource = source; // КРИТИЧНО: без цього дані не виводяться
				list.makeItem = () => new Label { style = { color = Color.white, paddingLeft = 10, height = 35, justifyContent = Justify.Center } };
				list.bindItem = (el, i) => {
					if (i < source.Count)
						(el as Label).text = $"{source[i].ShirtNumber}. {source[i].FullName} ({source[i].Position})";
				};
				list.selectionChanged += (objs) => {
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

			if (success) panelsContainer.GoBack();
		}

		// --- Методи відправки даних на контролер ---

		private async Task<bool> SendGoal()
		{
			var dto = new GoalCreateDTO
			{
				MatchId = _currentMatchId,
				ScorerSquadPlayerId = selectedMainSquadPlayerId.Value,
				AssisterSquadPlayerId = selectedAssistantId,
				GoalType = eventTypeDropdown.value switch
				{
					"Пенальті" => GoalType.Penalty,
					"Автогол" => GoalType.OwnGoal,
					_ => GoalType.Normal
				},
				OccurredAt = DateTime.UtcNow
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
				Reason = cardReasonField.value,
				OccurredAt = DateTime.UtcNow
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
				OccurredAt = DateTime.UtcNow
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
				Debug.LogError($"Помилка сервера: {req.downloadHandler.text}");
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
			if (eventTypeDropdown.value == DefaultChoice || teamDropdown.value == DefaultChoice) return false;
			if (selectedMainSquadPlayerId == null) return false;
			if (subExtra.resolvedStyle.display == DisplayStyle.Flex && selectedSubInId == null) return false;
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

			if (mainPlayerSearch != null) mainPlayerSearch.value = "";
			if (assistantSearch != null) assistantSearch.value = "";
			if (subInSearch != null) subInSearch.value = "";
			if (cardReasonField != null) cardReasonField.value = "";

			if(eventTypeDropdown != null) eventTypeDropdown.value = DefaultChoice;
			if(teamDropdown != null) teamDropdown.value = DefaultChoice;

			mainPlayerList?.Display(false);
			assistantList?.Display(false);
			subInList?.Display(false);
		}

		protected override void InitializeStateChildren() { }
	}
}