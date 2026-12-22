using DTO;
using Newtonsoft.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class UpdateStadiumPanel : EntityPanel
	{
		private PanelsContainer panelsContainer;
		private PagesContainer pagesContainer;

		private TextField stadiumNameInput;
		private IntegerField capacityInput;

		private Button saveButton;
		private Button deleteButton;
		private Button cancelButton;

		private int _currentStadiumId;

		protected override void InitializeOnce()
		{
			base.InitializeOnce();
			pagesContainer = this.panel.visualTree.Q<PagesContainer>();
			panelsContainer = this.panel.visualTree.Q<PanelsContainer>();

			stadiumNameInput = this.Q<TextField>("StadiumNameField");
			capacityInput = this.Q<IntegerField>("StadiumCapacityField");
			Utils.ConfigureDigitsOnly(capacityInput);

			saveButton = this.Q<Button>("SaveStadiumButton");
			deleteButton = this.Q<Button>("DeleteStadiumButton");
			cancelButton = this.Q<Button>("CancelButton");

			InitializeEvents();
		}

		public override async void InitializeEntity(int entityId)
		{
			_currentStadiumId = entityId;
			ClearStateChildren();

			await LoadCurrentStadiumData(entityId);
		}

		private async Task LoadCurrentStadiumData(int id)
		{
			string url = $"https://localhost:7185/goalasso-football/stadiums/full-info?stadiumId={id}";
			using UnityWebRequest request = UnityWebRequest.Get(url);

			string token = PlayerPrefs.GetString("accessToken");
			if (!string.IsNullOrEmpty(token))
			{
				request.SetRequestHeader("Authorization", "Bearer " + token);
			}

			await request.SendWebRequest();

			if (request.result == UnityWebRequest.Result.Success)
			{
				var data = JsonConvert.DeserializeObject<StadiumGetDTO>(request.downloadHandler.text);
				if (data == null) return;

				if (stadiumNameInput != null) stadiumNameInput.value = data.Name ?? string.Empty;
				if (capacityInput != null) capacityInput.value = data.Capacity;
			}
			else
			{
				pagesContainer.ShowError(Utils.ExtractErrorMessage(request));
			}
		}

		protected override void InitializeEvents()
		{
			saveButton.clicked += async () =>
			{
				if (AreFieldsValid()) await UpdateStadium();
			};

			deleteButton.clicked += async () => await DeleteStadium();
			cancelButton.clicked += () => panelsContainer.GoBack();
		}

		private async Task UpdateStadium()
		{
			string url = $"https://localhost:7185/goalasso-football/stadiums/update/{_currentStadiumId}";

			var updateData = new StadiumGetDTO
			{
				StadiumId = _currentStadiumId,
				Name = stadiumNameInput.value.Trim(),
				Capacity = capacityInput.value
			};

			string json = JsonConvert.SerializeObject(updateData);
			saveButton.SetEnabled(false);

			using (UnityWebRequest request = UnityWebRequest.Put(url, json))
			{
				request.SetRequestHeader("Content-Type", "application/json");
				request.SetRequestHeader("Authorization", "Bearer " + PlayerPrefs.GetString("accessToken"));

				await request.SendWebRequest();

				if (request.result != UnityWebRequest.Result.Success)
				{
					pagesContainer.ShowError(Utils.ExtractErrorMessage(request));
				}
				else
				{
					string successMsg = Utils.ExtractMessage(request.downloadHandler?.text, "Дані стадіону оновлено");
					pagesContainer.ShowSuccess(successMsg);
				}
			}

			saveButton.SetEnabled(true);
		}

		private async Task DeleteStadium()
		{
			string url = $"https://localhost:7185/goalasso-football/stadiums/delete/{_currentStadiumId}";
			deleteButton.SetEnabled(false);

			using (UnityWebRequest request = UnityWebRequest.Delete(url))
			{
				request.downloadHandler = new DownloadHandlerBuffer();
				request.SetRequestHeader("Authorization", "Bearer " + PlayerPrefs.GetString("accessToken"));
				await request.SendWebRequest();

				if (request.result != UnityWebRequest.Result.Success)
				{
					pagesContainer.ShowError(Utils.ExtractErrorMessage(request));
					deleteButton.SetEnabled(true);
				}
				else
				{
					string responseText = request.downloadHandler?.text;
					bool wasDeleted = Utils.WasEntityDeleted(responseText);
					string successMsg = Utils.ExtractMessage(responseText, wasDeleted ? "Стадіон успішно видалено" : "Стадіон деактивовано");
					pagesContainer.ShowSuccess(successMsg);
					panelsContainer.GoBackAfterDelete<UpdateStadiumPanel>(_currentStadiumId, wasDeleted);
				}
			}
		}


		private bool AreFieldsValid()
		{
			if (!Utils.ValidateStadiumName(stadiumNameInput.value, pagesContainer))
			{
				return false;
			}

			if (capacityInput.value <= 0)
			{
				pagesContainer.ShowError("Вмістимість стадіону має бути більше 0");
				return false;
			}

			return true;
		}

		protected override void ClearStateChildren()
		{
			if (stadiumNameInput != null) stadiumNameInput.value = string.Empty;
			if (capacityInput != null) capacityInput.value = 0;
			if (saveButton != null) saveButton.SetEnabled(true);
			if (deleteButton != null) deleteButton.SetEnabled(true);
		}

		protected override void InitializeStateChildren() { }
	}
}