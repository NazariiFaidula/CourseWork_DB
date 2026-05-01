using DTO;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine.Networking;
using UnityEngine.UIElements;

namespace UIElements
{
	public static class Utils
	{
		public const long MAX_IMAGE_SIZE = 2 * 1024 * 1024;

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
				UnityEngine.Debug.Log("fwqfwqfwqfwqffqwfqw");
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
						UnityEngine.Debug.Log(subPanel);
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
						UnityEngine.Debug.Log(subPanel);
						subPanel.TabButton?.SetActive(false);
					}
				}
			}
		}

		public static void SetActive(this VisualElement element, bool isActive)
		{
			string myButtonClass = element.GetClasses().Where(c=>c!="unity-button" && c!="unity-text-element").FirstOrDefault();

			UnityEngine.Debug.Log(myButtonClass);
			if (myButtonClass == null)
			{
				return;
			}

			bool currentActive = myButtonClass.EndsWith("-active");
			if(isActive == currentActive)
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

			UnityEngine.Debug.Log(decodedJson);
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
			switch (base64.Length % 4)
			{
				case 2: base64 += "=="; break;
				case 3: base64 += "="; break;
			}
			return base64;
		}
	}

	public enum GapDirection
	{
		Vertical, Horizontal
	}
}
