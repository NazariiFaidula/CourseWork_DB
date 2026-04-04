using OMG.UI.DatePickerUITK;
using System;
using UnityEngine;
using UnityEngine.UIElements;

public class Temp : MonoBehaviour
{
	[SerializeField] UIDocument uiDocument;

	VisualElement temp;
	VisualElement calendarButton;
	DatePicker calendar;
	void Awake()
	{
		temp = uiDocument.rootVisualElement.Q<VisualElement>("HomeTab");
		calendarButton = uiDocument.rootVisualElement.Q<VisualElement>("CalendarButton");
		calendar = uiDocument.rootVisualElement.Q<DatePicker>("Calendar");

		calendar.RegisterValueChangedCallback(SelectDate);
		calendar.value = DateTime.Today;
		calendar.ClickAgainToDeselect = false;
		temp.RegisterCallback<ClickEvent>(Click);
		calendarButton.RegisterCallback<ClickEvent>(Click2);
	}

	void Click(ClickEvent clickEvent)
	{
		temp.SetActivePseudoState(!temp.hasActivePseudoState);
	}

	void Click2(ClickEvent clickEvent)
	{
		calendar.style.display = DisplayStyle.Flex;
	}

	void SelectDate(ChangeEvent<DateTime?> selected)
	{
		calendarButton.Q<Label>().text = calendar.value.Value.ToString("dd.MM.yyyy");
		calendar.style.display = DisplayStyle.None;
	}
}
