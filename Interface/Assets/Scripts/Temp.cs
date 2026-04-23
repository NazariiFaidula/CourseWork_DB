using OMG.UI.DatePickerUITK;
using System;
using System.Collections.Generic;
using UIElements;
using UnityEngine;
using UnityEngine.UIElements;

public class Temp : MonoBehaviour
{
	[SerializeField] UIDocument uiDocument;

	VisualElement calendarButton;
	DatePicker calendar;

	bool isCalendarOpened = false;

	MultiColumnListView multiColumnListView;
	[SerializeField] StandingsSO temp;

	void Awake()
	{
		calendarButton = uiDocument.rootVisualElement.Q<VisualElement>("CalendarButton");
		calendar = uiDocument.rootVisualElement.Q<DatePicker>("Calendar");
		multiColumnListView = uiDocument.rootVisualElement.Q<MultiColumnListView>("TablePanel");
		multiColumnListView.itemsSource = temp.Standings;

		multiColumnListView.columns["Number"].makeCell = () =>
		{
			Label idk = new Label();
			idk.AddToClassList("white");
			return idk;
		};
		multiColumnListView.columns["Number"].bindCell = (element, index) => {
			(element as Label).text = (index+1).ToString();
		};
		multiColumnListView.columns["Name"].makeCell = () =>
		{
			VisualElement container = new VisualElement();
			container.AddToClassList("nameContainer");
			Image logo = new Image();
			VisualElement gap = new VisualElement();
			gap.name = "Gap";
			Label idk = new Label();
			idk.AddToClassList("white");
			idk.AddToClassList("left");
			container.Add(logo);
			container.Add(gap);
			container.Add(idk);
			return container;
		};
		multiColumnListView.columns["Name"].bindCell = (VisualElement element, int index) => {
			element.Q<Image>().image = temp.Standings[index].Logo;
			element.Q<Label>().text = temp.Standings[index].Name;
		};
		multiColumnListView.columns["Wins"].makeCell = () =>
		{
			Label idk = new Label();
			idk.AddToClassList("white");
			return idk;
		};
		multiColumnListView.columns["Wins"].bindCell = (VisualElement element, int index) => {
			(element as Label).text = temp.Standings[index].Wins.ToString();
		};
		multiColumnListView.columns["Draws"].makeCell = () =>
		{
			Label idk = new Label();
			idk.AddToClassList("white");
			return idk;
		};
		multiColumnListView.columns["Draws"].bindCell = (VisualElement element, int index) => {
			(element as Label).text = temp.Standings[index].Draws.ToString();
		};
		multiColumnListView.columns["Loses"].makeCell = () =>
		{
			Label idk = new Label();
			idk.AddToClassList("white");
			return idk;
		};
		multiColumnListView.columns["Loses"].bindCell = (VisualElement element, int index) => {
			(element as Label).text = temp.Standings[index].Loses.ToString();
		};
		multiColumnListView.columns["Points"].makeCell = () =>
		{
			Label idk = new Label();
			idk.AddToClassList("white");
			return idk;
		};
		multiColumnListView.columns["Points"].bindCell = (VisualElement element, int index) => {
			(element as Label).text = temp.Standings[index].Points.ToString();
		};

		var secondColumn = multiColumnListView.columns[1];

		secondColumn.makeHeader = () => {
			var headerLabel = new Label(secondColumn.title);

			headerLabel.AddToClassList("left");

			return headerLabel;
		};
		multiColumnListView.RefreshItems();

		calendar.RegisterValueChangedCallback(SelectDate);
		calendar.value = DateTime.Today;
		calendar.ClickAgainToDeselect = false;
		calendarButton.RegisterCallback<ClickEvent>(Click2);
	}

	void Click2(ClickEvent clickEvent)
	{
		isCalendarOpened = !isCalendarOpened;

		calendar.style.display = isCalendarOpened ? DisplayStyle.Flex : DisplayStyle.None;
	}

	void SelectDate(ChangeEvent<DateTime?> selected)
	{
		calendarButton.Q<Label>().text = calendar.value.Value.ToString("dd.MM.yyyy");
		calendar.style.display = DisplayStyle.None;
	}
}
