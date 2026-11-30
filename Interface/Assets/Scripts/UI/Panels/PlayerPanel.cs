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
			clubLabel = this.Q<Label>("ClubLabel");
			positionLabel = this.Q<Label>("PositionLabel");
			countryLabel = this.Q<Label>("CountryLabel");
			ageLabel = this.Q<Label>("AgeLabel");
			costLabel = this.Q<Label>("CostLabel");
			contractEndLabel = this.Q<Label>("ContractEndLabel");

			costContainer = this.Q<VisualElement>("CostContainer");
			contractEndContainer = this.Q<VisualElement>("ContractEndContainer");

			playerPhotoImage = this.Q<Image>("PlayerPhotoImage");
			editPlayerButton = this.Q<Button>("EditPlayerButton");
			backButton = this.Q<Button>("BackButton");

			transfersTabButton = this.Q<Button>("TransfersTabButton");
			transfersSubPanel = this.Q<PlayerTransfersSubPanel>();

			InitializeEvents();
		}

		public override async void InitializeEntity(int entityId)
		{
			ClearState();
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

					transfersSubPanel?.SetData(_playerData.PlayerId);
					GoToPanel<PlayerTransfersSubPanel, int>(_playerData.PlayerId);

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

			playerNameLabel.text = _playerData.FullName;
			clubLabel.text = !hasClub ? "Вільний агент" : _playerData.ClubInfo.Value.ClubName;
			positionLabel.text = _playerData.Position.GetEnumDescription();
			countryLabel.text = _playerData.Country;

			int age = DateTime.Now.Year - _playerData.BirthDate.Year;
			if (_playerData.BirthDate.Date > DateTime.Now.AddYears(-age))
			{
				age--;
			}
			ageLabel.text = $"{age} ({_playerData.BirthDate:dd.MM.yyyy})";
		}

		public override void ClearState()
		{
			_playerData = null;
			SetDefaultLogo();

			if (playerNameLabel != null) playerNameLabel.text = string.Empty;
			if (clubLabel != null) clubLabel.text = string.Empty;
			if (positionLabel != null) positionLabel.text = string.Empty;
			if (countryLabel != null) countryLabel.text = string.Empty;
			if (ageLabel != null) ageLabel.text = string.Empty;
			if (costLabel != null) costLabel.text = string.Empty;
			if (contractEndLabel != null) contractEndLabel.text = string.Empty;

			transfersSubPanel?.ClearState();
		}

		protected override void InitializeEvents()
		{
			backButton.clicked += () => panelsContainer.GoBack();

			editPlayerButton.clicked += () =>
			{
				if (_playerData == null) return;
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
			AccountType accountType = Utils.GetAccountType(PlayerPrefs.GetString("accessToken", string.Empty));
			editPlayerButton?.Display(accountType == AccountType.Admin);
		}
	}
}