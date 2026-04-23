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

		protected override async void InitializeOnce()
		{
			base.InitializeOnce();
			pagesContainer = this.panel.visualTree.Q<PagesContainer>();

			Debug.Log(PlayerPrefs.HasKey("accessToken"));
			if (PlayerPrefs.HasKey("accessToken"))
			{
				string token = PlayerPrefs.GetString("accessToken");
				bool isTokenValid = await CheckToken(token);


				Debug.Log(isTokenValid);
				if (isTokenValid)
				{
					pagesContainer.GoToPage<MainPage>();
					return;
				}
			}
		}

		protected override void InitializeStateChildren()
		{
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