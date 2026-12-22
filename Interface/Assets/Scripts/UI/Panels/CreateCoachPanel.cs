using Newtonsoft.Json;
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
			ClearFields();
		}

		protected override void ClearStateChildren()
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
				passwordInput.isPasswordField = true;
			}
			if (passwordEyeButton != null)
			{
				passwordEyeButton.SetActive(false);
			}
			if (createButton != null)
			{
				createButton.SetEnabled(true);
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
				await CreateCoach(coachNameInput.value.Trim(), emailInput.value.Trim(), passwordInput.value);
			};
		}

		private bool AreFieldsValid()
		{
			string email = emailInput.value?.Trim() ?? string.Empty;
			string password = passwordInput.value ?? string.Empty;

			if (!Utils.ValidatePersonName(
				coachNameInput.value,
				3,
				50,
				"Довжина ПІБ тренера має бути від 3 до 50 символів",
				"Ім'я тренера введено некоректно (латиниця та цифри заборонені)",
				pagesContainer))
			{
				return false;
			}

			if (email.Length < 3 || email.Length > 254)
			{
				pagesContainer.ShowError("Довжина e-mail має бути від 3 до 254 символів");
				return false;
			}

			if (!Regex.IsMatch(email, @"^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$"))
			{
				pagesContainer.ShowError("E-mail введено некоректно");
				return false;
			}

			if (password.Length < 8 || password.Length > 64)
			{
				pagesContainer.ShowError("Довжина пароля має бути від 8 до 64 символів");
				return false;
			}

			if (!Regex.IsMatch(password, @"^(?=.*[A-Za-z])(?=.*\d)(?=.*[\W_]).{8,64}$"))
			{
				pagesContainer.ShowError("Пароль повинен містити латинські літери, цифри та спецсимволи");
				return false;
			}

			return true;
		}

		private async Task CreateCoach(string name, string email, string password)
		{
			string url = "https://localhost:7185/goalasso-football/coaches/create-coach";

			var payload = new
			{
				name,
				email,
				password
			};

			string serializedData = JsonConvert.SerializeObject(payload);
			createButton.SetEnabled(false);

			using (UnityWebRequest request = UnityWebRequest.Post(url, serializedData, "application/json"))
			{
				string token = PlayerPrefs.GetString("accessToken");
				if (!string.IsNullOrEmpty(token))
				{
					request.SetRequestHeader("Authorization", "Bearer " + token);
				}

				await request.SendWebRequest();

				if (request.result != UnityWebRequest.Result.Success)
				{
					pagesContainer.ShowError(Utils.ExtractErrorMessage(request));
				}
				else
				{
					string successMsg = Utils.ExtractMessage(request.downloadHandler?.text, "Тренера створено успішно");
					pagesContainer.ShowSuccess(successMsg);
					ClearFields();
				}
			}

			createButton.SetEnabled(true);
		}

	}
}