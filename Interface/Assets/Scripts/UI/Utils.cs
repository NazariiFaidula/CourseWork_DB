using DTO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;

namespace UIElements
{
	public static class Utils
	{
		public const long MAX_IMAGE_SIZE = 2 * 1024 * 1024;

		public const string ClubNameRegexPattern = @"^[А-Яа-яІіЇїЄєҐґ0-9 '-]+$";
		public const string FacilityOrLeagueNameRegexPattern = @"^[А-Яа-яІіЇїЄєҐґ0-9 '/-]+$";
		public const string PersonNameRegexPattern = @"^[А-Яа-яІіЇїЄєҐґ '-]+$";
		private static readonly byte[] PngMagicBytes = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

		public static CoachStaticDTO CoachStaticDTO;

		public static void Display(this VisualElement visualElement, bool display, bool allowReload = false, bool clearState = true)
		{
			if(visualElement == null)
			{
				return;
			}

			

			bool currentDisplay = visualElement.resolvedStyle.display == DisplayStyle.Flex ? true : false;
			if(!allowReload && display == currentDisplay)
			{
				return;
			}

			visualElement.style.display = display ? DisplayStyle.Flex : DisplayStyle.None;
			if(visualElement is MyVisualElement myVisualElement)
			{
				if (display)
				{
					myVisualElement.InitializeState();
					if(myVisualElement is Panel panel)
					{
						panel.TabButton?.SetActive(true);
					}
					if (myVisualElement is SubPanel subPanel)
					{
						subPanel.TabButton?.SetActive(true);
					}
				}
				else
				{
					if (clearState)
					{
						myVisualElement.ClearState();
					}
					if (myVisualElement is Panel panel)
					{
						panel.TabButton?.SetActive(false);
					}
					if (myVisualElement is SubPanel subPanel)
					{
						subPanel.TabButton?.SetActive(false);
					}
				}
			}
		}

		public static void SetActive(this VisualElement element, bool isActive)
		{
			string myButtonClass = element.GetClasses().Where(c=>c!="unity-button" && c!="unity-text-element").FirstOrDefault();

			if (myButtonClass == null)
			{
				return;
			}

			bool currentActive = myButtonClass.EndsWith("-active");
			if (isActive == currentActive)
			{
				return;
			}


			if (currentActive)
			{
				myButtonClass = myButtonClass.Substring(0, myButtonClass.Length - 7);
			}

			if(isActive)
			{
				element.RemoveFromClassList(myButtonClass);
				element.AddToClassList(myButtonClass+"-active");
			}
			else
			{
				element.RemoveFromClassList(myButtonClass + "-active");
				element.AddToClassList(myButtonClass);
			}
		}

		public static void SetAdminLinkInteractive(Button button, bool isInteractive)
		{
			if (button == null) return;

			button.SetEnabled(true);
			button.focusable = isInteractive;
			button.pickingMode = isInteractive ? PickingMode.Position : PickingMode.Ignore;

			foreach (VisualElement child in button.Children())
			{
				child.pickingMode = PickingMode.Ignore;
			}
		}

		public static void ShowText(this Label label, string error)
		{
			label.Display(true);
			label.text = error;
		}

		public static VisualElement CreateGap(GapDirection gapDirection, int size)
		{
			VisualElement gap = new VisualElement();
			gap.name = "Gap";
			
			gap.style.flexShrink = 0;
			gap.style.flexGrow = 0;

			if(gapDirection == GapDirection.Vertical)
			{
				gap.style.width = new Length(100, LengthUnit.Percent);
				gap.style.height = new Length(size, LengthUnit.Pixel);
			}
			else if(gapDirection == GapDirection.Horizontal)
			{
				gap.style.width = new Length(size, LengthUnit.Pixel);
				gap.style.height = new Length(100, LengthUnit.Percent);
			}

			return gap;
		}

