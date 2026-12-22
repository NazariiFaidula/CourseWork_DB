using DTO;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class LeagueMatchesSubPanel : SubPanel<LeagueDTO>
	{
		private PanelsContainer panelsContainer;
		private ScrollView matchesScrollView;
		private Label emptyMatchesLabel;

		private readonly List<LeagueMatchItemController> _activeControllers = new List<LeagueMatchItemController>();
		private IVisualElementScheduledItem _ticker;

		[UxmlAttribute]
		public VisualTreeAsset LeagueContainer { get; set; }

		[UxmlAttribute]
		public VisualTreeAsset MatchContainer { get; set; }

		[UxmlAttribute]
		public Texture2D DefaultImage { get; set; }

		protected override void InitializeOnce()
		{
			AssignTabButton("MatchesTabButton");

			panelsContainer = this.panel?.visualTree.Q<PanelsContainer>("PanelsContainer");
			matchesScrollView = this.Q<ScrollView>("MatchesPanel");

			emptyMatchesLabel = this.Q<Label>("EmptyMatchesLabel");
			if (emptyMatchesLabel == null)
			{
				emptyMatchesLabel = new Label("Матчів не знайдено")
				{
					name = "EmptyMatchesLabel"
				};
				emptyMatchesLabel.AddToClassList("white");
				emptyMatchesLabel.style.fontSize = 24;
				emptyMatchesLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
				emptyMatchesLabel.style.marginTop = 40;
				emptyMatchesLabel.style.display = DisplayStyle.None;
				this.Add(emptyMatchesLabel);
			}

			_ticker = this.schedule.Execute(OnTick).Every(60000);
			_ticker?.Pause();
		}

		public override void SetData(LeagueDTO data)
		{
			ClearStateChildren();

			if (data == null || data.MatchPreviews == null || data.MatchPreviews.All(r => r.Matches == null || r.Matches.Count == 0))
			{
				SetEmptyState(true);
				return;
			}

			if (matchesScrollView == null || MatchContainer == null)
			{
				return;
			}

			SetEmptyState(false);

			bool isFirstRenderedRound = true;

			for (int gIdx = 0; gIdx < data.MatchPreviews.Count; gIdx++)
			{
				RoundMatchPreviewDTO roundGroup = data.MatchPreviews[gIdx];
				List<MatchPreview> roundMatches = roundGroup.Matches;
				if (roundMatches == null || roundMatches.Count == 0) continue;

				if (!isFirstRenderedRound)
				{
					matchesScrollView.Add(Utils.CreateGap(GapDirection.Vertical, 25));
				}
				isFirstRenderedRound = false;

				VisualElement targetMatchesContainer = matchesScrollView;

				if (LeagueContainer != null)
				{
					VisualElement roundContainer = LeagueContainer.CloneTree();

					Button leagueButton = roundContainer.Q<Button>("LeagueButton");
					if (leagueButton != null)
					{
						leagueButton.style.display = DisplayStyle.None;
					}

					VisualElement infoContainer = roundContainer.Q<VisualElement>("LeagueInfoContainer");
					VisualElement headerGap = infoContainer?.Q<VisualElement>("Gap");
					if (headerGap != null)
					{
						headerGap.style.display = DisplayStyle.None;
					}

					Label roundLabel = roundContainer.Q<Label>("LeagueRound");
					if (roundLabel != null)
					{
						roundLabel.text = $"Раунд {roundGroup.Round}";
						roundLabel.RemoveFromClassList("grey");
						roundLabel.AddToClassList("white");
					}

					targetMatchesContainer = roundContainer.Q<VisualElement>("MatchesContainer") ?? matchesScrollView;
					matchesScrollView.Add(roundContainer);
				}

				for (int i = 0; i < roundMatches.Count; i++)
				{
					LeagueMatchItemController controller = InstantiateMatchContainer(targetMatchesContainer, roundMatches[i]);
					if (controller != null)
					{
						_activeControllers.Add(controller);
					}

					if (i < roundMatches.Count - 1)
					{
						targetMatchesContainer.Add(Utils.CreateGap(GapDirection.Vertical, 10));
					}
				}
			}

			if (_activeControllers.Count > 0)
			{
				_ticker?.Resume();
			}
		}

		private LeagueMatchItemController InstantiateMatchContainer(VisualElement container, MatchPreview matchPreview)
		{
			VisualElement instance = MatchContainer.CloneTree();
			instance.name = "MatchInstance";
			container.Add(instance);

			Button matchButton = instance.Q<Button>("MatchContainer");
			if (matchButton != null)
			{
				int matchId = matchPreview.MatchId;
				matchButton.clicked += () => panelsContainer?.GoToPanel<MatchPanel>(matchId);
			}

			Texture2D fallbackLogo = DefaultImage != null
				? DefaultImage
				: instance.Q<Image>("HomeLogoImage")?.image as Texture2D;

			return new LeagueMatchItemController(instance, fallbackLogo, matchPreview);
		}

		private void OnTick()
		{
			_activeControllers.RemoveAll(c => c.Root == null || c.Root.panel == null);

			foreach (LeagueMatchItemController controller in _activeControllers)
			{
				controller.UpdateUI();
			}
		}

		private void SetEmptyState(bool isEmpty)
		{
			if (emptyMatchesLabel != null)
			{
				emptyMatchesLabel.style.display = isEmpty ? DisplayStyle.Flex : DisplayStyle.None;
			}

			if (matchesScrollView != null)
			{
				matchesScrollView.style.display = isEmpty ? DisplayStyle.None : DisplayStyle.Flex;
			}
		}

		protected override void ClearStateChildren()
		{
			_ticker?.Pause();
			_activeControllers.Clear();

			if (matchesScrollView != null)
			{
				matchesScrollView.Clear();
			}

			if (emptyMatchesLabel != null)
			{
				emptyMatchesLabel.style.display = DisplayStyle.None;
			}
		}

		protected override void InitializeStateChildren() { }
	}
}

