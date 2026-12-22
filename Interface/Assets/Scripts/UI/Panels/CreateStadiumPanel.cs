using Newtonsoft.Json;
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
	public partial class CreateStadiumPanel : Panel
	{
		private PagesContainer pagesContainer;
		private TextField stadiumNameField;
		private IntegerField capacityField;

		private TextField countrySearchInput;
		private ListView countryResultList;
		private List<string> _allCountryData = new List<string>();
		private List<string> _filteredCountryData = new List<string>();
		private string selectedCountryName;

		private TextField citySearchInput;
		private ListView cityResultList;
		private List<string> _allCityData = new List<string>();
		private List<string> _filteredCityData = new List<string>();
		private string selectedCityName;

		private Button createButton;

		protected override void InitializeOnce()
		{
			pagesContainer = this.panel.visualTree.Q<PagesContainer>();
			stadiumNameField = this.Q<TextField>("StadiumNameField");
			capacityField = this.Q<IntegerField>("CapacityField");
			Utils.ConfigureDigitsOnly(capacityField);

			countrySearchInput = this.Q<TextField>("CountrySearchInput");
			countryResultList = this.Q<ListView>("CountryResultList");

			citySearchInput = this.Q<TextField>("CitySearchInput");
			cityResultList = this.Q<ListView>("CityResultList");

			createButton = this.Q<Button>("CreateButton");

			List<string> countries = GeographicData.CountryCities.Keys.ToList();
			if (countries != null) _allCountryData = countries;

			countryResultList.makeItem = () =>
			{
				var label = new Label();
				label.style.paddingLeft = 15;
				label.style.paddingRight = 15;
				label.style.justifyContent = Justify.Center;
				label.style.height = Length.Percent(100);
				label.style.fontSize = 18;
				label.style.color = Color.white;
				return label;
			};

			countryResultList.bindItem = (element, i) =>
			{
				if (i < _filteredCountryData.Count)
				{
					(element as Label).text = _filteredCountryData[i];
				}
			};

			countryResultList.itemsSource = _filteredCountryData;

			countrySearchInput.RegisterValueChangedCallback(evt => FilterCountryData(evt.newValue));

			countryResultList.selectionChanged += (objects) =>
			{
				var selectedCountry = objects.FirstOrDefault() as string;
				if (selectedCountry != null)
				{
					citySearchInput.SetEnabled(true);
					List<string> cities = GeographicData.CountryCities[selectedCountry].ToList();
					if (cities != null) _allCityData = cities;
					selectedCountryName = selectedCountry;
					countrySearchInput.SetValueWithoutNotify(selectedCountry);
					countryResultList.style.display = DisplayStyle.None;
				}
			};

			countrySearchInput.RegisterCallback<FocusOutEvent>(evt =>
			{
				countrySearchInput.schedule.Execute(() => countryResultList.style.display = DisplayStyle.None).StartingIn(150);
			});

			cityResultList.makeItem = () =>
			{
				var label = new Label();
				label.style.paddingLeft = 15;
				label.style.paddingRight = 15;
				label.style.justifyContent = Justify.Center;
				label.style.height = Length.Percent(100);
				label.style.fontSize = 18;
				label.style.color = Color.white;
				return label;
			};

			cityResultList.bindItem = (element, i) =>
			{
				if (i < _filteredCityData.Count)
				{
					(element as Label).text = _filteredCityData[i];
				}
			};

			cityResultList.itemsSource = _filteredCityData;

			citySearchInput.RegisterValueChangedCallback(evt => FilterCityData(evt.newValue));

			cityResultList.selectionChanged += (objects) =>
			{
				var selectedCity = objects.FirstOrDefault() as string;
				if (selectedCity != null)
				{
					selectedCityName = selectedCity;
					citySearchInput.SetValueWithoutNotify(selectedCity);
					cityResultList.style.display = DisplayStyle.None;
				}
			};

			citySearchInput.RegisterCallback<FocusOutEvent>(evt =>
			{
				citySearchInput.schedule.Execute(() => cityResultList.style.display = DisplayStyle.None).StartingIn(150);
			});

			AssignTabButton("StadiumTabButton");
			InitializeEvents();
		}

		protected override void InitializeStateChildren()
		{
			ClearStateChildren();
		}

		private void FilterCountryData(string searchTerm)
		{
			citySearchInput.SetEnabled(false);
			citySearchInput.SetValueWithoutNotify(string.Empty);
			selectedCountryName = null;
			selectedCityName = null;

			if (string.IsNullOrWhiteSpace(searchTerm) || searchTerm.Length < 1)
			{
				countryResultList.style.display = DisplayStyle.None;
				return;
			}

			_filteredCountryData.Clear();
			var matches = _allCountryData
				.Where(x => x.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))
				.ToList();

			_filteredCountryData.AddRange(matches);

			countryResultList.Rebuild();
			countryResultList.style.display = _filteredCountryData.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;

			countryResultList.ClearSelection();
		}

		private void FilterCityData(string searchTerm)
		{
			selectedCityName = null;
			if (string.IsNullOrWhiteSpace(searchTerm) || searchTerm.Length < 1)
			{
				cityResultList.style.display = DisplayStyle.None;
				return;
			}

			_filteredCityData.Clear();
			var matches = _allCityData
				.Where(x => x.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))
				.ToList();

			_filteredCityData.AddRange(matches);

			cityResultList.Rebuild();
			cityResultList.style.display = _filteredCityData.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;

			cityResultList.ClearSelection();
		}

		protected override void ClearStateChildren()
		{
			selectedCountryName = null;
			selectedCityName = null;
			_filteredCountryData?.Clear();
			_allCityData?.Clear();
			_filteredCityData?.Clear();

			if (countryResultList != null)
			{
				countryResultList.ClearSelection();
				countryResultList.style.display = DisplayStyle.None;
			}
			if (cityResultList != null)
			{
				cityResultList.ClearSelection();
				cityResultList.style.display = DisplayStyle.None;
			}

			ClearFields();
		}

		private void ClearFields()
		{
			citySearchInput?.SetEnabled(false);
			if (stadiumNameField != null)
			{
				stadiumNameField.value = string.Empty;
			}
			if (capacityField != null)
			{
				capacityField.value = 0;
			}
			if (countrySearchInput != null)
			{
				countrySearchInput.SetValueWithoutNotify(string.Empty);
			}
			if (citySearchInput != null)
			{
				citySearchInput.SetValueWithoutNotify(string.Empty);
			}
			if (createButton != null)
			{
				createButton.SetEnabled(true);
			}
		}

		protected override void InitializeEvents()
		{
			createButton.clicked += async () =>
			{
				if (!AreFieldsValid())
				{
					return;
				}
				await CreateStadium
				(
					stadiumNameField.text.Trim(),
					capacityField.value,
					selectedCountryName,
					selectedCityName
				);
			};
		}

		private bool AreFieldsValid()
		{
			if (!Utils.ValidateStadiumName(stadiumNameField.value, pagesContainer))
			{
				return false;
			}

			if (capacityField.value <= 0)
			{
				pagesContainer.ShowError("Місткість стадіону має бути більше 0");
				return false;
			}

			if (selectedCountryName == null)
			{
				pagesContainer.ShowError("Оберіть країну");
				return false;
			}

			if (selectedCityName == null)
			{
				pagesContainer.ShowError("Оберіть місто");
				return false;
			}

			return true;
		}

		private async Task CreateStadium(string stadiumName, int capacity, string country, string city)
		{
			string url = "https://localhost:7185/goalasso-football/stadiums/create-stadium";

			var payload = new
			{
				stadiumName,
				capacity,
				country,
				city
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
					string successMsg = Utils.ExtractMessage(request.downloadHandler?.text, "Стадіон створено успішно");
					pagesContainer.ShowSuccess(successMsg);
					ClearStateChildren();
				}
			}

			createButton.SetEnabled(true);
		}

	}
}