		public static async Task<List<T>> LoadPreviewData<T>(string entitiesName, string previewsName = "previews")
		{
			string url = $"https://localhost:7185/goalasso-football/{entitiesName}/{previewsName}";
			using (UnityWebRequest request = UnityWebRequest.Get(url))
			{
				var operation = request.SendWebRequest();

				while (!operation.isDone)
				{
					await Task.Yield();
				}

				if (request.result != UnityWebRequest.Result.Success)
				{
					UnityEngine.Debug.LogError($"{request.error}");
					return new List<T>();
				}

				return JsonConvert.DeserializeObject<List<T>>(request.downloadHandler.text);
			}
		}

		public static AccountType GetAccountType(string token)
		{
			if(string.IsNullOrEmpty(token))
			{
				return AccountType.User;
			}

			string payload = token.Split('.')[1];
			string decodedJson = Encoding.UTF8.GetString(Convert.FromBase64String(PadBase(payload)));

			if (IsRoleInJson(decodedJson, "Admin"))
			{
				return AccountType.Admin;
			}
			else if(IsRoleInJson(decodedJson, "Coach"))
			{
				return AccountType.Coach;
			}
			else
			{
				return AccountType.User;
			}
		}

		private static bool IsRoleInJson(string json, string roleName)
		{
			return json.Contains($"\"role\":\"{roleName}\"") ||
				   json.Contains($"identity/claims/role\":\"{roleName}\"");
		}

		private static string PadBase(string base64)
		{
			string s = base64.Replace('-', '+').Replace('_', '/');
			switch (s.Length % 4)
			{
				case 2: s += "=="; break;
				case 3: s += "="; break;
			}
			return s;
		}

		public static string FormatMoney(int amount) => $"{amount:N0} $";

		public static void ConfigureDigitsOnly(IntegerField field, int? maxLength = null, string formatString = null)
		{
			if (field == null) return;

			if (maxLength.HasValue)
			{
				field.maxLength = maxLength.Value;
			}

			if (!string.IsNullOrEmpty(formatString))
			{
				field.formatString = formatString;
				field.RegisterCallback<FocusOutEvent>(_ => field.SetValueWithoutNotify(field.value));
			}

			field.RegisterCallback<KeyDownEvent>(evt =>
			{
				if (evt.ctrlKey || evt.commandKey || evt.altKey) return;
				if (evt.character == '\0' || char.IsControl(evt.character)) return;

				if (evt.character < '0' || evt.character > '9')
				{
					evt.StopImmediatePropagation();
					field.focusController?.IgnoreEvent(evt);
				}
			}, TrickleDown.TrickleDown);
		}

		public static void AttachBearerToken(UnityWebRequest request)
		{
			string token = PlayerPrefs.GetString("accessToken", string.Empty);
			if (!string.IsNullOrEmpty(token))
			{
				request.SetRequestHeader("Authorization", "Bearer " + token);
			}
		}

		public static string ExtractErrorMessage(UnityWebRequest request, string fallback = "Не вдалося виконати запит. Спробуйте пізніше")
		{
			if (request == null) return fallback;

			if (request.result == UnityWebRequest.Result.ConnectionError)
			{
				return "Не вдалося підключитися до сервера. Перевірте з'єднання";
			}

			string statusFallback = request.responseCode switch
			{
				401 => "Сесія завершена або відсутня авторизація. Увійдіть повторно",
				403 => "У вас недостатньо прав для виконання цієї дії",
				404 => "Запитаний ресурс не знайдено",
				>= 500 => "Внутрішня помилка сервера. Спробуйте пізніше",
				_ => fallback
			};

			string responseText = request.downloadHandler?.text;
			if (string.IsNullOrWhiteSpace(responseText)) return statusFallback;

			string trimmed = responseText.Trim();
			try
			{
				JToken token = JToken.Parse(trimmed);
				if (token.Type == JTokenType.String)
				{
					string str = token.ToObject<string>();
					return IsSafeUserMessage(str) ? str.Trim() : statusFallback;
				}
				if (token is JObject obj)
				{
					string msg = (string)obj["message"] ?? (string)obj["error"];
					return IsSafeUserMessage(msg) ? msg.Trim() : statusFallback;
				}
			}
			catch
			{
			}

			string unquoted = trimmed.Trim('"');
			return IsSafeUserMessage(unquoted) ? unquoted : statusFallback;
		}

