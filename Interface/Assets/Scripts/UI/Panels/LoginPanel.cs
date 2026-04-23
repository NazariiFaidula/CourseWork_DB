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
	public partial class LoginPanel : Panel
	{
		private PagesContainer pagesContainer;
		private AuthPage authPage;
		private TextField emailField;
		private Label emailErrorLabel;
		private TextField passwordField;
		private Button passwordEyeButton;
		private Label passwordErrorLabel;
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
			loginButton = this.Q<Button>("LoginButton");
			registrationButton = this.Q<Button>("RegistrationButton");

			InitializeEvents();
		}

		protected override void InitializeStateChildren()
		{
			emailField.value = string.Empty;
			passwordField.value = string.Empty;

			ClearErrors();
		}

		private void ClearErrors()
		{
			emailErrorLabel.Display(false);
			passwordErrorLabel.Display(false);
		}

		public override void ClearState()
		{
			InitializeState();
			ClearErrors();
		}

		protected override void InitializeEvents()
		{
			loginButton.clicked += async () =>
			{
				ClearErrors();
				if (!AreFieldsValid())
				{
					return;
				}
				await Login(emailField.text, passwordField.text);
			};
			registrationButton.clicked += () => authPage.GoToPanel<RegistrationPanel>();

			passwordEyeButton.clicked += () =>
			{
				passwordField.isPasswordField = !passwordField.isPasswordField;
				passwordEyeButton.SetActive(!passwordField.isPasswordField);
			};
		}

		private bool AreFieldsValid()
		{
			if (emailField.text.Length < 3 || emailField.text.Length > 254)
			{
				emailErrorLabel.ShowError("Довжина e-mail має бути від 3 до 254 символів");
				return false;
			}

			if (!Regex.IsMatch(emailField.text, @"^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$"))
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

			return true;
		}

		private async Task Login(string email, string password)
		{
			string url = "https://localhost:7185/goalasso-football/auth/login";

			Temp temp = new Temp() { email = email, password = password };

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