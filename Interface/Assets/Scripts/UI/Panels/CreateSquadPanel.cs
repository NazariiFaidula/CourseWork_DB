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
	// Тимчасові DTO для прикладу (замініть на ваші реальні класи)
	public class PlayerPreviewDTO
	{
		public int PlayerId { get; set; }
		public string PlayerName { get; set; }
	}

	public class SquadMemberModel
	{
		public int PlayerId { get; set; }
		public string PlayerName { get; set; }
		public int ShirtNumber { get; set; }
		public MatchPosition Position { get; set; }
		public bool IsStarting { get; set; } = true;
		public bool IsCaptain { get; set; } = false;

		public PlayerStatus PlayerStatus { get; set; }
	}

	public enum PlayerStatus
	{
		InReview,
		Rejected,
		Accepted
	}

	[UxmlElement]
	public partial class CreateSquadPanel : EntityPanel
	{
		[UxmlAttribute] public VisualTreeAsset SquadRowTemplate { get; set; }

		private TextField playerSearchField;
		// Змінюємо тип на ListView для ефективної роботи зі списками
		private ListView playerResultList;
		private ScrollView squadList;
		private Button submitSquadButton;

		// Списки даних
		private List<PlayerPreviewDTO> _allClubPlayers = new List<PlayerPreviewDTO>();
		// Список для результатів пошуку (те, що бачить ListView)
		private List<PlayerPreviewDTO> _filteredPlayers = new List<PlayerPreviewDTO>();
		private List<SquadMemberModel> _currentSquad = new List<SquadMemberModel>();

		private int currentClubId;
		private int currentMatchId;

		private PagesContainer pagesContainer;
		private Button cancelButton;
		private PanelsContainer panelsContainer;

		protected override void InitializeOnce()
		{
			base.InitializeOnce();

			panelsContainer = this.panel.visualTree.Q<PanelsContainer>();

			pagesContainer = this.panel.visualTree.Q<PagesContainer>();

			playerSearchField = this.Q<TextField>("PlayerSearchField");
			playerResultList = this.Q<ListView>("PlayerResultList"); // Має бути ListView в UXML
			squadList = this.Q<ScrollView>("SquadList");
			submitSquadButton = this.Q<Button>("SubmitSquadButton");
			cancelButton = this.Q<Button>("CancelButton");

			playerResultList.fixedItemHeight = 45;

			// --- НАЛАШТУВАННЯ LISTVIEW (як у CreateClubPanel) ---

			// 1. Створення елемента списку
			playerResultList.makeItem = () => {
				var label = new Label();
				label.style.paddingLeft = 15;
				label.style.paddingRight = 15;
				label.style.justifyContent = Justify.Center;
				label.style.height = Length.Percent(100);
				label.style.fontSize = 18;
				label.style.color = Color.white;
				return label;
			};

			// 2. Прив'язка даних до елемента
			playerResultList.bindItem = (element, i) => {
				if (i < _filteredPlayers.Count)
				{
					(element as Label).text = _filteredPlayers[i].PlayerName;
				}
			};

			// 3. Джерело даних
			playerResultList.itemsSource = _filteredPlayers;

			// 4. Логіка вибору гравця
			playerResultList.selectionChanged += (objects) => {
				var selectedPlayer = objects.FirstOrDefault() as PlayerPreviewDTO;
				if (selectedPlayer != null)
				{
					AddPlayerToSquad(selectedPlayer);

					// Очищаємо пошук після вибору
					playerSearchField.value = string.Empty;
					playerResultList.style.display = DisplayStyle.None;
					playerResultList.ClearSelection();
				}
			};

			InitializeEvents();
		}

		// Оновлений метод фільтрації
		private void FilterPlayers(string searchTerm)
		{
			_filteredPlayers.Clear();

			if (string.IsNullOrWhiteSpace(searchTerm) || searchTerm.Length < 1)
			{
				playerResultList.style.display = DisplayStyle.None;
				return;
			}

			// Логіка: Фільтруємо за іменем + виключаємо тих, чий Id вже є у _currentSquad
			var matches = _allClubPlayers
				.Where(p => p.PlayerName.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))
				.Where(p => !_currentSquad.Any(s => s.PlayerId == p.PlayerId)) // Ось цей рядок
				.ToList();

			if (matches.Count > 0)
			{
				_filteredPlayers.AddRange(matches);
				playerResultList.RefreshItems();
				playerResultList.style.display = DisplayStyle.Flex;
				playerResultList.style.height = matches.Count * playerResultList.fixedItemHeight;
			}
			else
			{
				playerResultList.style.display = DisplayStyle.None;
			}
		}

		public override async void InitializeEntity(int entityId)
		{
			currentClubId = Utils.CoachStaticDTO.ClubId;
			currentMatchId = entityId;

			ClearState();

			// 1. Завантажуємо всіх гравців клубу для пошуку
			_allClubPlayers = await FetchClubPlayers(currentClubId);

			// 2. Завантажуємо вже існуючу заявку на цей матч (якщо є)
			var existingSquad = await FetchExistingSquad(currentMatchId);

			if (existingSquad != null && existingSquad.Count > 0)
			{
				_currentSquad = existingSquad;
				RefreshSquadUI();
			}
		}

		public override void ClearState()
		{
			if (playerSearchField != null) playerSearchField.value = string.Empty;

			_filteredPlayers.Clear();
			playerResultList?.Rebuild();
			if(playerResultList != null)
			{
				playerResultList.style.display = DisplayStyle.None;
			}

			squadList?.Clear();
			_currentSquad?.Clear();
		}

		private void AddPlayerToSquad(PlayerPreviewDTO player)
		{
			var newMember = new SquadMemberModel
			{
				PlayerId = player.PlayerId,
				PlayerName = player.PlayerName,
				Position = MatchPosition.CM, // Дефолтна позиція
				IsStarting = true,
				IsCaptain = false,
				ShirtNumber = 1,
				PlayerStatus = 0 // "В розгляді" за замовчуванням для нових
			};

			_currentSquad.Add(newMember);
			RenderSquadRow(newMember);
		}

		private void RefreshSquadUI()
		{
			squadList.Clear();
			foreach (var member in _currentSquad)
			{
				RenderSquadRow(member);
			}
		}

		private void RenderSquadRow(SquadMemberModel member)
		{
			var row = SquadRowTemplate.Instantiate();

			// Знаходимо всі UI елементи рядка
			var nameLabel = row.Q<Label>(null, "white"); // Перший білий Label - ім'я
			var posDropdown = row.Q<DropdownField>("PosDropdown");
			var statusDropdown = row.Q<DropdownField>("LineupStatusDropdown");
			var regStatusLabel = row.Q<Label>("RegistrationStatusLabel");
			var captainToggle = row.Q<Toggle>("CaptainToggle");
			var removeButton = row.Q<Button>("RemovePlayerButton");
			var shirtNumberField = row.Q<IntegerField>("ShirtNumberField");

			// Заповнення початковими даними
			nameLabel.text = member.PlayerName;
			shirtNumberField.value = member.ShirtNumber;
			posDropdown.index = (int)member.Position;
			statusDropdown.value = member.IsStarting ? "Старт" : "Запас";
			captainToggle.value = member.IsCaptain;

			// Налаштування статусу підтвердження
			if (member.PlayerStatus == PlayerStatus.InReview)
			{
				regStatusLabel.text = "В розгляді";
				regStatusLabel.style.color = new StyleColor(new Color(1f, 0.65f, 0f)); // Orange
			}
			else if (member.PlayerStatus == PlayerStatus.Accepted)
			{
				regStatusLabel.text = "Підтверджений";
				regStatusLabel.style.color = new StyleColor(Color.green);
				removeButton.SetEnabled(false);
				shirtNumberField.SetEnabled(false);
				posDropdown.SetEnabled(false);
				statusDropdown.SetEnabled(false);
				captainToggle.SetEnabled(false);
			}
			else
			{
				regStatusLabel.text = "Відхилений";
				regStatusLabel.style.color = new StyleColor(Color.red);
			}

			// --- ЛОГІКА ПОДІЙ РЯДКА ---

			shirtNumberField.RegisterValueChangedCallback(evt => member.ShirtNumber = shirtNumberField.value);

			posDropdown.RegisterValueChangedCallback(evt => member.Position = (MatchPosition)posDropdown.index);

			statusDropdown.RegisterValueChangedCallback(evt => {
				member.IsStarting = (evt.newValue == "Старт");

				// Якщо перевели в запас — знімаємо капітанську пов'язку
				if (!member.IsStarting)
				{
					member.IsCaptain = false;
					captainToggle.SetValueWithoutNotify(false);
					captainToggle.SetEnabled(false);
				}
				else
				{
					captainToggle.SetEnabled(true);
				}
			});

			if (member.PlayerStatus != PlayerStatus.Accepted)
			{
				captainToggle.SetEnabled(member.IsStarting);
			}

			captainToggle.RegisterValueChangedCallback(evt => {
				member.IsCaptain = evt.newValue;

				if (evt.newValue) // Якщо цього зробили капітаном
				{
					// Очищаємо капітанство у всіх інших в моделі даних
					foreach (var other in _currentSquad.Where(m => m != member))
					{
						other.IsCaptain = false;
					}

					// Очищаємо візуальні галочки у всіх інших рядках
					var allToggles = squadList.Query<Toggle>("CaptainToggle").ToList();
					foreach (var t in allToggles)
					{
						if (t != captainToggle) t.SetValueWithoutNotify(false);
					}
				}
			});

			removeButton.clicked += () => {
				if (member.PlayerStatus == PlayerStatus.Accepted) return; // Захист

				_currentSquad.Remove(member);
				squadList.Remove(row); // Видаляємо лише конкретний рядок з UI
			};

			squadList.Add(row);
		}

		private async Task<List<PlayerPreviewDTO>> FetchClubPlayers(int clubId)
		{
			string url = $"https://localhost:7185/goalasso-football/matches/club-players/{clubId}";
			Debug.Log("vwqwqfqr");
			using (UnityWebRequest request = UnityWebRequest.Get(url))
			{
				// Якщо є токен, додаємо: request.SetRequestHeader("Authorization", "Bearer " + token);
				var operation = request.SendWebRequest();
				
				while (!operation.isDone) await Task.Yield();

				Debug.Log("vwqwqfqr");
				if (request.result == UnityWebRequest.Result.Success)
				{
					Debug.Log(Utils.CoachStaticDTO.ClubId);
					Debug.Log(request.downloadHandler.text);
					return JsonConvert.DeserializeObject<List<PlayerPreviewDTO>>(request.downloadHandler.text);
				}

				pagesContainer.ShowError(request.downloadHandler == null || string.IsNullOrEmpty(request.downloadHandler.text) ? request.error : request.downloadHandler.text);
				return new List<PlayerPreviewDTO>();
			}
		}

		private async Task<List<SquadMemberModel>> FetchExistingSquad(int matchId)
		{
			// Додаємо currentClubId, щоб отримати заявку саме нашого клубу на цей матч
			string url = $"https://localhost:7185/goalasso-football/matches/existing-squad/{matchId}/{currentClubId}";

			using (UnityWebRequest request = UnityWebRequest.Get(url))
			{
				var operation = request.SendWebRequest();
				while (!operation.isDone) await Task.Yield();

				if (request.result == UnityWebRequest.Result.Success)
				{
					Debug.Log(request.downloadHandler.text);
					return JsonConvert.DeserializeObject<List<SquadMemberModel>>(request.downloadHandler.text);
				}

				pagesContainer.ShowError(request.downloadHandler == null || string.IsNullOrEmpty(request.downloadHandler.text) ? request.error : request.downloadHandler.text);

				return new List<SquadMemberModel>();
			}
		}

		private async Task SubmitSquad()
		{
			// --- Валідація (залишається вашою) ---
			if (!ValidateSquad()) return;

			string url = $"https://localhost:7185/goalasso-football/matches/submit-squad";

			string jsonData = JsonConvert.SerializeObject(new Temp
			{
				ClubId = currentClubId,
				MatchId = currentMatchId,
				squad = _currentSquad
			});

			Debug.Log("Coach: " + currentClubId);
			using (UnityWebRequest request = UnityWebRequest.Post(url, jsonData, "application/json"))
			{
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
					Debug.Log("Заявка успішно збережена на сервері!");
					pagesContainer.ShowSuccess("Заявка успішно збережена на сервері!");
				}
				else
				{
					pagesContainer.ShowError(request.downloadHandler == null || string.IsNullOrEmpty(request.downloadHandler.text) ? request.error : request.downloadHandler.text);
				}
			}
		}

		private bool ValidateSquad()
		{
			int startingCount = _currentSquad.Count(m => m.IsStarting);
			if (startingCount != 11)
			{
				ShowError($"У старті має бути 11 гравців (зараз {startingCount})");
				return false;
			}

			if(_currentSquad.Any(m => m.ShirtNumber <= 0 || m.ShirtNumber >= 100))
			{
				ShowError($"номери футболок мають бути в межах від 1 до 99");
				return false;
			}

			if (_currentSquad.Select(p => p.ShirtNumber).Distinct().Count() != _currentSquad.Count)
			{
				ShowError($"Номери футболок мають бути унікальними");
				return false;
			}

			if (!_currentSquad.Any(m => m.IsStarting && m.Position == MatchPosition.GK))
			{
				ShowError("Відсутній воротар у старті");
				return false;
			}

			if (!_currentSquad.Any(m => m.IsStarting && m.IsCaptain))
			{
				ShowError("Не обрано капітана");
				return false;
			}

			return true;
		}

		private void ShowError(string msg)
		{
			pagesContainer.ShowError(msg);
		}

		protected override void InitializeEvents()
		{
			cancelButton.clicked += () =>
			{
				cancelButton.clicked += () => panelsContainer.GoBack();
			};

			playerSearchField.RegisterValueChangedCallback(evt => FilterPlayers(evt.newValue));

			playerSearchField.RegisterCallback<FocusOutEvent>(evt => {
				// Ховаємо результати з затримкою, щоб встиг спрацювати клік по гравцю
				playerSearchField.schedule.Execute(() => playerResultList.style.display = DisplayStyle.None).StartingIn(150);
			});
			submitSquadButton.clicked += async () => await SubmitSquad();
		}

		protected override void InitializeStateChildren()
		{
			
		}

		struct Temp
		{
			public int ClubId;
			public int MatchId;
			public List<SquadMemberModel> squad;
		}
	}
}