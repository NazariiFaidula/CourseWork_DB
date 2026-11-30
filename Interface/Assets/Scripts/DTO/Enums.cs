using System;
using System.ComponentModel;

namespace DTO
{
	public enum AccountType
	{
		[Description("Адмін")]
		Admin,
		[Description("Тренер")]
		Coach,
		[Description("Користувач")]
		User
	}

	public enum CardType
	{
		[Description("Червона")]
		Red,
		[Description("Жовта")]
		Yellow,
		[Description("Друга жовта")]
		SecondYellow
	}

	public enum GoalType
	{
		[Description("Гол")]
		Normal,
		[Description("Пенальті")]
		Penalty,
		[Description("Автогол")]
		OwnGoal
	}

	public enum MatchPlayerType
	{
		[Description("Стартовий")]
		Starting,
		[Description("На заміні")]
		Substitute
	}

	public enum MatchPosition
	{
		[Description("ВРТ")] GK,
		[Description("ЛЗ")] LB,
		[Description("ЦЗ")] CB,
		[Description("ПЗ")] RB,
		[Description("ЛФЗ")] LWB,
		[Description("ПФЗ")] RWB,
		[Description("ЦОП")] CDM,
		[Description("ЦП")] CM,
		[Description("ЛП")] LM,
		[Description("ПП")] RM,
		[Description("ЦАП")] CAM,
		[Description("ЛФА")] LW,
		[Description("ПФА")] RW,
		[Description("НАП")] ST
	}

	public enum MatchStatus
	{
		[Description("Запланований")]
		Scheduled,
		[Description("1-й тайм")]
		FirstHalf,
		[Description("Перерва")]
		HalfTime,
		[Description("2-й тайм")]
		SecondHalf,
		[Description("Завершений")]
		Finished
	}

	public enum SquadPlayerStatus
	{
		[Description("У розгляді")]
		InReview,
		[Description("Відхилений")]
		Rejected,
		[Description("Прийнятий")]
		Accepted
	}

	public enum PlayerPosition
	{
		[Description("Воротар")]
		Goalkeeper,
		[Description("Захисник")]
		Defender,
		[Description("Півзахисник")]
		Midfielder,
		[Description("Нападник")]
		Forward
	}

	public enum TransferWindowStatus
	{
		[Description("Відкрите")]
		Open,
		[Description("Закрите")]
		Closed
	}

	public enum TransferAuctionStatus
	{
		[Description("Активний")]
		Active,
		[Description("Очікує затвердження")]
		PendingApproval,
		[Description("Затверджений")]
		Approved,
		[Description("Завершений")]
		Completed,
		[Description("Скасований")]
		Cancelled
	}

	public static class Enums
	{
		public static string GetEnumDescription(this Enum value)
		{
			if (value == null) return string.Empty;

			var field = value.GetType().GetField(value.ToString());
			if (field == null) return value.ToString();

			var attr = (DescriptionAttribute)Attribute.GetCustomAttribute(field, typeof(DescriptionAttribute));
			return attr?.Description ?? value.ToString();
		}
	}
}