		private static bool IsSafeUserMessage(string text)
		{
			if (string.IsNullOrWhiteSpace(text)) return false;

			string trimmed = text.Trim();
			if (trimmed.Length > 300) return false;
			if (trimmed.StartsWith("<")) return false;

			string[] technicalMarkers =
			{
				"Exception",
				"StackTrace",
				"at System.",
				"at Microsoft.",
				"at Npgsql.",
				"SQLSTATE",
				"HTTP/1.",
				"{\"type\":",
				"Cannot connect",
				"Request timeout",
				"SSL",
				"One or more validation errors occurred."
			};

			foreach (string marker in technicalMarkers)
			{
				if (trimmed.IndexOf(marker, StringComparison.OrdinalIgnoreCase) >= 0)
				{
					return false;
				}
			}

			return true;
		}

		public static string ExtractMessage(string responseText, string fallback)
		{
			string safeFallback = IsSafeUserMessage(fallback) ? fallback : "Сталася помилка під час виконання запиту";
			if (string.IsNullOrWhiteSpace(responseText)) return safeFallback;

			string trimmed = responseText.Trim();
			try
			{
				JToken token = JToken.Parse(trimmed);
				if (token.Type == JTokenType.String)
				{
					string str = token.ToObject<string>();
					return IsSafeUserMessage(str) ? str.Trim() : safeFallback;
				}
				if (token is JObject obj)
				{
					string msg = (string)obj["message"] ?? (string)obj["error"];
					return IsSafeUserMessage(msg) ? msg.Trim() : safeFallback;
				}
			}
			catch
			{
			}

			string unquoted = trimmed.Trim('"');
			return IsSafeUserMessage(unquoted) ? unquoted : safeFallback;
		}

		public static bool WasEntityDeleted(string responseText, bool defaultValue = false)
		{
			if (string.IsNullOrWhiteSpace(responseText)) return defaultValue;

			try
			{
				if (JToken.Parse(responseText.Trim()) is JObject obj && obj["deleted"] != null)
				{
					return obj["deleted"].Value<bool>();
				}
			}
			catch
			{
			}

			return defaultValue;
		}

		public static async void LoadImageAsync(Image targetImage, string url, Texture2D defaultImage)
		{
			if (targetImage == null) return;

			targetImage.image = defaultImage;
			if (string.IsNullOrWhiteSpace(url))
			{
				targetImage.userData = null;
				return;
			}

			targetImage.userData = url;
			using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(url))
			{
				var operation = request.SendWebRequest();
				while (!operation.isDone) await Task.Yield();

				if (targetImage.userData as string != url) return;

				if (request.result == UnityWebRequest.Result.Success)
				{
					targetImage.image = DownloadHandlerTexture.GetContent(request);
				}
				else
				{
					targetImage.image = defaultImage;
				}
			}
		}

		private static readonly string[] AuctionStatusClasses =
		{
			"status-active",
			"status-pending",
			"status-approved",
			"status-completed",
			"status-cancelled"
		};

		public static void SetWindowStatusBadge(Label label, TransferWindowStatus status)
		{
			if (label == null) return;

			foreach (string cls in AuctionStatusClasses)
			{
				label.RemoveFromClassList(cls);
			}

			label.text = status.GetEnumDescription();
			label.AddToClassList(status == TransferWindowStatus.Open ? "status-active" : "status-cancelled");
		}

		public static void SetAuctionStatusBadge(Label label, TransferAuctionStatus status)
		{
			if (label == null) return;

			foreach (string cls in AuctionStatusClasses)
			{
				label.RemoveFromClassList(cls);
			}

			label.text = status.GetEnumDescription();

			string statusClass = status switch
			{
				TransferAuctionStatus.Active => "status-active",
				TransferAuctionStatus.PendingApproval => "status-pending",
				TransferAuctionStatus.Approved => "status-approved",
				TransferAuctionStatus.Completed => "status-completed",
				TransferAuctionStatus.Cancelled => "status-cancelled",
				_ => "status-completed"
			};
			label.AddToClassList(statusClass);
		}

