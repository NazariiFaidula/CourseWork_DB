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
	public class PlayerPreviewDTO
	{
		public int PlayerId { get; set; }
		public string PlayerName { get; set; }
		public PlayerPosition Position { get; set; }
	}

	public class SquadMemberModel
	{
		public int PlayerId { get; set; }
		public string PlayerName { get; set; }
		public int ShirtNumber { get; set; }
		public MatchPosition Position { get; set; }
		public bool IsStarting { get; set; } = true;
		public bool IsCaptain { get; set; } = false;
		public SquadPlayerStatus PlayerStatus { get; set; }
	}

	// Залишено тимчасово для сумісності з AcceptSquadPanel до наступного оновлення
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
		private ListView playerResultList;
		private ScrollView squadList;
		private Button submitSquadButton;
		private Label captainWarningLabel;

		private List<PlayerPreviewDTO> _allClubPlayers = new List<PlayerPreviewDTO>();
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
			playerResultList = this.Q<ListView>("PlayerResultList");
			squadList = this.Q<ScrollView>("SquadList");
			submitSquadButton = this.Q<Button>("SubmitSquadButton");
			cancelButton = this.Q<Button>("CancelButton");

			CreateCaptainWarningLabel();

			playerResultList.fixedItemHeight = 45;

			playerResultList.makeItem = () =>
			{
				var label = new Label();
				label.style.paddingLeft = 15;
				label.style.paddingRight = 15;
				label.style.justifyContent = Justify.Center;
				label.style.height = Length.Percent(100);
				label.style.fontSize = 18;
				label.style.color = Color.white;
				return label;
			};

			playerResultList.bindItem = (element, i) =>
			{
				if (i < _filteredPlayers.Count)
				{
					(element as Label).text = _filteredPlayers[i].PlayerName;
				}
			};

			playerResultList.itemsSource = _filteredPlayers;

			playerResultList.selectionChanged += (objects) =>
			{
				var selectedPlayer = objects.FirstOrDefault() as PlayerPreviewDTO;
				if (selectedPlayer != null)
				{
					AddPlayerToSquad(selectedPlayer);

					playerSearchField.value = string.Empty;
					playerResultList.style.display = DisplayStyle.None;
					playerResultList.ClearSelection();
				}
			};

			InitializeEvents();
		}

		private void CreateCaptainWarningLabel()
		{
			captainWarningLabel = new Label("Увага: капітана не вибрано. Поки матч не почався, ви ще можете призначити капітана; інакше перед стартом гри його буде обрано рандомно.");
			captainWarningLabel.AddToClassList("orange");
			captainWarningLabel.style.fontSize = 20;
			captainWarningLabel.style.whiteSpace = WhiteSpace.Normal;
			captainWarningLabel.style.marginTop = 8;
			captainWarningLabel.style.marginBottom = 8;
			captainWarningLabel.style.display = DisplayStyle.None;

			var footer = this.Q<VisualElement>("FooterContainer");
			if (footer != null)
			{
				int footerIndex = this.IndexOf(footer);
				if (footerIndex >= 0)
				{
					// У CreateSquadPanel використовується flex-direction: column-reverse,
					// тому індекс після FooterContainer візуально розміщується над ним
					this.Insert(footerIndex + 1, captainWarningLabel);
					return;
				}
			}

			this.Add(captainWarningLabel);
		}

		private void UpdateCaptainWarning()
		{
			if (captainWarningLabel == null) return;

			bool hasCaptain = _currentSquad != null && _currentSquad.Any(m => m.IsStarting && m.IsCaptain);
			captainWarningLabel.style.display = hasCaptain ? DisplayStyle.None : DisplayStyle.Flex;
		}

		private void FilterPlayers(string searchTerm)
		{
			_filteredPlayers.Clear();

			if (string.IsNullOrWhiteSpace(searchTerm) || searchTerm.Length < 1)
			{
				playerResultList.style.display = DisplayStyle.None;
				return;
			}

			var matches = _allClubPlayers
				.Where(p => p.PlayerName.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))
				.Where(p => !_currentSquad.Any(s => s.PlayerId == p.PlayerId))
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
			if (Utils.CoachStaticDTO == null || !Utils.CoachStaticDTO.ClubId.HasValue)
			{
				pagesContainer?.ShowError("Тренер не очолює жодного активного клубу.");
				panelsContainer?.GoBack();
				return;
			}

			currentClubId = Utils.CoachStaticDTO.ClubId.Value;
			currentMatchId = entityId;

			ClearState();

			_allClubPlayers = await FetchClubPlayers(currentClubId);

			var existingSquad = await FetchExistingSquad(currentMatchId);
			if (existingSquad != null && existingSquad.Count > 0)
			{
				_currentSquad = existingSquad;
				RefreshSquadUI();
			}

			UpdateCaptainWarning();
		}

		public override void ClearState()
		{
			if (playerSearchField != null) playerSearchField.value = string.Empty;

			_filteredPlayers.Clear();
			playerResultList?.Rebuild();
			if (playerResultList != null)
			{
				playerResultList.style.display = DisplayStyle.None;
			}

			squadList?.Clear();
			_currentSquad?.Clear();

			if (captainWarningLabel != null)
			{
				captainWarningLabel.style.display = DisplayStyle.None;
			}
		}

		private void AddPlayerToSquad(PlayerPreviewDTO player)
		{
			int nextNumber = Enumerable.Range(1, 99)
				.FirstOrDefault(n => !_currentSquad.Any(m => m.ShirtNumber == n));
			if (nextNumber == 0) nextNumber = 1;

			MatchPosition defaultPos = player.Position == PlayerPosition.Goalkeeper
				? MatchPosition.GK
				: MatchPosition.CM;

			var newMember = new SquadMemberModel
			{
				PlayerId = player.PlayerId,
				PlayerName = player.PlayerName,
				Position = defaultPos,
				IsStarting = true,
				IsCaptain = false,
				ShirtNumber = nextNumber,
				PlayerStatus = SquadPlayerStatus.InReview
			};

			_currentSquad.Add(newMember);
			RenderSquadRow(newMember);
			UpdateCaptainWarning();
		}

		private void RefreshSquadUI()
		{
			squadList.Clear();
			foreach (var member in _currentSquad)
			{
				RenderSquadRow(member);
			}
			UpdateCaptainWarning();
		}

		private void RenderSquadRow(SquadMemberModel member)
		{
			var row = SquadRowTemplate.Instantiate();

			var nameLabel = row.Q<Label>(null, "white");
			var posDropdown = row.Q<DropdownField>("PosDropdown");
			var statusDropdown = row.Q<DropdownField>("LineupStatusDropdown");
			var regStatusLabel = row.Q<Label>("RegistrationStatusLabel");
			var captainToggle = row.Q<Toggle>("CaptainToggle");
			var removeButton = row.Q<Button>("RemovePlayerButton");
			var shirtNumberField = row.Q<IntegerField>("ShirtNumberField");

			nameLabel.text = member.PlayerName;
			shirtNumberField.value = member.ShirtNumber;
			posDropdown.index = (int)member.Position;
			statusDropdown.value = member.IsStarting ? "Старт" : "Запас";
			captainToggle.value = member.IsCaptain;

			if (member.PlayerStatus == SquadPlayerStatus.InReview)
			{
				regStatusLabel.text = "В розгляді";
				regStatusLabel.style.color = new StyleColor(new Color(1f, 0.65f, 0f));
			}
			else if (member.PlayerStatus == SquadPlayerStatus.Accepted)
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

			shirtNumberField.RegisterValueChangedCallback(evt => member.ShirtNumber = shirtNumberField.value);
			posDropdown.RegisterValueChangedCallback(evt => member.Position = (MatchPosition)posDropdown.index);

			statusDropdown.RegisterValueChangedCallback(evt =>
			{
				member.IsStarting = (evt.newValue == "Старт");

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

				UpdateCaptainWarning();
			});

			if (member.PlayerStatus != SquadPlayerStatus.Accepted)
			{
				captainToggle.SetEnabled(member.IsStarting);
			}

			captainToggle.RegisterValueChangedCallback(evt =>
			{
				member.IsCaptain = evt.newValue;

				if (evt.newValue)
				{
					foreach (var other in _currentSquad.Where(m => m != member))
					{
						other.IsCaptain = false;
					}

					var allToggles = squadList.Query<Toggle>("CaptainToggle").ToList();
					foreach (var t in allToggles)
					{
						if (t != captainToggle) t.SetValueWithoutNotify(false);
					}
				}

				UpdateCaptainWarning();
			});

			removeButton.clicked += () =>
			{
				if (member.PlayerStatus == SquadPlayerStatus.Accepted) return;

				_currentSquad.Remove(member);
				squadList.Remove(row);
				UpdateCaptainWarning();
			};

			squadList.Add(row);
		}

		private async Task<List<PlayerPreviewDTO>> FetchClubPlayers(int clubId)
		{
			string url = $"https://localhost:7185/goalasso-football/matches/club-players/{clubId}";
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
					return JsonConvert.DeserializeObject<List<PlayerPreviewDTO>>(request.downloadHandler.text);
				}

				pagesContainer.ShowError(request.downloadHandler == null || string.IsNullOrEmpty(request.downloadHandler.text) ? request.error : request.downloadHandler.text);
				return new List<PlayerPreviewDTO>();
			}
		}

		private async Task<List<SquadMemberModel>> FetchExistingSquad(int matchId)
		{
			string url = $"https://localhost:7185/goalasso-football/matches/existing-squad/{matchId}/{currentClubId}";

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
					return JsonConvert.DeserializeObject<List<SquadMemberModel>>(request.downloadHandler.text);
				}

				pagesContainer.ShowError(request.downloadHandler == null || string.IsNullOrEmpty(request.downloadHandler.text) ? request.error : request.downloadHandler.text);
				return new List<SquadMemberModel>();
			}
		}

		private async Task SubmitSquad()
		{
			if (!ValidateSquad()) return;

			bool hasCaptain = _currentSquad.Any(m => m.IsStarting && m.IsCaptain);
			string url = "https://localhost:7185/goalasso-football/matches/submit-squad";

			string jsonData = JsonConvert.SerializeObject(new SquadRequestBody
			{
				ClubId = currentClubId,
				MatchId = currentMatchId,
				Squad = _currentSquad
			});

			submitSquadButton.SetEnabled(false);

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
					if (!hasCaptain)
					{
						pagesContainer.ShowSuccess("Заявку збережено. Увага: капітана не обрано — до початку матчу ви ще можете його призначити, інакше його буде обрано випадково перед стартом.");
					}
					else
					{
						pagesContainer.ShowSuccess("Заявку успішно збережено на сервері!");
					}
				}
				else
				{
					pagesContainer.ShowError(request.downloadHandler == null || string.IsNullOrEmpty(request.downloadHandler.text) ? request.error : request.downloadHandler.text);
				}
			}

			submitSquadButton.SetEnabled(true);
		}

		private bool ValidateSquad()
		{
			if (_currentSquad == null || _currentSquad.Count == 0)
			{
				ShowError("Заявка не може бути порожньою");
				return false;
			}

			int startingCount = _currentSquad.Count(m => m.IsStarting);
			if (startingCount != 11)
			{
				ShowError($"У старті має бути 11 гравців (зараз {startingCount})");
				return false;
			}

			if (_currentSquad.Any(m => m.ShirtNumber <= 0 || m.ShirtNumber >= 100))
			{
				ShowError("Номери футболок мають бути в межах від 1 до 99");
				return false;
			}

			if (_currentSquad.Select(p => p.ShirtNumber).Distinct().Count() != _currentSquad.Count)
			{
				ShowError("Номери футболок мають бути унікальними");
				return false;
			}

			if (!_currentSquad.Any(m => m.IsStarting && m.Position == MatchPosition.GK))
			{
				ShowError("Відсутній воротар у старті");
				return false;
			}

			// Капітан може бути не обраний: попередження показано в UI, а перед початком матчу його обере сервер рандомно
			return true;
		}

		private void ShowError(string msg)
		{
			pagesContainer.ShowError(msg);
		}

		protected override void InitializeEvents()
		{
			cancelButton.clicked += () => panelsContainer.GoBack();

			playerSearchField.RegisterValueChangedCallback(evt => FilterPlayers(evt.newValue));

			playerSearchField.RegisterCallback<FocusOutEvent>(evt =>
			{
				playerSearchField.schedule.Execute(() => playerResultList.style.display = DisplayStyle.None).StartingIn(150);
			});

			submitSquadButton.clicked += async () => await SubmitSquad();
		}

		protected override void InitializeStateChildren() { }

		private struct SquadRequestBody
		{
			public int ClubId;
			public int MatchId;
			public List<SquadMemberModel> Squad;
		}
	}
}