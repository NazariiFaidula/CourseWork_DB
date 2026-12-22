using DTO;
using Newtonsoft.Json;
using SimpleFileBrowser;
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

		private TextField leagueNameInput;
		private Image logoPreview;
		private Button uploadLogoButton;
		private byte[] selectedImageBytes;
		private string selectedImagePath;

		private Button saveButton;
		private Button deleteButton;
		private Button cancelButton;

		private int _currentLeagueId;

		[UxmlAttribute]
		public Texture2D defaultLogo;

		protected override void InitializeOnce()
		{
			base.InitializeOnce();
			pagesContainer = this.panel.visualTree.Q<PagesContainer>();
			panelsContainer = this.panel.visualTree.Q<PanelsContainer>();

			leagueNameInput = this.Q<TextField>("LeagueNameField");
			logoPreview = this.Q<Image>("LogoPreview");
			uploadLogoButton = this.Q<Button>("UploadLogoButton");

			saveButton = this.Q<Button>("SaveLeagueButton");
			deleteButton = this.Q<Button>("DeleteLeagueButton");
			cancelButton = this.Q<Button>("CancelButton");

			InitializeEvents();
		}

		public override async void InitializeEntity(int entityId)
		{
			_currentLeagueId = entityId;
			ClearStateChildren();

			await LoadCurrentLeagueData(entityId);
		}

		private async Task LoadCurrentLeagueData(int id)
		{
			string url = $"https://localhost:7185/goalasso-football/leagues/full-info?leagueId={id}";
			using UnityWebRequest request = UnityWebRequest.Get(url);

			Utils.AttachBearerToken(request);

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
					if (logoPreview != null)
					{
						Utils.LoadImageAsync(logoPreview, data.LogoPhoto, defaultLogo);
					}
				}
			}
			else
			{
				pagesContainer.ShowError(Utils.ExtractErrorMessage(request));
			}
		}

		protected override void InitializeEvents()
		{
			if (uploadLogoButton != null)
			{
				uploadLogoButton.clicked += OpenFileBrowser;
			}

			saveButton.clicked += async () =>
			{
				if (AreFieldsValid()) await UpdateLeague();
			};

			deleteButton.clicked += async () => await DeleteLeague();

			cancelButton.clicked += () => panelsContainer.GoBack();
		}

		private void OpenFileBrowser()
		{
			FileBrowser.SetFilters(true, new FileBrowser.Filter("PNG Images", ".png"));
			FileBrowser.SetDefaultFilter(".png");

			FileBrowser.ShowLoadDialog((paths) =>
			{
				if (paths == null || paths.Length == 0) return;

				if (Utils.TryLoadPngImage(paths[0], pagesContainer, out byte[] bytes, out Texture2D tex))
				{
					selectedImagePath = paths[0];
					selectedImageBytes = bytes;
					if (logoPreview != null)
					{
						logoPreview.userData = null;
						logoPreview.image = tex;
					}
				}
			},
			null,
			FileBrowser.PickMode.Files, false, null, null, "Виберіть логотип ліги", "Завантажити");
		}

		private async Task UpdateLeague()
		{
			string url = "https://localhost:7185/goalasso-football/leagues/update";

			List<IMultipartFormSection> formData = new List<IMultipartFormSection>
			{
				new MultipartFormDataSection("LeagueId", _currentLeagueId.ToString()),
				new MultipartFormDataSection("Name", leagueNameInput.value.Trim())
			};

			if (selectedImageBytes != null)
			{
				string fileName = Path.GetFileName(selectedImagePath);
				formData.Add(new MultipartFormFileSection("LogoFile", selectedImageBytes, fileName, "image/png"));
			}

			saveButton.SetEnabled(false);

			using (UnityWebRequest request = UnityWebRequest.Post(url, formData))
			{
				request.method = "PUT";
				Utils.AttachBearerToken(request);

				await request.SendWebRequest();

				if (request.result != UnityWebRequest.Result.Success)
				{
					pagesContainer.ShowError(Utils.ExtractErrorMessage(request));
				}
				else
				{
					selectedImageBytes = null;
					selectedImagePath = null;
					pagesContainer.ShowSuccess(Utils.ExtractMessage(request.downloadHandler?.text, "Дані ліги успішно оновлено"));
				}
			}

			saveButton.SetEnabled(true);
		}

		private async Task DeleteLeague()
		{
			string url = $"https://localhost:7185/goalasso-football/leagues/deactivate/{_currentLeagueId}";
			deleteButton.SetEnabled(false);

			using (UnityWebRequest request = UnityWebRequest.Delete(url))
			{
				request.downloadHandler = new DownloadHandlerBuffer();
				Utils.AttachBearerToken(request);
				await request.SendWebRequest();

				if (request.result != UnityWebRequest.Result.Success)
				{
					pagesContainer.ShowError(Utils.ExtractErrorMessage(request));
					deleteButton.SetEnabled(true);
				}
				else
				{
					string responseText = request.downloadHandler?.text;
					bool wasDeleted = Utils.WasEntityDeleted(responseText, defaultValue: true);
					pagesContainer.ShowSuccess(Utils.ExtractMessage(responseText, "Лігу успішно видалено"));
					panelsContainer.GoBackAfterDelete<LeaguePanel>(_currentLeagueId, wasDeleted);
				}
			}
		}

		private bool AreFieldsValid()
		{
			if (!Utils.ValidateLeagueName(leagueNameInput.value, pagesContainer))
			{
				return false;
			}

			if (selectedImageBytes != null && selectedImageBytes.Length > Utils.MAX_IMAGE_SIZE)
			{
				pagesContainer.ShowError("Файл занадто великий! Максимальний розмір – 2 МБ");
				return false;
			}

			return true;
		}

		protected override void ClearStateChildren()
		{
			selectedImageBytes = null;
			selectedImagePath = null;

			if (leagueNameInput != null)
			{
				leagueNameInput.value = string.Empty;
			}

			if (logoPreview != null)
			{
				logoPreview.userData = null;
				logoPreview.image = null;
			}

			if (saveButton != null) saveButton.SetEnabled(true);
			if (deleteButton != null) deleteButton.SetEnabled(true);
		}

		protected override void InitializeStateChildren() { }
	}
}