		public static void PopulateClubMatchList(
			ScrollView scrollView,
			Label emptyLabel,
			List<MatchPreview> matches,
			VisualTreeAsset matchContainer,
			Texture2D defaultImage,
			PanelsContainer panelsContainer,
			List<LeagueMatchItemController> activeControllers,
			IVisualElementScheduledItem ticker)
		{
			ticker?.Pause();
			activeControllers?.Clear();
			scrollView?.Clear();

			bool hasMatches = matches != null && matches.Count > 0;
			if (emptyLabel != null)
			{
				emptyLabel.style.display = hasMatches ? DisplayStyle.None : DisplayStyle.Flex;
			}
			if (scrollView != null)
			{
				scrollView.style.display = hasMatches ? DisplayStyle.Flex : DisplayStyle.None;
			}

			if (!hasMatches || scrollView == null || matchContainer == null)
			{
				return;
			}

			bool hasLiveMatches = false;
			for (int i = 0; i < matches.Count; i++)
			{
				MatchPreview match = matches[i];
				VisualElement instance = matchContainer.CloneTree();
				instance.name = "MatchInstance";
				scrollView.Add(instance);

				Button matchButton = instance.Q<Button>("MatchContainer");
				if (matchButton != null)
				{
					int matchId = match.MatchId;
					matchButton.clicked += () => panelsContainer?.GoToPanel<MatchPanel>(matchId);
				}

				Texture2D fallbackLogo = defaultImage != null
					? defaultImage
					: instance.Q<Image>("HomeLogoImage")?.image as Texture2D;

				activeControllers?.Add(new LeagueMatchItemController(instance, fallbackLogo, match));

				if (match.MatchStatus == MatchStatus.FirstHalf ||
					match.MatchStatus == MatchStatus.HalfTime ||
					match.MatchStatus == MatchStatus.SecondHalf)
				{
					hasLiveMatches = true;
				}

				if (i < matches.Count - 1)
				{
					scrollView.Add(CreateGap(GapDirection.Vertical, 10));
				}
			}

			if (hasLiveMatches)
			{
				ticker?.Resume();
			}
		}

		public static void ConfigureCountryAutocomplete(
			TextField searchInput,
			ListView resultList,
			List<string> allCountries,
			List<string> filteredCountries,
			Action<string> onCountryChanged)
		{
			if (searchInput == null || resultList == null) return;

			resultList.makeItem = () =>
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

			resultList.bindItem = (element, i) =>
			{
				if (i < filteredCountries.Count && element is Label label)
				{
					label.text = filteredCountries[i];
				}
			};

			resultList.itemsSource = filteredCountries;

			searchInput.RegisterValueChangedCallback(evt =>
			{
				onCountryChanged?.Invoke(null);
				string searchTerm = evt.newValue;
				if (string.IsNullOrWhiteSpace(searchTerm))
				{
					resultList.style.display = DisplayStyle.None;
					return;
				}

				filteredCountries.Clear();
				filteredCountries.AddRange(allCountries.Where(x => x.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)));
				resultList.Rebuild();
				resultList.style.display = filteredCountries.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
				resultList.ClearSelection();
			});

			resultList.selectionChanged += objects =>
			{
				if (objects.FirstOrDefault() is string selectedCountry)
				{
					onCountryChanged?.Invoke(selectedCountry);
					searchInput.SetValueWithoutNotify(selectedCountry);
					resultList.style.display = DisplayStyle.None;
				}
			};