public class LeagueMatchItemController
{
	private readonly Label _statusLabel;
	private readonly Label _scoreLabel;
	private readonly Label _startDateLabel;
	private MatchPreview _data;
	public VisualElement Root { get; private set; }
	public int MatchId => _data.MatchId;

	private readonly Image homeLogoImage;
	private readonly Image awayLogoImage;
	private readonly Texture2D defaultImage;

	public LeagueMatchItemController(VisualElement root, Texture2D defaultImage, MatchPreview data)
	{
		Root = root;
		_data = data;
		_statusLabel = root.Q<Label>("StatusLabel");
		_scoreLabel = root.Q<Label>("ScoreLabel");
		_startDateLabel = root.Q<Label>("StartDateLabel");

		homeLogoImage = root.Q<Image>("HomeLogoImage");
		awayLogoImage = root.Q<Image>("AwayLogoImage");
		this.defaultImage = defaultImage;

		root.Q<Label>("HomeClubLabel").text = data.HomeClubName ?? "Немає";
		root.Q<Label>("AwayClubLabel").text = data.AwayClubName ?? "Немає";

		RefreshLogos();
		UpdateUI();
	}

	private void RefreshLogos()
	{
		SetupLogo(homeLogoImage, _data.HomeClubLogo);
		SetupLogo(awayLogoImage, _data.AwayClubLogo);
	}

	private void SetupLogo(Image targetImage, string url)
	{
		if (targetImage == null) return;

		targetImage.image = defaultImage;
		if (!string.IsNullOrEmpty(url))
		{
			targetImage.userData = url;
			LoadImageAsync(url, targetImage);
		}
		else
		{
			targetImage.userData = null;
		}
	}

	private async void LoadImageAsync(string url, Image target)
	{
		using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(url))
		{
			var operation = request.SendWebRequest();
			while (!operation.isDone) await Task.Yield();

			if (request.result == UnityWebRequest.Result.Success)
			{
				if (target.userData != null && target.userData.ToString() == url)
				{
					target.image = DownloadHandlerTexture.GetContent(request);
				}
			}
			else
			{
				target.image = defaultImage;
			}
		}
	}

	public void UpdateData(MatchPreview newData) => _data = newData;

	public void UpdateUI()
	{
		bool isLive = _data.MatchStatus == MatchStatus.FirstHalf
			|| _data.MatchStatus == MatchStatus.HalfTime
			|| _data.MatchStatus == MatchStatus.SecondHalf;

		if (_startDateLabel != null)
		{
			DateTime localStart = _data.StartDate.ToLocalTime();
			_startDateLabel.text = isLive
				? localStart.ToString("HH:mm")
				: localStart.ToString("dd.MM.yyyy HH:mm");
		}

		_statusLabel.EnableInClassList("match-status-active", isLive);
		_statusLabel.EnableInClassList("match-status", !isLive);

		if (_data.MatchStatus == MatchStatus.Scheduled)
		{
			_statusLabel.text = _data.MatchStatus.GetEnumDescription();
			_scoreLabel.text = "-";
			return;
		}

		_scoreLabel.text = _data.HomeGoalsCount.HasValue && _data.AwayGoalsCount.HasValue
			? $"{_data.HomeGoalsCount.Value} - {_data.AwayGoalsCount.Value}"
			: "-";

		_statusLabel.text = _data.MatchStatus switch
		{
			MatchStatus.FirstHalf => FormatHalfMinute(_data.CurrentStatusChangedAt ?? _data.StartDate, baseMinute: 0, limitMinute: 45),
			MatchStatus.SecondHalf => FormatHalfMinute(_data.CurrentStatusChangedAt ?? _data.StartDate.AddMinutes(60), baseMinute: 45, limitMinute: 90),
			_ => _data.MatchStatus.GetEnumDescription()
		};
	}

	private static string FormatHalfMinute(DateTime halfStartTime, int baseMinute, int limitMinute)
	{
		int elapsed = Math.Max(1, (int)Math.Ceiling((DateTime.UtcNow - halfStartTime.ToUniversalTime()).TotalMinutes));
		int currentMinute = baseMinute + elapsed;

		return currentMinute <= limitMinute
			? $"{currentMinute}'"
			: $"{limitMinute}+{currentMinute - limitMinute}'";
	}
}