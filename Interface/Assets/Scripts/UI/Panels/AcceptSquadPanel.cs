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
	public class PendingSquadRequestDTO
	{
		public int RequestId { get; set; }
		public int PlayerId { get; set; }
		public string PlayerName { get; set; }
		public MatchPosition Position { get; set; }
		public int MatchId { get; set; }
		public string MatchName { get; set; }
		public PlayerStatus PlayerStatus { get; set; }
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
				// Показуємо тільки ті, що "У розгляді" або "Відхилені"
				_pendingRequests = allRequests.Where(r => r.PlayerStatus != PlayerStatus.Accepted).ToList();
				RefreshUI();
			}
		}

		public override void ClearState()
		{
			_pendingRequests?.Clear();
			pendingPlayersList?.Clear();
		}

		private void RefreshUI()
		{
			pendingPlayersList.Clear();

			if (_pendingRequests.Count == 0)
			{
				var emptyLabel = new Label("Немає заявок для розгляду.") { style = { fontSize = 20, marginTop = 20, unityTextAlign = TextAnchor.MiddleCenter } };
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
				labels[1].text = Enums.GetEnumDescription(request.Position); // Або напишіть розширення для перекладу
				labels[2].text = request.MatchName;
			}

			var decisionDropdown = row.Q<DropdownField>("DecisionDropdown");

			// Початкове значення з enum
			if (request.PlayerStatus == PlayerStatus.InReview) decisionDropdown.value = "У розгляді";
			else if (request.PlayerStatus == PlayerStatus.Rejected) decisionDropdown.value = "Не підтверджений";
			else decisionDropdown.value = "Підтверджений";

			decisionDropdown.RegisterValueChangedCallback(evt => {
				switch (evt.newValue)
				{
					case "У розгляді":
						request.PlayerStatus = PlayerStatus.InReview;
						break;
					case "Підтверджений":
						request.PlayerStatus = PlayerStatus.Accepted;
						break;
					case "Не підтверджений":
						request.PlayerStatus = PlayerStatus.Rejected;
						break;
				}
			});

			pendingPlayersList.Add(row);
		}

		private async Task SubmitDecisions()
		{
			confirmButton.SetEnabled(false);

			// Для прикладу відправляємо всі, або можна фільтрувати лише змінені
			if (_pendingRequests.Count == 0) return;

			string url = "https://localhost:7185/goalasso-football/matches/review-squads";
			string jsonData = JsonConvert.SerializeObject(_pendingRequests);

			using (UnityWebRequest request = UnityWebRequest.Post(url, jsonData, "application/json"))
			{
				// Додаємо Bearer токен із PlayerPrefs
				string token = PlayerPrefs.GetString("accessToken");
				if (!string.IsNullOrEmpty(token))
				{
					request.SetRequestHeader("Authorization", "Bearer " + token);
				}

				var operation = request.SendWebRequest();
				while (!operation.isDone) await Task.Yield();

				if (request.result == UnityWebRequest.Result.Success)
				{
					InitializeStateChildren();
					pagesContainer.ShowSuccess("Ваш вибір успішно підвтерджено");
				}
				else
				{
					Debug.Log(request.downloadHandler.text);
					pagesContainer.ShowError(request.downloadHandler == null || string.IsNullOrEmpty(request.downloadHandler.text) ? request.error : request.downloadHandler.text);
					confirmButton.SetEnabled(true);
				}
			}
		}

		private async Task<List<PendingSquadRequestDTO>> FetchPendingRequests()
		{
			string url = $"https://localhost:7185/goalasso-football/matches/pending-squads";

			using (UnityWebRequest request = UnityWebRequest.Get(url))
			{
				// Додаємо Bearer токен із PlayerPrefs
				string token = PlayerPrefs.GetString("accessToken");
				if (!string.IsNullOrEmpty(token))
				{
					request.SetRequestHeader("Authorization", "Bearer " + token);
				}

				var operation = request.SendWebRequest();
				while (!operation.isDone) await Task.Yield();

				if (request.result == UnityWebRequest.Result.Success)
				{
					Debug.Log(request.downloadHandler.text);
					return JsonConvert.DeserializeObject<List<PendingSquadRequestDTO>>(request.downloadHandler.text);
				}

				Debug.LogError($"Помилка завантаження заявок: {request.error}");
				return new List<PendingSquadRequestDTO>();
			}
		}

		protected override void InitializeEvents()
		{
			confirmButton.clicked += async () => await SubmitDecisions();
		}
	}
}