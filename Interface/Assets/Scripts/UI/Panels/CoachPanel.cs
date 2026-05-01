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
	public partial class CoachPanel : EntityPanel
	{
		private PanelsContainer panelsContainer;
		private Label coachNameLabel;
		private Label clubLabel;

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
					Debug.Log(request.downloadHandler.text);
					_coachData = JsonConvert.DeserializeObject<CoachDTO>(request.downloadHandler.text);
					UpdateHeaderUI();
					//GoToPanel<MatchesSubPanel, CoachDTO>(_coachData);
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
			clubLabel.text = _coachData.CurrentClub == null ? "Не в клубі" : _coachData.CurrentClub.ClubName;
		}

		public override void ClearState()
		{
			_coachData = null;
		}

		protected override void InitializeEvents()
		{
			backButton.clicked += () =>
			{
				panelsContainer.GoBack();
			};

			editCoachButton.clicked += () => {
				panelsContainer.GoToPanel<UpdateCoachPanel>(_coachData.CoachId);
			};
		}

		protected override void InitializeStateChildren()
		{
			AccountType accountType = Utils.GetAccountType(PlayerPrefs.GetString("accessToken", string.Empty));
			Debug.Log(accountType);
			if (accountType == AccountType.Admin)
			{
				editCoachButton.Display(true);
			}
			else
			{
				editCoachButton.Display(false);
			}
		}
	}
}