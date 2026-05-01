using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class CreateCoachPanel : Panel
	{
		private PagesContainer pagesContainer;

		private TextField coachNameInput;

		private TextField emailInput;

		private TextField passwordInput;
		private Button passwordEyeButton;

		private Button createButton;

		protected override void InitializeOnce()
		{
			pagesContainer = this.panel.visualTree.Q<PagesContainer>();
			createButton = this.Q<Button>("CreateButton");
			
			coachNameInput = this.Q<TextField>("CoachNameInput");

			emailInput = this.Q<TextField>("EmailInput");

			passwordInput = this.Q<TextField>("PasswordInput");
			passwordEyeButton = this.Q<Button>("PasswordEyeButton");

			AssignTabButton("CoachTabButton");
			InitializeEvents();
		}

		protected override void InitializeStateChildren()
		{
		}

		public override void ClearState()
		{
			ClearFields();
		}

		private void ClearFields()
		{
			if (coachNameInput != null)
			{
				coachNameInput.value = string.Empty;
			}
			if (emailInput != null)
			{
				emailInput.value = string.Empty;
			}
			if (passwordInput != null)
			{
				passwordInput.value = string.Empty;
			}
		}

		protected override void InitializeEvents()
		{
			passwordEyeButton.clicked += () =>
			{
				passwordInput.isPasswordField = !passwordInput.isPasswordField;
				passwordEyeButton.SetActive(!passwordInput.isPasswordField);
			};

			createButton.clicked += async () =>
			{
				if (!AreFieldsValid())
				{
					return;
				}
				await CreateCoach(coachNameInput.text, emailInput.text, passwordInput.text);
			};
		}

		private bool AreFieldsValid()
		{
			if (coachNameInput.text.Length < 3 || coachNameInput.text.Length > 50)
			{
				pagesContainer.ShowError("Довжина ПІБ тренера має бути від 3 до 50 символів");
				return false;
			}

			if (!Regex.IsMatch(coachNameInput.text, @"^[А-Яа-яІіЇїЄє '-]+$"))
			{
				pagesContainer.ShowError("Ім'я тренера введено некоректно");
				return false;
			}

			if (emailInput.text.Length < 3 || emailInput.text.Length > 254)
			{
				pagesContainer.ShowError("Довжина e-mail має бути від 3 до 254 символів");
				return false;
			}

			if (!Regex.IsMatch(emailInput.text, @"^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$"))
			{
				pagesContainer.ShowError("E-mail введений некоректно");
				return false;
			}

			if (passwordInput.text.Length < 8 || passwordInput.text.Length > 64)
			{
				pagesContainer.ShowError("Довжина паролю має бути від 8 до 64 символів");
				return false;
			}

			if (!Regex.IsMatch(passwordInput.text, @"^(?=.*[A-Za-z])(?=.*\d)(?=.*[\W_]).{8,64}$"))
			{
				pagesContainer.ShowError("Пароль повинен містити латинські літери, цифри і спецсимволи");
				return false;
			}

			return true;
		}

		private async Task CreateCoach(string name, string email, string password)
		{
			string url = "https://localhost:7185/goalasso-football/coaches/create-coach";

			Temp temp = new Temp() { name = name, email = email, password = password };

			string serializedData = JsonConvert.SerializeObject(temp);

			using (UnityWebRequest request = UnityWebRequest.Post(url, serializedData, "application/json"))
			{
				// Додаємо Bearer токен із PlayerPrefs
				string token = PlayerPrefs.GetString("accessToken");
				if (!string.IsNullOrEmpty(token))
				{
					request.SetRequestHeader("Authorization", "Bearer " + token);
				}

				UnityWebRequestAsyncOperation operation = request.SendWebRequest();

				while (!operation.isDone)
				{
					await Task.Yield();
				}

				if (request.result != UnityWebRequest.Result.Success)
				{
					pagesContainer.ShowError(request.downloadHandler == null || string.IsNullOrEmpty(request.downloadHandler.text) ? request.error : request.downloadHandler.text);
				}
				else
				{
					pagesContainer.ShowSuccess("Тренера створено успішно");
				}
			}
		}

		struct Temp
		{
			public string name;
			public string email;
			public string password;
		}
	}
}