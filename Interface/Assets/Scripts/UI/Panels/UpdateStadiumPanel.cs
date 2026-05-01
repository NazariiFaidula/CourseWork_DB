using DTO;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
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

		// Поля вводу
		private TextField stadiumNameInput;

		private IntegerField capacityInput;

		// Кнопки та сповіщення
		private Button saveButton;
		private Button deleteButton;
		private Button cancelButton;

		private int _currentStadiumId;

		private PagesContainer pagesContainer;

		protected override void InitializeOnce()
		{
			base.InitializeOnce();
			pagesContainer = this.panel.visualTree.Q<PagesContainer>();
			panelsContainer = this.panel.visualTree.Q<PanelsContainer>();

			// Пошук елементів за іменами з вашої розмітки
			stadiumNameInput = this.Q<TextField>("StadiumNameInput");

			capacityInput = this.Q<IntegerField>("CapacityInput");

			saveButton = this.Q<Button>("SaveStadiumButton");
			deleteButton = this.Q<Button>("DeleteStadiumButton");
			cancelButton = this.Q<Button>("CancelButton");

			InitializeEvents();
		}

		public override async void InitializeEntity(int entityId)
		{
			_currentStadiumId = entityId;
			ClearState();

			// Завантажуємо дані тренера
			await LoadCurrentStadiumData(entityId);
		}

		private async Task LoadCurrentStadiumData(int id)
		{
			// Припускаємо, що ендпоіт такий самий за структурою, як у гравців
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

				stadiumNameInput.value = data.Name;
				capacityInput.value = data.Capacity;
			}
			else
			{
				pagesContainer.ShowError(request.downloadHandler == null || string.IsNullOrEmpty(request.downloadHandler.text) ? request.error : request.downloadHandler.text);
			}
		}

		protected override void InitializeEvents()
		{
			saveButton.clicked += async () => {
				if (AreFieldsValid()) await UpdateStadium();
			};

			// Кнопка деактивації
			deleteButton.clicked += async () => await DeleteStadium();

			// Кнопка скасування (повернення на попередню панель, наприклад, список тренерів або деталі)
			cancelButton.clicked += () => {
				panelsContainer.GoBack();
			};
		}

		private async Task UpdateStadium()
		{
			string url = $"https://localhost:7185/goalasso-football/stadiums/update";

			// Використовуємо Dictionary або DTO для JSON
			var updateData = new StadiumGetDTO
			{
				StadiumId = _currentStadiumId,
				Name = stadiumNameInput.text,
				Capacity = capacityInput.value
			};

			string json = JsonConvert.SerializeObject(updateData);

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
		}

		private async Task DeleteStadium()
		{
			string url = $"https://localhost:7185/goalasso-football/stadiums/deactivate/{_currentStadiumId}";
			using (UnityWebRequest request = UnityWebRequest.Delete(url))
			{
				request.SetRequestHeader("Authorization", "Bearer " + PlayerPrefs.GetString("accessToken"));
				await request.SendWebRequest();

				if (request.result != UnityWebRequest.Result.Success)
					pagesContainer.ShowError(request.downloadHandler == null || string.IsNullOrEmpty(request.downloadHandler.text) ? request.error : request.downloadHandler.text);
				else
					pagesContainer.ShowSuccess("Стадіон деактивовано");
			}
		}

		private bool AreFieldsValid()
		{
			// Валідація ПІБ
			if (stadiumNameInput.text.Length < 3 || stadiumNameInput.text.Length > 30)
			{
				pagesContainer.ShowError("Довжина назви стадіону має бути від 3 до 30 символів");
				return false;
			}
			if (!Regex.IsMatch(stadiumNameInput.text, @"^[А-Яа-яІіЇїЄє '-]+$"))
			{
				pagesContainer.ShowError("Ім'я стадіону введено некоректно (дозволено лише кирилицю)");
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
			if (stadiumNameInput != null)
			{
				stadiumNameInput.value = string.Empty;
			}
			if (capacityInput != null)
			{
				capacityInput.value = 0;
			}
		}

		protected override void InitializeStateChildren() { }
	}
}