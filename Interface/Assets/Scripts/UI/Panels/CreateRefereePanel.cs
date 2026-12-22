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
	public partial class CreateRefereePanel : Panel
	{
		private PagesContainer pagesContainer;
		private TextField fullNameField;
		private TextField countrySearchInput;
		private ListView countryResultList;
		private Button createButton;

		private readonly List<string> _allCountryData = GeographicData.CountryCities.Keys.ToList();
		private readonly List<string> _filteredCountryData = new List<string>();
		private string _selectedCountryName;

		protected override void InitializeOnce()
		{
			pagesContainer = this.panel?.visualTree.Q<PagesContainer>();
			fullNameField = this.Q<TextField>("RefereeFullNameField");
			countrySearchInput = this.Q<TextField>("CountrySearchInput");
			countryResultList = this.Q<ListView>("CountryResultList");
			createButton = this.Q<Button>("CreateButton");

			Utils.ConfigureCountryAutocomplete(
				countrySearchInput,
				countryResultList,
				_allCountryData,
				_filteredCountryData,
				selected => _selectedCountryName = selected);

			AssignTabButton("RefereeTabButton");
			InitializeEvents();
		}

		protected override void InitializeStateChildren()
		{
			ClearStateChildren();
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
			if (fullNameField != null)
			{
				fullNameField.value = string.Empty;
			}
			if (countrySearchInput != null)
			{
				countrySearchInput.SetValueWithoutNotify(string.Empty);
			}
			if (createButton != null)
			{
				createButton.SetEnabled(true);
			}
		}

		protected override void InitializeEvents()
		{
			if (createButton != null)
			{
				createButton.clicked += async () =>
				{
					string fullName = fullNameField?.value?.Trim() ?? string.Empty;
					if (!Utils.ValidateRefereeFields(fullName, _selectedCountryName, pagesContainer))
					{
						return;
					}
					await CreateRefereeAsync(fullName, _selectedCountryName);
				};
			}
		}

		private async Task CreateRefereeAsync(string fullName, string country)
		{
			string url = "https://localhost:7185/goalasso-football/referees/create-referee";
			string serializedData = JsonConvert.SerializeObject(new
			{
				fullName,
				country
			});

			createButton?.SetEnabled(false);

			using (UnityWebRequest request = UnityWebRequest.Post(url, serializedData, "application/json"))
			{
				Utils.AttachBearerToken(request);
				var operation = request.SendWebRequest();
				while (!operation.isDone) await Task.Yield();

				if (request.result != UnityWebRequest.Result.Success)
				{
					pagesContainer?.ShowError(Utils.ExtractErrorMessage(request));
				}
				else
				{
					pagesContainer?.ShowSuccess(Utils.ExtractMessage(request.downloadHandler?.text, "Суддю успішно створено"));
					ClearStateChildren();
				}
			}

			createButton?.SetEnabled(true);
		}
	}
}
