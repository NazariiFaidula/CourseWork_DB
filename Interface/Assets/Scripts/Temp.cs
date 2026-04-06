using OMG.UI.DatePickerUITK;
using System;
using UnityEngine;
using UnityEngine.UIElements;

public class Temp : MonoBehaviour
{
	[SerializeField] UIDocument uiDocument;

	VisualElement calendarButton;
	DatePicker calendar;

	bool isCalendarOpened = false;
	void Awake()
	{
		calendarButton = uiDocument.rootVisualElement.Q<VisualElement>("CalendarButton");
		calendar = uiDocument.rootVisualElement.Q<DatePicker>("Calendar");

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