			searchInput.RegisterCallback<FocusOutEvent>(_ =>
			{
				searchInput.schedule.Execute(() => resultList.style.display = DisplayStyle.None).StartingIn(150);
			});
		}

		public static bool ValidateClubName(string rawName, PagesContainer pagesContainer)
		{
			string trimmed = rawName?.Trim() ?? string.Empty;
			if (trimmed.Length < 3 || trimmed.Length > 50)
			{
				pagesContainer?.ShowError("Довжина назви клубу має бути від 3 до 50 символів");
				return false;
			}

			if (!Regex.IsMatch(trimmed, ClubNameRegexPattern))
			{
				pagesContainer?.ShowError("Назву клубу введено некоректно (латиниця заборонена)");
				return false;
			}

			return true;
		}

		public static bool ValidateStadiumName(string rawName, PagesContainer pagesContainer)
		{
			string trimmed = rawName?.Trim() ?? string.Empty;
			if (trimmed.Length < 3 || trimmed.Length > 50)
			{
				pagesContainer?.ShowError("Довжина назви стадіону має бути від 3 до 50 символів");
				return false;
			}

			if (!Regex.IsMatch(trimmed, FacilityOrLeagueNameRegexPattern))
			{
				pagesContainer?.ShowError("Назву стадіону введено некоректно (латиниця заборонена)");
				return false;
			}

			return true;
		}

		public static bool ValidateLeagueName(string rawName, PagesContainer pagesContainer)
		{
			string trimmed = rawName?.Trim() ?? string.Empty;
			if (trimmed.Length < 3 || trimmed.Length > 50)
			{
				pagesContainer?.ShowError("Довжина назви ліги має бути від 3 до 50 символів");
				return false;
			}

			if (!Regex.IsMatch(trimmed, FacilityOrLeagueNameRegexPattern))
			{
				pagesContainer?.ShowError("Назву ліги введено некоректно (латиниця заборонена)");
				return false;
			}

			return true;
		}

		public static bool ValidatePersonName(
			string rawName,
			int minLength,
			int maxLength,
			string lengthError,
			string formatError,
			PagesContainer pagesContainer)
		{
			string trimmed = rawName?.Trim() ?? string.Empty;
			if (trimmed.Length < minLength || trimmed.Length > maxLength)
			{
				pagesContainer?.ShowError(lengthError);
				return false;
			}

			if (!Regex.IsMatch(trimmed, PersonNameRegexPattern))
			{
				pagesContainer?.ShowError(formatError);
				return false;
			}

			return true;
		}

		public static bool TryLoadPngImage(
			string filePath,
			PagesContainer pagesContainer,
			out byte[] bytes,
			out Texture2D texture)
		{
			bytes = null;
			texture = null;

			if (string.IsNullOrWhiteSpace(filePath) ||
				!string.Equals(Path.GetExtension(filePath), ".png", StringComparison.OrdinalIgnoreCase))
			{
				pagesContainer?.ShowError("Дозволено вибирати лише зображення у форматі PNG (.png)");
				return false;
			}

			byte[] loadedBytes = File.ReadAllBytes(filePath);
			if (loadedBytes.Length == 0)
			{
				pagesContainer?.ShowError("Обраний файл порожній");
				return false;
			}

			if (loadedBytes.Length > MAX_IMAGE_SIZE)
			{
				pagesContainer?.ShowError("Файл занадто великий! Максимальний розмір – 2 МБ");
				return false;
			}

			if (loadedBytes.Length < PngMagicBytes.Length ||
				!PngMagicBytes.SequenceEqual(loadedBytes.Take(PngMagicBytes.Length)))
			{
				pagesContainer?.ShowError("Файл не є дійсним PNG-зображенням");
				return false;
			}

			Texture2D tex = new Texture2D(2, 2);
			if (!tex.LoadImage(loadedBytes))
			{
				UnityEngine.Object.Destroy(tex);
				pagesContainer?.ShowError("Не вдалося завантажити PNG-зображення");
				return false;
			}

			bytes = loadedBytes;
			texture = tex;
			return true;
		}

		public static bool ValidateRefereeFields(string fullName, string selectedCountry, PagesContainer pagesContainer)
		{
			if (!ValidatePersonName(
				fullName,
				3,
				50,
				"Довжина ПІБ судді має бути від 3 до 50 символів",
				"ПІБ судді введено некоректно (латиниця та цифри заборонені)",
				pagesContainer))
			{
				return false;
			}

			if (string.IsNullOrWhiteSpace(selectedCountry))
			{
				pagesContainer?.ShowError("Оберіть країну");
				return false;
			}

			return true;
		}
	}

	public enum GapDirection
	{
		Vertical, Horizontal
	}
}
