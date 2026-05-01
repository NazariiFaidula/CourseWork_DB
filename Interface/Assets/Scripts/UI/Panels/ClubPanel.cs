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
	public partial class ClubPanel : EntityPanel
	{
		private PanelsContainer panelsContainer;
		private Label clubNameLabel;
		private Label stadiumNameLabel;
		private Label stadiumCapacityLabel;
		private Label stadiumLocationLabel;

		// Елемент для відображення логотипу
		private Image clubLogoImage;

		private ClubDTO _clubData;

		[UxmlAttribute]
		public Texture2D defaultLogo;

		private Button editClubButton;
		private Button backButton;

		protected override void InitializeOnce()
		{
			base.InitializeOnce();
			panelsContainer = this.panel.visualTree.Q<PanelsContainer>();
			clubNameLabel = this.Q<Label>("ClubNameLabel");
			stadiumNameLabel = this.Q<Label>("StadiumNameLabel");
			stadiumCapacityLabel = this.Q<Label>("StadiumCapacityLabel");
			stadiumLocationLabel = this.Q<Label>("StadiumLocationLabel");

			clubLogoImage = this.Q<Image>("ClubLogoImage");
			editClubButton = this.Q<Button>("EditClubButton");

			backButton = this.Q<Button>("BackButton");

			InitializeEvents();
		}

		public override async void InitializeEntity(int entityId)
		{
			ClearState();
			await LoadClubDetails(entityId);
		}

		private async Task LoadClubDetails(int clubId)
		{
			string url = $"https://localhost:7185/goalasso-football/clubs?clubId={clubId}";
			using (UnityWebRequest request = UnityWebRequest.Get(url))
			{
				// Використовуємо твій awaiter для UnityWebRequest
				await request.SendWebRequest();

				if (request.result == UnityWebRequest.Result.Success)
				{
					_clubData = JsonConvert.DeserializeObject<ClubDTO>(request.downloadHandler.text);
					UpdateHeaderUI();

					// Завантажуємо картинку окремим викликом
					await LoadClubLogo(_clubData.LogoPhoto);
				}
				else
				{
					Debug.LogError($"Помилка завантаження даних клубу: {request.error}");
				}
			}
		}

		private async Task LoadClubLogo(string logoUrl)
		{
			// Якщо бекенд повернув null (немає ні фото, ні дефолту)
			if (string.IsNullOrEmpty(logoUrl))
			{
				SetDefaultLogo();
				return;
			}

			using (UnityWebRequest logoRequest = UnityWebRequestTexture.GetTexture(logoUrl))
			{
				await logoRequest.SendWebRequest();

				if (logoRequest.result == UnityWebRequest.Result.Success)
				{
					// Отримуємо текстуру та призначаємо її елементу
					Texture2D texture = DownloadHandlerTexture.GetContent(logoRequest);
					clubLogoImage.image = texture;
				}
				else
				{
					SetDefaultLogo();
				}
			}
		}

		private void SetDefaultLogo()
		{
			clubLogoImage.image = null;
		}

		private void UpdateHeaderUI()
		{
			if (_clubData == null) return;

			clubNameLabel.text = _clubData.ClubName;
			stadiumNameLabel.text = _clubData.StadiumInfo.StadiumName;
			stadiumCapacityLabel.text = _clubData.StadiumInfo.Capacity.ToString();
			stadiumLocationLabel.text = $"{_clubData.StadiumInfo.City}, {_clubData.StadiumInfo.Country}";
		}

		public override void ClearState()
		{
			_clubData = null;
			if (clubLogoImage != null) clubLogoImage.image = null;
		}

		protected override void InitializeEvents()
		{
			backButton.clicked += () =>
			{
				panelsContainer.GoBack();
			};

			editClubButton.clicked += () => {
				panelsContainer.GoToPanel<UpdateClubPanel>(_clubData.ClubId);
			};
		}

		protected override void InitializeStateChildren()
		{
			AccountType accountType = Utils.GetAccountType(PlayerPrefs.GetString("accessToken", string.Empty));
			Debug.Log(accountType);
			if (accountType == AccountType.Admin)
			{
				editClubButton.Display(true);
			}
			else
			{
				editClubButton.Display(false);
			}
		}
	}
}