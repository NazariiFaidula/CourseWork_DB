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

public enum LeagueType
{
	[PgName("Таблиця")] Table,
	[PgName("Сітка")] Bracket,
	[PgName("Змішаний")] Mixed,
	[PgName("Звичайний")] Regular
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
	[PgName("Триває")] Live,
	[PgName("Завершений")] Finished
}

public enum SquadPlayerStatus
{
	[PgName("У розгляді")] InReview,
	[PgName("Відхилений")] Rejected,
	[PgName("Прийнятий")] Accepted
}


public enum MatchType
{
	[PgName("Табличний")] Table,
	[PgName("Сітковий")] Bracket,
	[PgName("Звичайний")] Regular
}

public enum PlayerPosition
{
	[PgName("Воротар")] Goalkeeper,
	[PgName("Захисник")] Defender,
	[PgName("Півзахисник")] Midfielder,
	[PgName("Нападник")] Forward
}