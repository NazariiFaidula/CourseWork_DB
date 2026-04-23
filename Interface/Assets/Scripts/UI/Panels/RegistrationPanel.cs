using Newtonsoft;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Collections;
using System.Net;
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
		private Label emailErrorLabel;
		private TextField passwordField;
		private Button passwordEyeButton;
		private Label passwordErrorLabel;
		private TextField passwordConfirmField;
		private Button passwordConfirmEyeButton;
		private Label passwordConfirmErrorLabel;
		private Button registrationButton;
		private Button loginButton;

		protected override void InitializeOnce()
		{
			pagesContainer = this.panel.visualTree.Q<PagesContainer>("PagesContainer");
			authPage = this.panel.visualTree.Q<AuthPage>("AuthPage");
			emailField = this.Q<TextField>("EmailField");
			emailErrorLabel = this.Q<Label>("EmailErrorLabel");
			passwordField = this.Q<TextField>("PasswordField");
			passwordEyeButton = this.Q<Button>("PasswordEyeButton");
			passwordErrorLabel = this.Q<Label>("PasswordErrorLabel");
			passwordConfirmField = this.Q<TextField>("PasswordConfirmField");
			passwordConfirmEyeButton = this.Q<Button>("PasswordConfirmEyeButton");
			passwordConfirmErrorLabel = this.Q<Label>("PasswordConfirmErrorLabel");
			registrationButton = this.Q<Button>("RegistrationButton");
			loginButton = this.Q<Button>("LoginButton");

			InitializeEvents();
		}

		protected override void InitializeStateChildren()
		{
			emailField.value = string.Empty;
			passwordField.value = string.Empty;
			passwordConfirmField.value = string.Empty;

			ClearErrors();
		}

		private void ClearErrors()
		{
			emailErrorLabel.Display(false);
			passwordErrorLabel.Display(false);
			passwordConfirmErrorLabel.Display(false);
		}

		public override void ClearState()
		{
			InitializeState();
			ClearErrors();
		}

		protected override void InitializeEvents()
		{
			registrationButton.clicked += async () =>
			{
				ClearErrors();
				if(!AreFieldsValid())
				{
					return;
				}
				await Register(emailField.text, passwordField.text);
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
			if(emailField.text.Length < 3 || emailField.text.Length > 254)
			{
				emailErrorLabel.ShowError("Довжина e-mail має бути від 3 до 254 символів");
				return false;
			}

			if(!Regex.IsMatch(emailField.text, @"^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$"))
			{
				emailErrorLabel.ShowError("E-mail введений некоректно");
				return false;
			}

			if (passwordField.text.Length < 8 || passwordField.text.Length > 64)
			{
				passwordErrorLabel.ShowError("Довжина паролю має бути від 8 до 64 символів");
				return false;
			}

			if (!Regex.IsMatch(passwordField.text, @"^(?=.*[A-Za-z])(?=.*\d)(?=.*[\W_]).{8,64}$"))
			{
				passwordErrorLabel.ShowError("Пароль повинен містити латинські літери, цифри і спецсимволи");
				return false;
			}

			if (passwordConfirmField.text.Length < 8 || passwordConfirmField.text.Length > 64)
			{
				passwordConfirmErrorLabel.ShowError("Довжина паролю має бути від 8 до 64 символів");
				return false;
			}

			if (!Regex.IsMatch(passwordConfirmField.text, @"^(?=.*[A-Za-z])(?=.*\d)(?=.*[\W_]).{8,64}$"))
			{
				passwordConfirmErrorLabel.ShowError("Пароль повинен містити латинські літери, цифри і спецсимволи");
				return false;
			}

			if(passwordField.text != passwordConfirmField.text)
			{
				passwordConfirmErrorLabel.ShowError("Паролі мають співпадати в обох полях");
				return false;
			}

			return true;
		}

		private async Task Register(string email, string password)
		{
			string url = "https://localhost:7185/goalasso-football/auth/register";

			Temp temp = new Temp() {email = email, password = password };

			string serializedData = JsonConvert.SerializeObject(temp);

			using (UnityWebRequest request = UnityWebRequest.Post(url, serializedData, "application/json"))
			{
				UnityWebRequestAsyncOperation operation = request.SendWebRequest();

				while (!operation.isDone)
				{
					await Task.Yield();
				}

				if (request.result != UnityWebRequest.Result.Success)
				{
					emailErrorLabel.ShowError(request.error);
				}
				else
				{
					string token = (string)JObject.Parse(request.downloadHandler.text)["accessToken"];

					PlayerPrefs.SetString("accessToken", token);

					pagesContainer.GoToPage<MainPage>();
				}
			}
		}

		struct Temp
		{
			public string email;
			public string password;
		}
	}
}