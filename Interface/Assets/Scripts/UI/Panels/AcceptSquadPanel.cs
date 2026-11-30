using DTO;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;

namespace UIElements
{
	public class PendingSquadRequestDTO
	{
		public int RequestId { get; set; }
		public int PlayerId { get; set; }
		public string PlayerName { get; set; }
		public MatchPosition Position { get; set; }
		public int MatchId { get; set; }
		public string MatchName { get; set; }
		public SquadPlayerStatus PlayerStatus { get; set; }
	}

	[UxmlElement]
	public partial class AcceptSquadPanel : Panel
	{
		[UxmlAttribute] public VisualTreeAsset PendingPlayerRowTemplate { get; set; }

		private PagesContainer pagesContainer;
		private ScrollView pendingPlayersList;
		private Button confirmButton;

		private List<PendingSquadRequestDTO> _pendingRequests = new List<PendingSquadRequestDTO>();

		protected override void InitializeOnce()
		{
			base.InitializeOnce();

			pendingPlayersList = this.Q<ScrollView>("PendingPlayersList");
			confirmButton = this.Q<Button>("ConfirmButton");
			pagesContainer = this.panel.visualTree.Q<PagesContainer>();

			AssignTabButton("SquadTabButton");
			InitializeEvents();
		}

		protected override async void InitializeStateChildren()
		{
			ClearState();

			var allRequests = await FetchPendingRequests();
			if (allRequests != null)
			{
				_pendingRequests = allRequests.Where(r => r.PlayerStatus != SquadPlayerStatus.Accepted).ToList();
				RefreshUI();
			}
		}

		public override void ClearState()
		{
			_pendingRequests?.Clear();
			pendingPlayersList?.Clear();
			confirmButton?.SetEnabled(false);
		}

		private void RefreshUI()
		{
			pendingPlayersList.Clear();

			if (_pendingRequests.Count == 0)
			{
				var emptyLabel = new Label("Немає заявок для розгляду.")
				{
					style =
					{
						fontSize = 20,
						marginTop = 20,
						unityTextAlign = TextAnchor.MiddleCenter
					}
				};
				emptyLabel.AddToClassList("white");
				pendingPlayersList.Add(emptyLabel);
				confirmButton.SetEnabled(false);
				return;
			}

			confirmButton.SetEnabled(true);

			foreach (var request in _pendingRequests)
			{
				RenderPlayerRow(request);
			}
		}

		private void RenderPlayerRow(PendingSquadRequestDTO request)
		{
			var row = PendingPlayerRowTemplate.Instantiate();

			var labels = row.Query<Label>().ToList();
			if (labels.Count >= 3)
			{
				labels[0].text = request.PlayerName;
				labels[1].text = request.Position.GetEnumDescription();
				labels[2].text = request.MatchName;
			}

			var decisionDropdown = row.Q<DropdownField>("DecisionDropdown");
			if (decisionDropdown == null) return;

			decisionDropdown.value = request.PlayerStatus switch
			{
				SquadPlayerStatus.InReview => "У розгляді",
				SquadPlayerStatus.Rejected => "Не підтверджений",
				_ => "Підтверджений"
			};

			decisionDropdown.RegisterValueChangedCallback(evt =>
			{
				request.PlayerStatus = evt.newValue switch
				{
					"У розгляді" => SquadPlayerStatus.InReview,
					"Підтверджений" => SquadPlayerStatus.Accepted,
					"Не підтверджений" => SquadPlayerStatus.Rejected,
					_ => request.PlayerStatus
				};
			});

			pendingPlayersList.Add(row);
		}

		private async Task SubmitDecisions()
		{
			if (_pendingRequests.Count == 0) return;

			confirmButton.SetEnabled(false);

			string url = "https://localhost:7185/goalasso-football/matches/review-squads";
			string jsonData = JsonConvert.SerializeObject(_pendingRequests);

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
					pagesContainer.ShowSuccess("Ваш вибір успішно підтверджено");
					InitializeStateChildren();
				}
				else
				{
					pagesContainer.ShowError(request.downloadHandler == null || string.IsNullOrEmpty(request.downloadHandler.text) ? request.error : request.downloadHandler.text);
					confirmButton.SetEnabled(true);
				}
			}
		}

		private async Task<List<PendingSquadRequestDTO>> FetchPendingRequests()
		{
			string url = "https://localhost:7185/goalasso-football/matches/pending-squads";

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
					return JsonConvert.DeserializeObject<List<PendingSquadRequestDTO>>(request.downloadHandler.text);
				}

				pagesContainer?.ShowError(request.downloadHandler == null || string.IsNullOrEmpty(request.downloadHandler.text) ? request.error : request.downloadHandler.text);
				return new List<PendingSquadRequestDTO>();
			}
		}

		protected override void InitializeEvents()
		{
			confirmButton.clicked += async () => await SubmitDecisions();
		}
	}
}