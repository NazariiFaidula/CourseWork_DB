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
	public partial class RegistrationPanel : Panel
	{
		private PagesContainer pagesContainer;
		private AuthPage authPage;
		private TextField emailField;
		private TextField passwordField;
		private Button passwordEyeButton;
		private TextField passwordConfirmField;
		private Button passwordConfirmEyeButton;
		private Button registrationButton;
		private Button loginButton;

		protected override void InitializeOnce()
		{
			pagesContainer = this.panel.visualTree.Q<PagesContainer>("PagesContainer");
			authPage = this.panel.visualTree.Q<AuthPage>("AuthPage");
			emailField = this.Q<TextField>("EmailField");
			passwordField = this.Q<TextField>("PasswordField");
			passwordEyeButton = this.Q<Button>("PasswordEyeButton");
			passwordConfirmField = this.Q<TextField>("PasswordConfirmField");
			passwordConfirmEyeButton = this.Q<Button>("PasswordConfirmEyeButton");
			registrationButton = this.Q<Button>("RegistrationButton");
			loginButton = this.Q<Button>("LoginButton");

			InitializeEvents();
		}

		protected override void InitializeStateChildren()
		{
			ClearStateChildren();
		}

		protected override void ClearStateChildren()
		{
			if (emailField != null) emailField.value = string.Empty;
			if (passwordField != null)
			{
				passwordField.value = string.Empty;
				passwordField.isPasswordField = true;
			}
			if (passwordConfirmField != null)
			{
				passwordConfirmField.value = string.Empty;
				passwordConfirmField.isPasswordField = true;
			}
			passwordEyeButton?.SetActive(false);
			passwordConfirmEyeButton?.SetActive(false);
			registrationButton?.SetEnabled(true);
		}

		protected override void InitializeEvents()
		{
			registrationButton.clicked += async () =>
			{
				if (!AreFieldsValid()) return;
				await Register(emailField.value.Trim(), passwordField.value);
			};

			loginButton.clicked += () => authPage.GoToPanel<LoginPanel>();

			passwordEyeButton.clicked += () =>
			{
				passwordField.isPasswordField = !passwordField.isPasswordField;
				passwordEyeButton.SetActive(!passwordField.isPasswordField);
			};

			passwordConfirmEyeButton.clicked += () =>
			{
				passwordConfirmField.isPasswordField = !passwordConfirmField.isPasswordField;
				passwordConfirmEyeButton.SetActive(!passwordConfirmField.isPasswordField);
			};
		}

		private bool AreFieldsValid()
		{
			string email = emailField.value?.Trim() ?? string.Empty;
			string password = passwordField.value ?? string.Empty;
			string confirmPassword = passwordConfirmField.value ?? string.Empty;

			if (email.Length < 3 || email.Length > 254)
			{
				pagesContainer.ShowError("Довжина e-mail має бути від 3 до 254 символів");
				return false;
			}

			if (!Regex.IsMatch(email, @"^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$"))
			{
				pagesContainer.ShowError("E-mail введений некоректно");
				return false;
			}

			if (password.Length < 8 || password.Length > 64)
			{
				pagesContainer.ShowError("Довжина паролю має бути від 8 до 64 символів");
				return false;
			}

			if (!Regex.IsMatch(password, @"^(?=.*[A-Za-z])(?=.*\d)(?=.*[\W_]).{8,64}$"))
			{
				pagesContainer.ShowError("Пароль повинен містити латинські літери, цифри і спецсимволи");
				return false;
			}

			if (password != confirmPassword)
			{
				pagesContainer.ShowError("Паролі мають співпадати в обох полях");
				return false;
			}

			return true;
		}

		private async Task Register(string email, string password)
		{
			string url = "https://localhost:7185/goalasso-football/auth/register";
			string serializedData = JsonConvert.SerializeObject(new AuthPayload { email = email, password = password });

			registrationButton.SetEnabled(false);

			using (UnityWebRequest request = UnityWebRequest.Post(url, serializedData, "application/json"))
			{
				var operation = request.SendWebRequest();
				while (!operation.isDone) await Task.Yield();

				if (request.result != UnityWebRequest.Result.Success)
				{
					pagesContainer.ShowError(Utils.ExtractErrorMessage(request));
				}
				else
				{
					AuthResponse info = JsonConvert.DeserializeObject<AuthResponse>(request.downloadHandler.text);
					if (info != null && !string.IsNullOrEmpty(info.AccessToken))
					{
						PlayerPrefs.SetString("accessToken", info.AccessToken);
						Utils.CoachStaticDTO = null;

						if (info.CoachId.HasValue)
						{
							await GetCoachInfo(info.CoachId.Value);
						}

						ClearStateChildren();
						pagesContainer.GoToPage<MainPage>();
					}
					else
					{
						pagesContainer.ShowError("Некоректна відповідь сервера реєстрації");
					}
				}
			}

			registrationButton.SetEnabled(true);
		}

		private async Task<bool> GetCoachInfo(int accountId)
		{
			string url = $"https://localhost:7185/goalasso-football/coaches/coach-info?accountId={accountId}";

			using (UnityWebRequest request = UnityWebRequest.Get(url))
			{
				Utils.AttachBearerToken(request);
				var operation = request.SendWebRequest();
				while (!operation.isDone) await Task.Yield();

				if (request.result != UnityWebRequest.Result.Success)
				{
					Utils.CoachStaticDTO = null;
					return false;
				}

				Utils.CoachStaticDTO = JsonConvert.DeserializeObject<CoachStaticDTO>(request.downloadHandler.text);
				return true;
			}
		}

		private class AuthPayload
		{
			public string email;
			public string password;
		}

		private class AuthResponse
		{
			public string AccessToken { get; set; }
			public int? CoachId { get; set; }
		}
	}
}