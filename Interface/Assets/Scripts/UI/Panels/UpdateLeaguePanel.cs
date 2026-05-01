using DTO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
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
	public partial class UpdateLeaguePanel : EntityPanel
	{
		private PagesContainer pagesContainer;
		private PanelsContainer panelsContainer;

		// Поля вводу
		private TextField leagueNameInput;

		// Кнопки та сповіщення
		private Button saveButton;
		private Button deleteButton;
		private Button cancelButton;

		private int _currentLeagueId;

		protected override void InitializeOnce()
		{
			base.InitializeOnce();
			pagesContainer = this.panel.visualTree.Q<PagesContainer>();
			panelsContainer = this.panel.visualTree.Q<PanelsContainer>();

			// Пошук елементів за іменами з вашої розмітки
			leagueNameInput = this.Q<TextField>("LeagueNameField");

			saveButton = this.Q<Button>("SaveLeagueButton");
			deleteButton = this.Q<Button>("DeleteLeagueButton");
			cancelButton = this.Q<Button>("CancelButton");

			InitializeEvents();
		}

		public override async void InitializeEntity(int entityId)
		{
			_currentLeagueId = entityId;
			Debug.Log(_currentLeagueId + " fqfwqfwqfqwfqwfwq");
			ClearState();

			// Завантажуємо дані тренера
			await LoadCurrentLeagueData(entityId);
		}

		private async Task LoadCurrentLeagueData(int id)
		{
			// Припускаємо, що ендпоіт такий самий за структурою, як у гравців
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
				string leagueName = (string)JObject.Parse(request.downloadHandler.text)["name"];
			}
			else
			{
				pagesContainer.ShowError(request.downloadHandler == null || string.IsNullOrEmpty(request.downloadHandler.text) ? request.error : request.downloadHandler.text);
			}
		}

		protected override void InitializeEvents()
		{
			saveButton.clicked += async () => {
				if (AreFieldsValid()) await UpdateLeague();
			};

			// Кнопка деактивації
			deleteButton.clicked += async () => await DeleteLeague();

			// Кнопка скасування (повернення на попередню панель, наприклад, список тренерів або деталі)
			cancelButton.clicked += () => {
				panelsContainer.GoBack(); 
			};
		}

		private async Task UpdateLeague()
		{
			string url = $"https://localhost:7185/goalasso-football/leagues/update";

			string updateData = leagueNameInput.value;

			string json = JsonConvert.SerializeObject(new { name = updateData });

			using (UnityWebRequest request = UnityWebRequest.Put(url, json))
			{
				request.SetRequestHeader("Content-Type", "application/json");
				request.SetRequestHeader("Authorization", "Bearer " + PlayerPrefs.GetString("accessToken"));

				await request.SendWebRequest();

				if (request.result != UnityWebRequest.Result.Success)
					pagesContainer.ShowError(request.downloadHandler == null || string.IsNullOrEmpty(request.downloadHandler.text) ? request.error : request.downloadHandler.text);
				else
					pagesContainer.ShowSuccess("Дані ліги оновлено");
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
					pagesContainer.ShowError(request.downloadHandler == null || string.IsNullOrEmpty(request.downloadHandler.text) ? request.error : request.downloadHandler.text);
				else
					pagesContainer.ShowSuccess("Лігу деактивовано");
			}
		}

		private bool AreFieldsValid()
		{
			// Валідація ПІБ
			if (leagueNameInput.text.Length < 3 || leagueNameInput.text.Length > 50)
			{
				pagesContainer.ShowError("Довжина назви ліги має бути від 3 до 50 символів");
				return false;
			}
			if (!Regex.IsMatch(leagueNameInput.text, @"^[А-Яа-яІіЇїЄє '-]+$"))
			{
				pagesContainer.ShowError("Ім'я ліги введено некоректно (дозволено лише кирилицю)");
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
		}

		protected override void InitializeStateChildren() { }
	}
}