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
	public partial class UpdateLeaguePanel : EntityPanel
	{
		private PagesContainer pagesContainer;
		private PanelsContainer panelsContainer;

		private TextField leagueNameInput;
		private TextField leagueLogoInput;

		private Button saveButton;
		private Button deleteButton;
		private Button cancelButton;

		private int _currentLeagueId;

		protected override void InitializeOnce()
		{
			base.InitializeOnce();
			pagesContainer = this.panel.visualTree.Q<PagesContainer>();
			panelsContainer = this.panel.visualTree.Q<PanelsContainer>();

			leagueNameInput = this.Q<TextField>("LeagueNameField");
			leagueLogoInput = this.Q<TextField>("LeagueLogoInput");

			saveButton = this.Q<Button>("SaveLeagueButton");
			deleteButton = this.Q<Button>("DeleteLeagueButton");
			cancelButton = this.Q<Button>("CancelButton");

			InitializeEvents();
		}

		public override async void InitializeEntity(int entityId)
		{
			_currentLeagueId = entityId;
			ClearState();

			await LoadCurrentLeagueData(entityId);
		}

		private async Task LoadCurrentLeagueData(int id)
		{
			string url = $"https://localhost:7185/goalasso-football/leagues/full-info?leagueId={id}";
			using UnityWebRequest request = UnityWebRequest.Get(url);

			string token = PlayerPrefs.GetString("accessToken");
			if (!string.IsNullOrEmpty(token))
			{
				request.SetRequestHeader("Authorization", "Bearer " + token);
			}

			await request.SendWebRequest();

			if (request.result == UnityWebRequest.Result.Success)
			{
				var data = JsonConvert.DeserializeObject<LeagueGetDTO>(request.downloadHandler.text);
				if (data != null)
				{
					if (leagueNameInput != null)
					{
						leagueNameInput.value = data.Name ?? string.Empty;
					}
					if (leagueLogoInput != null)
					{
						leagueLogoInput.value = data.LogoPhoto ?? string.Empty;
					}
				}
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
				if (AreFieldsValid()) await UpdateLeague();
			};

			deleteButton.clicked += async () => await DeleteLeague();

			cancelButton.clicked += () => panelsContainer.GoBack();
		}

		private async Task UpdateLeague()
		{
			string url = "https://localhost:7185/goalasso-football/leagues/update";

			string logo = string.IsNullOrWhiteSpace(leagueLogoInput?.value) ? null : leagueLogoInput.value.Trim();

			var updateData = new
			{
				LeagueId = _currentLeagueId,
				Name = leagueNameInput.value.Trim(),
				Logo = logo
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
					pagesContainer.ShowSuccess("Дані ліги оновлено");
				}
			}
		}

		private async Task DeleteLeague()
		{
			string url = $"https://localhost:7185/goalasso-football/leagues/deactivate/{_currentLeagueId}";
			using (UnityWebRequest request = UnityWebRequest.Delete(url))
			{
				request.SetRequestHeader("Authorization", "Bearer " + PlayerPrefs.GetString("accessToken"));
				await request.SendWebRequest();

				if (request.result != UnityWebRequest.Result.Success)
				{
					pagesContainer.ShowError(request.downloadHandler == null || string.IsNullOrEmpty(request.downloadHandler.text) ? request.error : request.downloadHandler.text);
				}
				else
				{
					pagesContainer.ShowSuccess("Лігу видалено");
					panelsContainer.GoBack(true);
				}
			}
		}

		private bool AreFieldsValid()
		{
			string trimmedName = leagueNameInput.value?.Trim() ?? string.Empty;

			if (trimmedName.Length < 3 || trimmedName.Length > 50)
			{
				pagesContainer.ShowError("Довжина назви ліги має бути від 3 до 50 символів");
				return false;
			}

			if (!Regex.IsMatch(trimmedName, @"^[А-Яа-яІіЇїЄє0-9 '/-]+$"))
			{
				pagesContainer.ShowError("Назву ліги введено некоректно");
				return false;
			}

			return true;
		}

		public override void ClearState()
		{
			if (leagueNameInput != null)
			{
				leagueNameInput.value = string.Empty;
			}

			if (leagueLogoInput != null)
			{
				leagueLogoInput.value = string.Empty;
			}
		}

		protected override void InitializeStateChildren() { }
	}
}
