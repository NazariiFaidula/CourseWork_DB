using DTO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class AuthPage : Page
	{
		PagesContainer pagesContainer;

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
				bool isTokenValid = await CheckToken(token);

				if (isTokenValid)
				{
					pagesContainer.GoToPage<MainPage>();
					return;
				}
			}

			GoToPanel<RegistrationPanel>();
		}

		private async Task<bool> CheckToken(string token)
		{
			string url = "https://localhost:7185/goalasso-football/auth/check-token";

			Temp temp = new Temp() { token = token };

			string serializedData = JsonConvert.SerializeObject(temp);

			using (UnityWebRequest request = UnityWebRequest.Post(url, serializedData, "application/json"))
			{
				UnityWebRequestAsyncOperation operation = request.SendWebRequest();

				while (!operation.isDone)
				{
					await Task.Yield();
				}

				if (request.result != UnityWebRequest.Result.Success)
				{
					return false;
				}
				else
				{
					Debug.Log(request.downloadHandler.text);
					if(!string.IsNullOrEmpty(request.downloadHandler.text))
					{
						int accountId = int.Parse(request.downloadHandler.text);
						await GetCoachInfo(accountId);
					}
					return true;
				}
			}
		}

		private async Task<bool> GetCoachInfo(int accountId)
		{
			string url = $"https://localhost:7185/goalasso-football/coaches/coach-info?accountId={accountId}";

			using (UnityWebRequest request = UnityWebRequest.Get(url))
			{
				UnityWebRequestAsyncOperation operation = request.SendWebRequest();

				while (!operation.isDone)
				{
					await Task.Yield();
				}

				if (request.result != UnityWebRequest.Result.Success)
				{
					return false;
				}
				else
				{
					Utils.CoachStaticDTO = JsonConvert.DeserializeObject<CoachStaticDTO>(request.downloadHandler.text);
					return true;
				}
			}
		}

		struct Temp
		{
			public string token;
		}

		public override void ClearState()
		{
			
		}
	}
}