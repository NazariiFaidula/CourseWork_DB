using NpgsqlTypes;

namespace ADO.Models;

public enum AccountType
{
	[PgName("Адміністратор")] Admin,
	[PgName("Тренер")] Coach,
	[PgName("Користувач")] User
}

public enum CardType
{
	[PgName("Червона")] Red,
	[PgName("Жовта")] Yellow,
	[PgName("Друга жовта")] SecondYellow
}

public enum GoalType
{
	[PgName("Гол")] Normal,
	[PgName("Пенальті")] Penalty,
	[PgName("Автогол")] OwnGoal
}

public enum MatchPlayerType
{
	[PgName("Стартовий")] Starting,
	[PgName("На заміні")] Substitute
}

public enum MatchPosition
{
	[PgName("ВРТ")] GK,
	[PgName("ЛЗ")] LB, [PgName("ЦЗ")] CB, [PgName("ПЗ")] RB,
	[PgName("ЛФЗ")] LWB, [PgName("ПФЗ")] RWB,
	[PgName("ЦОП")] CDM, [PgName("ЦП")] CM, [PgName("ЛП")] LM, [PgName("ПП")] RM, [PgName("ЦАП")] CAM,
	[PgName("ЛФА")] LW, [PgName("ПФА")] RW,
	[PgName("НАП")] ST
}

public enum MatchStatus
{
	[PgName("Запланований")] Scheduled,
	[PgName("Триває 1")] FirstHalf,
	[PgName("Перерва")] HalfTime,
	[PgName("Триває 2")] SecondHalf,
	[PgName("Завершений")] Finished
}

public enum SquadPlayerStatus
{
	[PgName("У розгляді")] InReview,
	[PgName("Відхилений")] Rejected,
	[PgName("Прийнятий")] Accepted
}

public enum PlayerPosition
{
	[PgName("Воротар")] Goalkeeper,
	[PgName("Захисник")] Defender,
	[PgName("Півзахисник")] Midfielder,
	[PgName("Нападник")] Forward
}

public enum TransferWindowStatus
{
	[PgName("Відкрите")] Open,
	[PgName("Закрите")] Closed
}

public enum TransferAuctionStatus
{
	[PgName("Активний")] Active,
	[PgName("Очікує затвердження")] PendingApproval,
	[PgName("Затверджений")] Approved,
	[PgName("Завершений")] Completed,
	[PgName("Скасований")] Cancelled
}