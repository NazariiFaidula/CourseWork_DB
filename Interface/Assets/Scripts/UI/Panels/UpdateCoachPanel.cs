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
	public partial class UpdateCoachPanel : EntityPanel
	{
		private PanelsContainer panelsContainer;

		private PagesContainer pagesContainer;
		private TextField coachNameInput;

		private TextField coachEmailInput;

		private TextField passwordField;
		private Button passwordEyeButton;

		// Кнопки та сповіщення
		private Button updateButton;
		private Button deactivateButton;
		private Button cancelButton;

		private int _currentCoachId;

		protected override void InitializeOnce()
		{
			base.InitializeOnce();
			panelsContainer = this.panel.visualTree.Q<PanelsContainer>();

			pagesContainer = this.panel.visualTree.Q<PagesContainer>();
			coachNameInput = this.Q<TextField>("CoachNameInput");

			coachEmailInput = this.Q<TextField>("CoachEmailInput");

			passwordField = this.Q<TextField>("PasswordField");
			passwordEyeButton = this.Q<Button>("PasswordEyeButton");

			updateButton = this.Q<Button>("UpdateCoachButton");
			deactivateButton = this.Q<Button>("DeactivateCoachButton");
			cancelButton = this.Q<Button>("CancelButton");

			InitializeEvents();
		}

		public override async void InitializeEntity(int entityId)
		{
			_currentCoachId = entityId;
			ClearState();

			// Завантажуємо дані тренера
			await LoadCurrentCoachData(entityId);
		}

		private async Task LoadCurrentCoachData(int id)
		{
			// Припускаємо, що ендпоіт такий самий за структурою, як у гравців
			string url = $"https://localhost:7185/goalasso-football/coaches/full-info?coachId={id}";
			using UnityWebRequest request = UnityWebRequest.Get(url);

			string token = PlayerPrefs.GetString("accessToken");
			if (!string.IsNullOrEmpty(token))
			{
				request.SetRequestHeader("Authorization", "Bearer " + token);
			}

			await request.SendWebRequest();

			if (request.result == UnityWebRequest.Result.Success)
			{
				var data = JsonConvert.DeserializeObject<CoachGetDTO>(request.downloadHandler.text);

				coachNameInput.value = data.Name;
				coachEmailInput.value = data.Email;
				passwordField.value = string.Empty; // Пароль завжди порожній при завантаженні
			}
			else
			{
				pagesContainer.ShowError(request.downloadHandler == null || string.IsNullOrEmpty(request.downloadHandler.text) ? request.error : request.downloadHandler.text);
			}
		}

		protected override void InitializeEvents()
		{
			passwordEyeButton.clicked += () =>
			{
				passwordField.isPasswordField = !passwordField.isPasswordField;
				passwordEyeButton.SetActive(!passwordField.isPasswordField);
			};

			// Кнопка збереження
			updateButton.clicked += async () => {
				if (AreFieldsValid()) await UpdateCoach();
			};

			// Кнопка деактивації
			deactivateButton.clicked += async () => await DeactivateCoach();

			// Кнопка скасування (повернення на попередню панель, наприклад, список тренерів або деталі)
			cancelButton.clicked += () => {
				panelsContainer.GoBack(); 
			};
		}

		private async Task UpdateCoach()
		{
			string url = $"https://localhost:7185/goalasso-football/coaches/update?coachId={_currentCoachId}";

			// Використовуємо Dictionary або DTO для JSON
			var updateData = new CoachUpdateDTO
			{
				Name = coachNameInput.value,
				Email = coachEmailInput.value,
				Password = string.IsNullOrEmpty(passwordField.value) ? null : passwordField.value,
			};

			string json = JsonConvert.SerializeObject(updateData);

			using (UnityWebRequest request = UnityWebRequest.Put(url, json))
			{
				request.SetRequestHeader("Content-Type", "application/json");
				request.SetRequestHeader("Authorization", "Bearer " + PlayerPrefs.GetString("accessToken"));

				await request.SendWebRequest();

				if (request.result != UnityWebRequest.Result.Success)
				{
					pagesContainer.ShowError(request.downloadHandler == null || string.IsNullOrEmpty(request.downloadHandler.text) ? request.error : request.downloadHandler.text);
				}
				else
				{
					pagesContainer.ShowSuccess("Дані тренера оновлено");
				}
			}
		}

		private async Task DeactivateCoach()
		{
			string url = $"https://localhost:7185/goalasso-football/coaches/deactivate/{_currentCoachId}";

			using (UnityWebRequest request = UnityWebRequest.Delete(url))
			{
				// КРИТИЧНИЙ МОМЕНТ: додаємо обробник для завантаження відповіді
				request.downloadHandler = new DownloadHandlerBuffer();

				request.SetRequestHeader("Authorization", "Bearer " + PlayerPrefs.GetString("accessToken"));

				await request.SendWebRequest();

				if (request.result != UnityWebRequest.Result.Success)
				{
					pagesContainer.ShowError(request.downloadHandler == null || string.IsNullOrEmpty(request.downloadHandler.text) ? request.error : request.downloadHandler.text);
				}
				else
				{
					// Оскільки сервер повертає Ok(new { message = ... }), це буде JSON
					// Якщо хочете витягти просто текст, треба десеріалізувати
					pagesContainer.ShowSuccess("Тренера деактивовано");
				}
			}
		}

		private bool AreFieldsValid()
		{
			// Валідація ПІБ
			if (coachNameInput.text.Length < 3 || coachNameInput.text.Length > 50)
			{
				pagesContainer.ShowError("Довжина ПІБ тренера має бути від 3 до 50 символів");
				return false;
			}
			if (!Regex.IsMatch(coachNameInput.text, @"^[А-Яа-яІіЇїЄє '-]+$"))
			{
				pagesContainer.ShowError("Ім'я тренера введено некоректно (дозволено лише кирилицю)");
				return false;
			}

			// Валідація Email
			if (!Regex.IsMatch(coachEmailInput.text, @"^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$"))
			{
				pagesContainer.ShowError("E-mail введений некоректно");
				return false;
			}

			// Валідація пароля (тільки якщо він введений)
			if (!string.IsNullOrEmpty(passwordField.text))
			{
				if (passwordField.text.Length < 8 || passwordField.text.Length > 64)
				{
					pagesContainer.ShowError("Пароль має бути від 8 до 64 символів");
					return false;
				}
				if (!Regex.IsMatch(passwordField.text, @"^(?=.*[A-Za-z])(?=.*\d)(?=.*[\W_]).{8,64}$"))
				{
					pagesContainer.ShowError("Пароль повинен містити літери, цифри та спецсимволи");
					return false;
				}
			}

			return true;
		}

		public override void ClearState()
		{
			if (passwordField != null)
			{
				passwordField.isPasswordField = true;
			}
			if (passwordEyeButton != null)
			{
				passwordEyeButton.SetActive(false);
			}
		}

		protected override void InitializeStateChildren() { }
	}
}