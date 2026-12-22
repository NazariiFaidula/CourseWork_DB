using DTO;
using Newtonsoft.Json;
using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class PlayerPanel : EntityPanel
	{
		private PanelsContainer panelsContainer;
		private Label playerNameLabel;
		private Label clubTitleLabel;
		private Button clubButton;
		private Label clubLabel;
		private Label positionLabel;
		private Label countryLabel;
		private Label ageLabel;
		private Label costLabel;
		private Label contractEndLabel;

		private VisualElement costContainer;
		private VisualElement contractEndContainer;

		private Image playerPhotoImage;
		private PlayerDTO _playerData;

		[UxmlAttribute]
		public Texture2D defaultPhoto;

		private Button editPlayerButton;
		private Button backButton;
		private Button transfersTabButton;
		private PlayerTransfersSubPanel transfersSubPanel;

		protected override void InitializeOnce()
		{
			base.InitializeOnce();
			panelsContainer = this.panel.visualTree.Q<PanelsContainer>();
			playerNameLabel = this.Q<Label>("PlayerNameLabel");
			clubTitleLabel = this.Q<Label>("ClubTitleLabel") ?? this.Q<VisualElement>("ClubContainer")?.Q<Label>(null, "info-label");
			clubButton = this.Q<Button>("ClubButton");
			clubLabel = this.Q<Label>("ClubLabel");
			positionLabel = this.Q<Label>("PositionLabel");
			countryLabel = this.Q<Label>("CountryLabel");
			ageLabel = this.Q<Label>("AgeLabel");
			costLabel = this.Q<Label>("CostLabel");
			contractEndLabel = this.Q<Label>("ContractEndLabel");

			costContainer = this.Q<VisualElement>("CostContainer");
			contractEndContainer = this.Q<VisualElement>("ContractEndContainer");

			playerPhotoImage = this.Q<Image>("PlayerPhotoImage");
			if (defaultPhoto == null && playerPhotoImage != null)
			{
				defaultPhoto = playerPhotoImage.image as Texture2D;
			}
			editPlayerButton = this.Q<Button>("EditPlayerButton");
			backButton = this.Q<Button>("BackButton");

			transfersTabButton = this.Q<Button>("TransfersTabButton");
			transfersSubPanel = this.Q<PlayerTransfersSubPanel>();

			InitializeEvents();
		}

		public override async void InitializeEntity(int entityId)
		{
			ClearStateChildren();
			await LoadPlayerDetails(entityId);
		}

		private async Task LoadPlayerDetails(int playerId)
		{
			string url = $"https://localhost:7185/goalasso-football/players?playerId={playerId}";
			using (UnityWebRequest request = UnityWebRequest.Get(url))
			{
				await request.SendWebRequest();
				if (request.result == UnityWebRequest.Result.Success)
				{
					_playerData = JsonConvert.DeserializeObject<PlayerDTO>(request.downloadHandler.text);
					UpdateHeaderUI();

					SelectDefaultSubPanel(
						allowEmptyVisibleFallback: true,
						(transfersTabButton, true, () => GoToPanel<PlayerTransfersSubPanel, int>(_playerData.PlayerId))
					);

					await LoadPlayerPhoto(_playerData.Photo);
				}
				else
				{
					Debug.LogError(request.error);
				}
			}
		}

		private async Task LoadPlayerPhoto(string photoUrl)
		{
			if (string.IsNullOrEmpty(photoUrl))
			{
				SetDefaultLogo();
				return;
			}

			using (UnityWebRequest photoRequest = UnityWebRequestTexture.GetTexture(photoUrl))
			{
				await photoRequest.SendWebRequest();

				if (photoRequest.result == UnityWebRequest.Result.Success)
				{
					playerPhotoImage.image = DownloadHandlerTexture.GetContent(photoRequest);
				}
				else
				{
					SetDefaultLogo();
				}
			}
		}

		private void SetDefaultLogo()
		{
			if (playerPhotoImage != null)
			{
				playerPhotoImage.image = defaultPhoto;
			}
		}

		private void UpdateHeaderUI()
		{
			if (_playerData == null) return;

			bool isAdmin = Utils.GetAccountType(PlayerPrefs.GetString("accessToken", string.Empty)) == AccountType.Admin;

			if (_playerData.IsDeactivated)
			{
				costContainer.Display(false);
				contractEndContainer.Display(false);
				if (clubTitleLabel != null) clubTitleLabel.text = "Статус:";
				clubLabel.text = "Завершив кар'єру";
				Utils.SetAdminLinkInteractive(clubButton, false);
				editPlayerButton?.Display(false);
			}
			else
			{
				bool hasClub = _playerData.ClubInfo.HasValue;

				if (hasClub && _playerData.Cost.HasValue)
				{
					costContainer.Display(true);
					costLabel.text = $"{_playerData.Cost.Value:N0} $";
				}
				else
				{
					costContainer.Display(false);
				}

				if (hasClub && _playerData.ContractEndDate.HasValue)
				{
					contractEndContainer.Display(true);
					contractEndLabel.text = _playerData.ContractEndDate.Value.ToString("dd.MM.yyyy");
				}
				else
				{
					contractEndContainer.Display(false);
				}

				if (clubTitleLabel != null) clubTitleLabel.text = "Клуб:";
				clubLabel.text = !hasClub ? "Вільний агент" : _playerData.ClubInfo.Value.ClubName;
				Utils.SetAdminLinkInteractive(clubButton, hasClub && _playerData.ClubInfo.Value.ClubId > 0);
				editPlayerButton?.Display(isAdmin);
			}

			playerNameLabel.text = _playerData.FullName;
			positionLabel.text = _playerData.Position.GetEnumDescription();
			countryLabel.text = _playerData.Country;

			int age = DateTime.Now.Year - _playerData.BirthDate.Year;
			if (_playerData.BirthDate.Date > DateTime.Now.AddYears(-age))
			{
				age--;
			}
			ageLabel.text = $"{age} ({_playerData.BirthDate:dd.MM.yyyy})";
		}

		protected override void ClearStateChildren()
		{
			_playerData = null;
			SetDefaultLogo();

			if (playerNameLabel != null) playerNameLabel.text = string.Empty;
			if (clubTitleLabel != null) clubTitleLabel.text = "Клуб:";
			if (clubLabel != null) clubLabel.text = string.Empty;
			Utils.SetAdminLinkInteractive(clubButton, false);
			editPlayerButton?.Display(false);
			if (positionLabel != null) positionLabel.text = string.Empty;
			if (countryLabel != null) countryLabel.text = string.Empty;
			if (ageLabel != null) ageLabel.text = string.Empty;
			if (costLabel != null) costLabel.text = string.Empty;
			if (contractEndLabel != null) contractEndLabel.text = string.Empty;

			HideAllSubPanels();
			transfersSubPanel?.ClearState();
		}

		protected override void InitializeEvents()
		{
			backButton.clicked += () => panelsContainer.GoBack();

			if (clubButton != null)
			{
				clubButton.clicked += () =>
				{
					if (_playerData?.ClubInfo == null || _playerData.ClubInfo.Value.ClubId <= 0) return;
					panelsContainer?.GoToPanel<ClubPanel>(_playerData.ClubInfo.Value.ClubId);
				};
			}

			editPlayerButton.clicked += () =>
			{
				if (_playerData == null || _playerData.IsDeactivated) return;
				panelsContainer.GoToPanel<UpdatePlayerPanel>(_playerData.PlayerId);
			};

			if (transfersTabButton != null)
			{
				transfersTabButton.clicked += () =>
				{
					if (_playerData == null) return;
					GoToPanel<PlayerTransfersSubPanel, int>(_playerData.PlayerId);
				};
			}
		}

		protected override void InitializeStateChildren()
		{
			editPlayerButton?.Display(false);
		}
	}
}