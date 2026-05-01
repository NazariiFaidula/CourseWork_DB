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
	public partial class StadiumPanel : EntityPanel
	{
		private PanelsContainer panelsContainer;
		private Label stadiumNameLabel;
		private Label cityLabel;
		private Label countryLabel;

		private StadiumDTO _stadiumData;

		[UxmlAttribute]
		public Texture2D DefaultPhoto;

		private Button editStadiumButton;
		private Button backButton;

		protected override void InitializeOnce()
		{
			base.InitializeOnce();
			panelsContainer = this.panel.visualTree.Q<PanelsContainer>();
			stadiumNameLabel = this.Q<Label>("StadiumNameLabel");
			cityLabel = this.Q<Label>("CityLabel");
			countryLabel = this.Q<Label>("CountryLabel");

			editStadiumButton = this.Q<Button>("EditStadiumButton");
			backButton = this.Q<Button>("BackButton");

			InitializeEvents();
		}

		public override async void InitializeEntity(int entityId)
		{
			ClearState();
			await LoadStadiumDetails(entityId);
		}

		private async Task LoadStadiumDetails(int stadiumId)
		{
			string url = $"https://localhost:7185/goalasso-football/stadiums?stadiumId={stadiumId}";
			using (UnityWebRequest request = UnityWebRequest.Get(url))
			{
				await request.SendWebRequest();
				if (request.result == UnityWebRequest.Result.Success)
				{
					Debug.Log(request.downloadHandler.text);
					_stadiumData = JsonConvert.DeserializeObject<StadiumDTO>(request.downloadHandler.text);
					UpdateHeaderUI();
				}
				else
				{
					Debug.LogError(request.error);
				}
			}
		}

		private void UpdateHeaderUI()
		{
			if (_stadiumData == null) return;

			stadiumNameLabel.text = _stadiumData.Name;
			cityLabel.text = _stadiumData.City;
			countryLabel.text = _stadiumData.Country;
		}

		public override void ClearState()
		{
			_stadiumData = null;
		}

		protected override void InitializeEvents()
		{
			backButton.clicked += () =>
			{
				panelsContainer.GoBack();
			};

			editStadiumButton.clicked += () => {
				panelsContainer.GoToPanel<UpdateStadiumPanel>(_stadiumData.StadiumId);
			};
		}

		protected override void InitializeStateChildren()
		{
			AccountType accountType = Utils.GetAccountType(PlayerPrefs.GetString("accessToken", string.Empty));
			Debug.Log(accountType);
			if (accountType == AccountType.Admin)
			{
				editStadiumButton.Display(true);
			}
			else
			{
				editStadiumButton.Display(false);
			}
		}
	}
}