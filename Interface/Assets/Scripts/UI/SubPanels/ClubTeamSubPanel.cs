using DTO;
using UnityEngine;
using UnityEngine.UIElements;

namespace UIElements
{
	[UxmlElement]
	public partial class ClubTeamSubPanel : SubPanel<ClubDTO>
	{
		private PanelsContainer panelsContainer;
		private ScrollView teamPlayersScrollView;
		private VisualElement teamTableHeader;
		private Label emptyTeamLabel;

		[UxmlAttribute] public VisualTreeAsset ClubPlayerContainer { get; set; }

		protected override void InitializeOnce()
		{
			TabButton = this.parent?.Q<Button>("TeamTabButton");

			panelsContainer = this.panel?.visualTree.Q<PanelsContainer>();
			teamTableHeader = this.Q<VisualElement>("TeamTableHeader");
			teamPlayersScrollView = this.Q<ScrollView>("TeamPlayersScrollView");

			emptyTeamLabel = new Label("У складі клубу поки немає гравців")
			{
				name = "EmptyTeamLabel"
			};
			emptyTeamLabel.AddToClassList("grey");
			emptyTeamLabel.style.fontSize = 24;
			emptyTeamLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
			emptyTeamLabel.style.marginTop = 25;
			emptyTeamLabel.style.display = DisplayStyle.None;
			this.Add(emptyTeamLabel);
		}

		public override void SetData(ClubDTO data)
		{
			ClearStateChildren();

			bool hasPlayers = data?.PlayerPreviews != null && data.PlayerPreviews.Count > 0;
			SetEmptyState(!hasPlayers);

			if (!hasPlayers || teamPlayersScrollView == null)
			{
				return;
			}

			for (int i = 0; i < data.PlayerPreviews.Count; i++)
			{
				ClubPlayerPreview player = data.PlayerPreviews[i];
				VisualElement rowRoot = CreatePlayerRowElement();
				Button playerButton = rowRoot as Button ?? rowRoot.Q<Button>("ClubPlayerContainer");

				Label nameLabel = rowRoot.Q<Label>("PlayerNameLabel");
				if (nameLabel != null)
				{
					nameLabel.text = player.FullName;
				}

				Label positionLabel = rowRoot.Q<Label>("PlayerPositionLabel");
				if (positionLabel != null)
				{
					positionLabel.text = player.PlayerPosition.GetEnumDescription();
				}

				if (playerButton != null)
				{
					int playerId = player.PlayerId;
					playerButton.clicked += () => panelsContainer?.GoToPanel<PlayerPanel>(playerId);
				}

				teamPlayersScrollView.Add(rowRoot);

				if (i < data.PlayerPreviews.Count - 1)
				{
					teamPlayersScrollView.Add(Utils.CreateGap(GapDirection.Vertical, 10));
				}
			}
		}

		private VisualElement CreatePlayerRowElement()
		{
			if (ClubPlayerContainer != null)
			{
				return ClubPlayerContainer.CloneTree();
			}

			Button button = new Button
			{
				name = "ClubPlayerContainer"
			};
			button.AddToClassList("light-black");
			button.style.flexGrow = 0;
			button.style.flexShrink = 0;
			button.style.width = Length.Percent(100);
			button.style.borderTopLeftRadius = 15;
			button.style.borderTopRightRadius = 15;
			button.style.borderBottomLeftRadius = 15;
			button.style.borderBottomRightRadius = 15;
			button.style.flexDirection = FlexDirection.Row;
			button.style.justifyContent = Justify.SpaceBetween;
			button.style.alignItems = Align.Center;
			button.style.paddingTop = 15;
			button.style.paddingBottom = 15;
			button.style.paddingLeft = 20;
			button.style.paddingRight = 20;
			button.style.marginTop = 0;
			button.style.marginBottom = 0;
			button.style.marginLeft = 0;
			button.style.marginRight = 0;

			Label nameLabel = new Label
			{
				name = "PlayerNameLabel"
			};
			nameLabel.AddToClassList("white");
			nameLabel.style.flexGrow = 3;
			nameLabel.style.flexShrink = 1;
			nameLabel.style.flexBasis = 0;
			nameLabel.style.fontSize = 23;
			nameLabel.style.unityTextAlign = TextAnchor.MiddleLeft;
			nameLabel.style.marginTop = 0;
			nameLabel.style.marginBottom = 0;
			nameLabel.style.paddingTop = 0;
			nameLabel.style.paddingBottom = 0;
			nameLabel.style.textOverflow = TextOverflow.Ellipsis;
			nameLabel.style.overflow = Overflow.Hidden;

			Label positionLabel = new Label
			{
				name = "PlayerPositionLabel"
			};
			positionLabel.AddToClassList("grey");
			positionLabel.style.flexGrow = 1.5f;
			positionLabel.style.flexShrink = 1;
			positionLabel.style.flexBasis = 0;
			positionLabel.style.fontSize = 22;
			positionLabel.style.unityTextAlign = TextAnchor.MiddleRight;
			positionLabel.style.marginTop = 0;
			positionLabel.style.marginBottom = 0;
			positionLabel.style.paddingTop = 0;
			positionLabel.style.paddingBottom = 0;

			button.Add(nameLabel);
			button.Add(Utils.CreateGap(GapDirection.Horizontal, 15));
			button.Add(positionLabel);
			return button;
		}

		private void SetEmptyState(bool isEmpty)
		{
			if (emptyTeamLabel != null)
			{
				emptyTeamLabel.style.display = isEmpty ? DisplayStyle.Flex : DisplayStyle.None;
			}

			if (teamTableHeader != null)
			{
				teamTableHeader.style.display = isEmpty ? DisplayStyle.None : DisplayStyle.Flex;
			}

			if (teamPlayersScrollView != null)
			{
				teamPlayersScrollView.style.display = isEmpty ? DisplayStyle.None : DisplayStyle.Flex;
			}
		}

		protected override void InitializeStateChildren() { }

		protected override void ClearStateChildren()
		{
			teamPlayersScrollView?.Clear();

			if (emptyTeamLabel != null)
			{
				emptyTeamLabel.style.display = DisplayStyle.None;
			}

			if (teamTableHeader != null)
			{
				teamTableHeader.style.display = DisplayStyle.Flex;
			}
		}
	}
}
