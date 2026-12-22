using DTO;
using Newtonsoft.Json;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class AuthPage : Page
	{
		private PagesContainer pagesContainer;

		protected override void InitializeOnce()
		{
			base.InitializeOnce();
			pagesContainer = this.panel.visualTree.Q<PagesContainer>();
		}

		protected override async void InitializeStateChildren()
		{
			if (PlayerPrefs.HasKey("accessToken"))
			{
				string token = PlayerPrefs.GetString("accessToken");
				if (!string.IsNullOrEmpty(token))
				{
					bool isTokenValid = await CheckToken(token);
					if (isTokenValid)
					{
						pagesContainer.GoToPage<MainPage>();
						return;
					}
				}
			}

			Utils.CoachStaticDTO = null;
			GoToPanel<RegistrationPanel>();
		}

		private async Task<bool> CheckToken(string token)
		{
			string url = "https://localhost:7185/goalasso-football/auth/check-token";
			string serializedData = JsonConvert.SerializeObject(new TokenPayload { token = token });

			using (UnityWebRequest request = UnityWebRequest.Post(url, serializedData, "application/json"))
			{
				var operation = request.SendWebRequest();
				while (!operation.isDone) await Task.Yield();

				if (request.result != UnityWebRequest.Result.Success)
				{
					Utils.CoachStaticDTO = null;
					if (request.result == UnityWebRequest.Result.ProtocolError)
					{
						PlayerPrefs.DeleteKey("accessToken");
					}
					return false;
				}

				Utils.CoachStaticDTO = null;
				string responseText = request.downloadHandler?.text?.Trim();
				if (int.TryParse(responseText, out int accountId))
				{
					await GetCoachInfo(accountId);
				}

				return true;
			}
		}

		private async Task<bool> GetCoachInfo(int accountId)
		{
			string url = $"https://localhost:7185/goalasso-football/coaches/coach-info?accountId={accountId}";

			using (UnityWebRequest request = UnityWebRequest.Get(url))
			{
				Utils.AttachBearerToken(request);
				var operation = request.SendWebRequest();
				while (!operation.isDone) await Task.Yield();

				if (request.result != UnityWebRequest.Result.Success)
				{
					Utils.CoachStaticDTO = null;
					return false;
				}

				Utils.CoachStaticDTO = JsonConvert.DeserializeObject<CoachStaticDTO>(request.downloadHandler.text);
				return true;
			}
		}

		private struct TokenPayload
		{
			public string token;
		}

		protected override void ClearStateChildren() { }
	}
}