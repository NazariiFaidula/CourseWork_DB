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
	public partial class UpdateCoachPanel : EntityPanel
	{
		private PanelsContainer panelsContainer;
		private PagesContainer pagesContainer;

		private TextField coachNameInput;
		private TextField coachEmailInput;
		private TextField passwordField;
		private Button passwordEyeButton;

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

			await LoadCurrentCoachData(entityId);
		}

		private async Task LoadCurrentCoachData(int id)
		{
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
				if (data == null) return;

				coachNameInput.value = data.Name ?? string.Empty;
				coachEmailInput.value = data.Email ?? string.Empty;
				passwordField.value = string.Empty;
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

			updateButton.clicked += async () =>
			{
				if (AreFieldsValid()) await UpdateCoach();
			};

			deactivateButton.clicked += async () => await DeactivateCoach();
			cancelButton.clicked += () => panelsContainer.GoBack();
		}

		private async Task UpdateCoach()
		{
			string url = $"https://localhost:7185/goalasso-football/coaches/update?coachId={_currentCoachId}";

			var updateData = new CoachUpdateDTO
			{
				Name = coachNameInput.value.Trim(),
				Email = coachEmailInput.value.Trim(),
				Password = string.IsNullOrEmpty(passwordField.value) ? null : passwordField.value
			};

			string json = JsonConvert.SerializeObject(updateData);
			updateButton.SetEnabled(false);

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

			updateButton.SetEnabled(true);
		}

		private async Task DeactivateCoach()
		{
			string url = $"https://localhost:7185/goalasso-football/coaches/deactivate/{_currentCoachId}";
			deactivateButton.SetEnabled(false);

			using (UnityWebRequest request = UnityWebRequest.Delete(url))
			{
				request.downloadHandler = new DownloadHandlerBuffer();
				request.SetRequestHeader("Authorization", "Bearer " + PlayerPrefs.GetString("accessToken"));

				await request.SendWebRequest();

				if (request.result != UnityWebRequest.Result.Success)
				{
					pagesContainer.ShowError(request.downloadHandler == null || string.IsNullOrEmpty(request.downloadHandler.text) ? request.error : request.downloadHandler.text);
					deactivateButton.SetEnabled(true);
				}
				else
				{
					pagesContainer.ShowSuccess("Тренера деактивовано");
					panelsContainer.GoBack(true);
				}
			}
		}

		private bool AreFieldsValid()
		{
			string coachName = coachNameInput.value?.Trim() ?? string.Empty;
			string email = coachEmailInput.value?.Trim() ?? string.Empty;

			if (coachName.Length < 3 || coachName.Length > 50)
			{
				pagesContainer.ShowError("Довжина ПІБ тренера має бути від 3 до 50 символів");
				return false;
			}
			if (!Regex.IsMatch(coachName, @"^[А-Яа-яІіЇїЄє '-]+$"))
			{
				pagesContainer.ShowError("Ім'я тренера введено некоректно (дозволено лише кирилицю)");
				return false;
			}

			if (!Regex.IsMatch(email, @"^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$"))
			{
				pagesContainer.ShowError("E-mail введений некоректно");
				return false;
			}

			if (!string.IsNullOrEmpty(passwordField.value))
			{
				if (passwordField.value.Length < 8 || passwordField.value.Length > 64)
				{
					pagesContainer.ShowError("Пароль має бути від 8 до 64 символів");
					return false;
				}
				if (!Regex.IsMatch(passwordField.value, @"^(?=.*[A-Za-z])(?=.*\d)(?=.*[\W_]).{8,64}$"))
				{
					pagesContainer.ShowError("Пароль повинен містити літери, цифри та спецсимволи");
					return false;
				}
			}

			return true;
		}

		public override void ClearState()
		{
			if (coachNameInput != null) coachNameInput.value = string.Empty;
			if (coachEmailInput != null) coachEmailInput.value = string.Empty;
			if (passwordField != null)
			{
				passwordField.value = string.Empty;
				passwordField.isPasswordField = true;
			}
			if (passwordEyeButton != null)
			{
				passwordEyeButton.SetActive(false);
			}
			if (updateButton != null) updateButton.SetEnabled(true);
			if (deactivateButton != null) deactivateButton.SetEnabled(true);
		}

		protected override void InitializeStateChildren() { }
	}
}