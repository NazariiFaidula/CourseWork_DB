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
					Debug.Log(request.downloadHandler.text);
					_playerData = JsonConvert.DeserializeObject<PlayerDTO>(request.downloadHandler.text);
					UpdateHeaderUI();

					await LoadPlayerPhoto(_playerData.Photo);
					//GoToPanel<MatchesSubPanel, PlayerDTO>(_playerData);
				}
				else
				{
					Debug.LogError(request.error);
				}
			}
		}

		private async Task LoadPlayerPhoto(string photoUrl)
		{
			// Якщо бекенд повернув null (немає ні фото, ні дефолту)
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
					// Отримуємо текстуру та призначаємо її елементу
					Texture2D texture = DownloadHandlerTexture.GetContent(photoRequest);
					playerPhotoImage.image = texture;
				}
				else
				{
					SetDefaultLogo();
				}
			}
		}

		private void SetDefaultLogo()
		{
			playerPhotoImage.image = null;
		}

		private void UpdateHeaderUI()
		{
			if (_playerData == null) return;

			if(_playerData.ClubInfo != null)
			{
				costContainer.Display(true);
				contractEndContainer.Display(true);
				costLabel.text = $"{_playerData.Cost.Value} $";
				contractEndLabel.text = _playerData.ContractEndDate.Value.ToString("dd.MM.yyyy");
			}
			else
			{
				UnityEngine.Debug.Log(costContainer.resolvedStyle.display);
				costContainer.Display(false);
				contractEndContainer.Display(false);
			}

			playerNameLabel.text = _playerData.FullName;
			clubLabel.text = _playerData.ClubInfo == null ? "Вільний агент" : _playerData.ClubInfo.Value.ClubName;
			positionLabel.text = Enums.GetEnumDescription(_playerData.Position);
			countryLabel.text = _playerData.Country;
			int age = DateTime.Now.Year - _playerData.BirthDate.Year;

			if (_playerData.BirthDate.Date > DateTime.Now.AddYears(-age))
			{
				age--;
			}
			ageLabel.text = $"{age} ({_playerData.BirthDate.ToString("dd.MM.yyyy")})";
		}

		public override void ClearState()
		{
			_playerData = null;
			if (playerPhotoImage != null) playerPhotoImage.image = null;
		}

		protected override void InitializeEvents()
		{
			backButton.clicked += () =>
			{
				panelsContainer.GoBack();
			};

			editPlayerButton.clicked += () => {
				panelsContainer.GoToPanel<UpdatePlayerPanel>(_playerData.PlayerId);
			};
		}

		protected override void InitializeStateChildren()
		{
			AccountType accountType = Utils.GetAccountType(PlayerPrefs.GetString("accessToken", string.Empty));
			Debug.Log(accountType);
			if (accountType == AccountType.Admin)
			{
				editPlayerButton.Display(true);
			}
			else
			{
				editPlayerButton.Display(false);
			}
		}
	}
}