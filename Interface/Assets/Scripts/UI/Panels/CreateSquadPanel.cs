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
		[JsonIgnore] public bool IsSubmitted { get; set; } = true;
	}

	[UxmlElement]
	public partial class CreateSquadPanel : EntityPanel
	{
		[UxmlAttribute] public VisualTreeAsset SquadRowTemplate { get; set; }

		private TextField playerSearchField;
		private ListView playerResultList;
		private VisualElement squadTableHeader;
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
			squadTableHeader = this.Q<VisualElement>("SquadTableHeader");
			squadList = this.Q<ScrollView>("SquadList");
			squadList?.contentViewport?.RegisterCallback<GeometryChangedEvent>(_ => SyncHeaderRightPadding());
			squadList?.verticalScroller?.RegisterCallback<GeometryChangedEvent>(_ => SyncHeaderRightPadding());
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
					this.Insert(footerIndex + 1, captainWarningLabel);
					return;
				}
			}

			this.Add(captainWarningLabel);
		}

		private bool HasApprovedCaptain()
		{
			return _currentSquad != null && _currentSquad.Any(m =>
				m.IsSubmitted &&
				m.PlayerStatus == SquadPlayerStatus.Accepted &&
				m.IsCaptain);
		}

		private void UpdateCaptainWarning()
		{
			if (captainWarningLabel == null) return;

			int startingCount = _currentSquad?.Count(m => m.IsStarting) ?? 0;
			bool hasCaptain = _currentSquad != null && _currentSquad.Any(m => m.IsStarting && m.IsCaptain);
			captainWarningLabel.style.display = (startingCount == 11 && !hasCaptain) ? DisplayStyle.Flex : DisplayStyle.None;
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

			ClearStateChildren();

			_allClubPlayers = await FetchClubPlayers(currentClubId);

			var existingSquad = await FetchExistingSquad(currentMatchId);
			if (existingSquad != null && existingSquad.Count > 0)
			{
				_currentSquad = existingSquad;
				RefreshSquadUI();
			}

			UpdateCaptainWarning();
		}

		protected override void ClearStateChildren()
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
				PlayerStatus = SquadPlayerStatus.InReview,
				IsSubmitted = false
			};

			_currentSquad.Insert(0, newMember);
			RenderSquadRow(newMember, insertAtTop: true);
			if (squadList != null)
			{
				squadList.scrollOffset = Vector2.zero;
			}
			UpdateCaptainWarning();
		}

		private void SyncHeaderRightPadding()
		{
			if (squadTableHeader == null || squadList?.contentViewport == null) return;

			float listWidth = squadList.resolvedStyle.width;
			float viewportWidth = squadList.contentViewport.resolvedStyle.width;
			if (float.IsNaN(listWidth) || float.IsNaN(viewportWidth) || listWidth <= 0f) return;

			float scrollerOffset = Mathf.Max(0f, listWidth - viewportWidth);
			squadTableHeader.style.paddingRight = 10f + scrollerOffset;
		}

		private void RefreshSquadUI()
		{
			squadList.Clear();
			foreach (var member in _currentSquad)
			{
				RenderSquadRow(member, insertAtTop: false);
			}
			UpdateCaptainWarning();
		}

		private void RenderSquadRow(SquadMemberModel member, bool insertAtTop = false)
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

			bool isAccepted = member.IsSubmitted && member.PlayerStatus == SquadPlayerStatus.Accepted;

			if (!member.IsSubmitted)
			{
				regStatusLabel.text = "Не подано";
				regStatusLabel.style.color = new StyleColor(new Color(0.635f, 0.635f, 0.635f));
			}
			else if (member.PlayerStatus == SquadPlayerStatus.InReview)
			{
				regStatusLabel.text = "В розгляді";
				regStatusLabel.style.color = new StyleColor(new Color(1f, 0.65f, 0f));
			}
			else if (isAccepted)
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
					captainToggle.SetEnabled(!HasApprovedCaptain());
				}

				UpdateCaptainWarning();
			});

			if (!isAccepted)
			{
				captainToggle.SetEnabled(member.IsStarting && !HasApprovedCaptain());
			}

			captainToggle.RegisterValueChangedCallback(evt =>
			{
				if (isAccepted || (evt.newValue && HasApprovedCaptain()))
				{
					captainToggle.SetValueWithoutNotify(member.IsCaptain);
					return;
				}

				member.IsCaptain = evt.newValue;

				if (evt.newValue)
				{
					foreach (var other in _currentSquad.Where(m => m != member && !(m.IsSubmitted && m.PlayerStatus == SquadPlayerStatus.Accepted)))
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
				if (isAccepted) return;

				_currentSquad.Remove(member);
				squadList.Remove(row);
				UpdateCaptainWarning();
			};

			if (insertAtTop)
			{
				squadList.Insert(0, row);
			}
			else
			{
				squadList.Add(row);
			}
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

				pagesContainer.ShowError(Utils.ExtractErrorMessage(request));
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

				pagesContainer.ShowError(Utils.ExtractErrorMessage(request));
				return new List<SquadMemberModel>();
			}
		}

		private async Task SubmitSquad()
		{
			if (!ValidateSquad()) return;

			int startingCount = _currentSquad.Count(m => m.IsStarting);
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
					foreach (var member in _currentSquad)
					{
						if (!(member.IsSubmitted && member.PlayerStatus == SquadPlayerStatus.Accepted))
						{
							member.IsSubmitted = true;
							member.PlayerStatus = SquadPlayerStatus.InReview;
						}
					}

					RefreshSquadUI();

					if (startingCount == 11 && !hasCaptain)
					{
						pagesContainer.ShowSuccess("Заявку збережено. Увага: капітана не обрано – до початку матчу ви ще можете його призначити, інакше його буде обрано випадково перед стартом.");
					}
					else
					{
						pagesContainer.ShowSuccess("Заявку успішно збережено на сервері!");
					}
				}
				else
				{
					pagesContainer.ShowError(Utils.ExtractErrorMessage(request));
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
			if (startingCount > 11)
			{
				ShowError($"У старті не може бути більше 11 гравців (зараз {startingCount})");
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

			int startingGkCount = _currentSquad.Count(m => m.IsStarting && m.Position == MatchPosition.GK);
			if (startingGkCount > 1)
			{
				ShowError($"У старті може бути лише один воротар (зараз {startingGkCount})");
				return false;
			}

			if (startingCount == 11 && startingGkCount == 0)
			{
				ShowError("Відсутній воротар у старті");
				return false;
			}

			if (_currentSquad.Any(m => m.IsCaptain && !m.IsStarting))
			{
				ShowError("Капітаном може бути лише гравець стартового складу");
				return false;
			}

			if (_currentSquad.Count(m => m.IsCaptain) > 1)
			{
				ShowError("У команді може бути лише один капітан");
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