using DTO;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class UpdateRefereePanel : EntityPanel
	{
		private PanelsContainer panelsContainer;
		private PagesContainer pagesContainer;

		private TextField fullNameInput;
		private TextField countrySearchInput;
		private ListView countryResultList;

		private Button saveButton;
		private Button deleteButton;
		private Button cancelButton;

		private readonly List<string> _allCountryData = GeographicData.CountryCities.Keys.ToList();
		private readonly List<string> _filteredCountryData = new List<string>();
		private string _selectedCountryName;
		private int _currentRefereeId;

		protected override void InitializeOnce()
		{
			base.InitializeOnce();
			pagesContainer = this.panel?.visualTree.Q<PagesContainer>();
			panelsContainer = this.panel?.visualTree.Q<PanelsContainer>();

			fullNameInput = this.Q<TextField>("RefereeFullNameField");
			countrySearchInput = this.Q<TextField>("CountrySearchInput");
			countryResultList = this.Q<ListView>("CountryResultList");

			saveButton = this.Q<Button>("SaveRefereeButton");
			deleteButton = this.Q<Button>("DeleteRefereeButton");
			cancelButton = this.Q<Button>("CancelButton");

			Utils.ConfigureCountryAutocomplete(
				countrySearchInput,
				countryResultList,
				_allCountryData,
				_filteredCountryData,
				selected => _selectedCountryName = selected);

			InitializeEvents();
		}

		public override async void InitializeEntity(int entityId)
		{
			_currentRefereeId = entityId;
			ClearStateChildren();
			await LoadCurrentRefereeData(entityId);
		}

		private async Task LoadCurrentRefereeData(int id)
		{
			string url = $"https://localhost:7185/goalasso-football/referees/full-info?refereeId={id}";
			using (UnityWebRequest request = UnityWebRequest.Get(url))
			{
				Utils.AttachBearerToken(request);
				var operation = request.SendWebRequest();
				while (!operation.isDone) await Task.Yield();

				if (request.result == UnityWebRequest.Result.Success)
				{
					RefereeDTO data = JsonConvert.DeserializeObject<RefereeDTO>(request.downloadHandler.text);
					if (data == null) return;

					if (fullNameInput != null) fullNameInput.value = data.FullName ?? string.Empty;
					_selectedCountryName = data.Country;
					if (countrySearchInput != null) countrySearchInput.SetValueWithoutNotify(data.Country ?? string.Empty);
				}
				else
				{
					pagesContainer?.ShowError(Utils.ExtractErrorMessage(request));
				}
			}
		}

		protected override void InitializeEvents()
		{
			if (saveButton != null)
			{
				saveButton.clicked += async () =>
				{
					string fullName = fullNameInput?.value?.Trim() ?? string.Empty;
					if (!Utils.ValidateRefereeFields(fullName, _selectedCountryName, pagesContainer))
					{
						return;
					}
					await UpdateRefereeAsync(fullName, _selectedCountryName);
				};
			}

			if (deleteButton != null)
			{
				deleteButton.clicked += async () => await DeleteRefereeAsync();
			}

			if (cancelButton != null)
			{
				cancelButton.clicked += () => panelsContainer?.GoBack();
			}
		}

		private async Task UpdateRefereeAsync(string fullName, string country)
		{
			string url = $"https://localhost:7185/goalasso-football/referees/update/{_currentRefereeId}";
			string json = JsonConvert.SerializeObject(new
			{
				fullName,
				country
			});

			saveButton?.SetEnabled(false);

			using (UnityWebRequest request = UnityWebRequest.Put(url, json))
			{
				request.SetRequestHeader("Content-Type", "application/json");
				Utils.AttachBearerToken(request);

				var operation = request.SendWebRequest();
				while (!operation.isDone) await Task.Yield();

				if (request.result != UnityWebRequest.Result.Success)
				{
					pagesContainer?.ShowError(Utils.ExtractErrorMessage(request));
				}
				else
				{
					pagesContainer?.ShowSuccess(Utils.ExtractMessage(request.downloadHandler?.text, "Дані судді оновлено"));
				}
			}

			saveButton?.SetEnabled(true);
		}

		private async Task DeleteRefereeAsync()
		{
			string url = $"https://localhost:7185/goalasso-football/referees/delete/{_currentRefereeId}";
			deleteButton?.SetEnabled(false);

			using (UnityWebRequest request = UnityWebRequest.Delete(url))
			{
				request.downloadHandler = new DownloadHandlerBuffer();
				Utils.AttachBearerToken(request);

				var operation = request.SendWebRequest();
				while (!operation.isDone) await Task.Yield();

				if (request.result != UnityWebRequest.Result.Success)
				{
					pagesContainer?.ShowError(Utils.ExtractErrorMessage(request));
					deleteButton?.SetEnabled(true);
				}
				else
				{
					string responseText = request.downloadHandler?.text;
					bool wasDeleted = Utils.WasEntityDeleted(responseText);
					string successMsg = Utils.ExtractMessage(responseText, wasDeleted ? "Суддю успішно видалено" : "Суддю деактивовано");
					pagesContainer?.ShowSuccess(successMsg);
					panelsContainer?.GoBackAfterDelete<UpdateRefereePanel>(_currentRefereeId, wasDeleted);
				}
			}
		}

		protected override void ClearStateChildren()
		{
			_selectedCountryName = null;
			_filteredCountryData.Clear();

			if (countryResultList != null)
			{
				countryResultList.ClearSelection();
				countryResultList.style.display = DisplayStyle.None;
			}
			if (fullNameInput != null) fullNameInput.value = string.Empty;
			if (countrySearchInput != null) countrySearchInput.SetValueWithoutNotify(string.Empty);
			if (saveButton != null) saveButton.SetEnabled(true);
			if (deleteButton != null) deleteButton.SetEnabled(true);
		}

		protected override void InitializeStateChildren() { }
	}
}
