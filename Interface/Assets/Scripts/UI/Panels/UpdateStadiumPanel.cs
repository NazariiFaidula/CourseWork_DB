using DTO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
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

			saveButton = this.Q<Button>("SaveStadiumButton");
			deleteButton = this.Q<Button>("DeleteStadiumButton");
			cancelButton = this.Q<Button>("CancelButton");

			InitializeEvents();
		}

		public override async void InitializeEntity(int entityId)
		{
			_currentStadiumId = entityId;
			ClearState();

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
				pagesContainer.ShowError(request.downloadHandler == null || string.IsNullOrEmpty(request.downloadHandler.text) ? request.error : request.downloadHandler.text);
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
					pagesContainer.ShowError(request.downloadHandler == null || string.IsNullOrEmpty(request.downloadHandler.text) ? request.error : request.downloadHandler.text);
				else
					pagesContainer.ShowSuccess("Дані стадіону оновлено");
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
					pagesContainer.ShowError(request.downloadHandler == null || string.IsNullOrEmpty(request.downloadHandler.text) ? request.error : request.downloadHandler.text);
					deleteButton.SetEnabled(true);
				}
				else
				{
					string successMsg = ExtractMessage(request.downloadHandler?.text, "Стадіон успішно видалено/деактивовано");
					pagesContainer.ShowSuccess(successMsg);
					panelsContainer.GoBack(true);
				}
			}
		}

		private static string ExtractMessage(string responseText, string fallback)
		{
			if (string.IsNullOrWhiteSpace(responseText)) return fallback;
			try
			{
				var obj = JObject.Parse(responseText);
				string msg = (string)obj["message"];
				return string.IsNullOrWhiteSpace(msg) ? fallback : msg;
			}
			catch
			{
				return responseText;
			}
		}

		private bool AreFieldsValid()
		{
			string stadiumName = stadiumNameInput.value?.Trim() ?? string.Empty;

			if (stadiumName.Length < 3 || stadiumName.Length > 50)
			{
				pagesContainer.ShowError("Довжина назви стадіону має бути від 3 до 50 символів");
				return false;
			}
			if (!Regex.IsMatch(stadiumName, @"^[А-Яа-яІіЇїЄє0-9 '/-]+$"))
			{
				pagesContainer.ShowError("Назву стадіону введено некоректно");
				return false;
			}

			if (capacityInput.value <= 0)
			{
				pagesContainer.ShowError("Вмістимість стадіону має бути більше 0");
				return false;
			}

			return true;
		}

		public override void ClearState()
		{
			if (stadiumNameInput != null) stadiumNameInput.value = string.Empty;
			if (capacityInput != null) capacityInput.value = 0;
			if (saveButton != null) saveButton.SetEnabled(true);
			if (deleteButton != null) deleteButton.SetEnabled(true);
		}

		protected override void InitializeStateChildren() { }
	}
}