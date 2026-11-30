using DTO;
using Newtonsoft.Json;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class CoachPanel : EntityPanel
	{
		private PanelsContainer panelsContainer;
		private Label coachNameLabel;
		private Label clubLabel;
		private Button clubButton;

		private CoachDTO _coachData;

		[UxmlAttribute]
		public Texture2D DefaultPhoto;

		private Button editCoachButton;
		private Button backButton;

		protected override void InitializeOnce()
		{
			base.InitializeOnce();
			panelsContainer = this.panel.visualTree.Q<PanelsContainer>();
			coachNameLabel = this.Q<Label>("CoachNameLabel");
			clubLabel = this.Q<Label>("ClubLabel");
			clubButton = this.Q<Button>("ClubButton");

			editCoachButton = this.Q<Button>("EditCoachButton");
			backButton = this.Q<Button>("BackButton");

			InitializeEvents();
		}

		public override async void InitializeEntity(int entityId)
		{
			ClearState();
			await LoadCoachDetails(entityId);
		}

		private async Task LoadCoachDetails(int coachId)
		{
			string url = $"https://localhost:7185/goalasso-football/coaches?coachId={coachId}";
			using (UnityWebRequest request = UnityWebRequest.Get(url))
			{
				await request.SendWebRequest();
				if (request.result == UnityWebRequest.Result.Success)
				{
					_coachData = JsonConvert.DeserializeObject<CoachDTO>(request.downloadHandler.text);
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
			if (_coachData == null) return;

			coachNameLabel.text = _coachData.Name;
			bool hasClub = _coachData.CurrentClub != null && _coachData.CurrentClub.ClubId > 0;
			clubLabel.text = hasClub ? _coachData.CurrentClub.ClubName : "Не в клубі";
			clubButton?.SetEnabled(hasClub);
		}

		public override void ClearState()
		{
			_coachData = null;
			if (coachNameLabel != null) coachNameLabel.text = string.Empty;
			if (clubLabel != null) clubLabel.text = string.Empty;
			clubButton?.SetEnabled(false);
		}

		protected override void InitializeEvents()
		{
			backButton.clicked += () => panelsContainer.GoBack();

			editCoachButton.clicked += () =>
			{
				if (_coachData == null) return;
				panelsContainer.GoToPanel<UpdateCoachPanel>(_coachData.CoachId);
			};

			if (clubButton != null)
			{
				clubButton.clicked += () =>
				{
					if (_coachData?.CurrentClub == null || _coachData.CurrentClub.ClubId <= 0) return;
					panelsContainer.GoToPanel<ClubPanel>(_coachData.CurrentClub.ClubId);
				};
			}
		}

		protected override void InitializeStateChildren()
		{
			AccountType accountType = Utils.GetAccountType(PlayerPrefs.GetString("accessToken", string.Empty));
			editCoachButton?.Display(accountType == AccountType.Admin);
		}
	}
}