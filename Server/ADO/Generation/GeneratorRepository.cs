using ADO.Models;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json.Linq;
using System.Security.Cryptography;
using System.Text;

namespace ADO.Repositories
{
	public class GeneratorRepository
	{
		private readonly PostgresContext _context;
		private readonly Random _random;
		private readonly string _logFilePath;
		private const string START_SALT = "сіль";
		private const string END_SALT = "сіль";
		private const string DEFAULT_PASSWORD = "1234Qwerty!";

		private readonly string[] _firstNames = { "Олександр", "Михайло", "Андрій", "Артем", "Віктор", "Тарас", "Ілля", "Віталій", "Георгій", "Микола", "Сергій", "Володимир", "Дмитро", "Денис", "Руслан" };
		private readonly string[] _lastNames = { "Зінченко", "Мудрик", "Ярмоленко", "Довбик", "Циганков", "Степаненко", "Забарний", "Миколенко", "Бущан", "Шапаренко", "Конопля", "Матвієнко" };
		private readonly static Dictionary<string, List<string>> CountryCities = new Dictionary<string, List<string>>
		{
			{ "Україна", new List<string> { "Київ", "Львів", "Одеса", "Харків", "Дніпро", "Донецьк", "Запоріжжя", "Вінниця", "Полтава", "Чернігів" } },
			{ "Англія", new List<string> { "Лондон", "Манчестер", "Ліверпуль", "Бірмінгем", "Лідс", "Ньюкасл", "Шеффілд", "Брістоль", "Лестер", "Ноттінгем" } },
			{ "Іспанія", new List<string> { "Мадрид", "Барселона", "Валенсія", "Севілья", "Більбао", "Малага", "Сарагоса", "Мурсія", "Пальма", "Віго" } },
			{ "Німеччина", new List<string> { "Берлін", "Мюнхен", "Дортмунд", "Гамбург", "Франкфурт", "Кельн", "Лейпциг", "Штутгарт", "Бремен", "Дюссельдорф" } },
			{ "Італія", new List<string> { "Рим", "Мілан", "Неаполь", "Турин", "Флоренція", "Генуя", "Палермо", "Болонья", "Верона", "Барі" } },
			{ "Франція", new List<string> { "Париж", "Марсель", "Ліон", "Лілль", "Ніцца", "Нант", "Бордо", "Страсбург", "Монпельє", "Тулуза" } },
			{ "Польща", new List<string> { "Варшава", "Краків", "Вроцлав", "Познань", "Гданськ", "Лодзь", "Щецин", "Бидгощ", "Люблін", "Катовіце" } },
			{ "Португалія", new List<string> { "Лісабон", "Порту", "Брага", "Коїмбра", "Фуншал", "Сетубал", "Авейру", "Фару", "Евора", "Візеу" } },
			{ "Нідерланди", new List<string> { "Амстердам", "Роттердам", "Утрехт", "Ейндговен", "Гронінген", "Тілбург", "Алмере", "Бреда", "Неймеген", "Енсхеде" } },
			{ "Бельгія", new List<string> { "Брюссель", "Антверпен", "Гент", "Шарлеруа", "Льєж", "Брюгге", "Намюр", "Левен", "Монс", "Мехелен" } },
			{ "Хорватія", new List<string> { "Загреб", "Спліт", "Рієка", "Осієк", "Задар", "Пула", "Славонський Брод", "Карловаць", "Вараждин", "Шибеник" } },
			{ "Швейцарія", new List<string> { "Цюрих", "Женева", "Базель", "Берн", "Лозанна", "Люцерн", "Санкт-Галлен", "Лугано", "Фрібур", "Тун" } },
			{ "Данія", new List<string> { "Копенгаген", "Орхус", "Оденсе", "Ольборг", "Есб'єрг", "Раннерс", "Кольдінг", "Горсенс", "Вайле", "Роскілле" } },
			{ "Австрія", new List<string> { "Відень", "Грац", "Лінц", "Зальцбург", "Інсбрук", "Клагенфурт", "Філлах", "Вельс", "Санкт-Пельтен", "Дорнбірн" } },
			{ "Швеція", new List<string> { "Стокгольм", "Гетеборг", "Мальме", "Уппсала", "Вестерос", "Еребру", "Лінчепінг", "Гельсінгборг", "Єнчепінг", "Норрчепінг" } },
			{ "Норвегія", new List<string> { "Осло", "Берген", "Тронхейм", "Ставангер", "Драммен", "Фредрікстад", "Шієн", "Крістіансанн", "Олесунн", "Тенсберг" } },
			{ "Туреччина", new List<string> { "Стамбул", "Анкара", "Ізмір", "Бурса", "Анталія", "Адана", "Конья", "Газіантеп", "Трабзон", "Самсун" } },
			{ "Чехія", new List<string> { "Прага", "Брно", "Острава", "Пльзень", "Ліберець", "Оломоуць", "Усті-над-Лабем", "Чеське Будейовіце", "Градець-Кралове", "Пардубіце" } },
			{ "Греція", new List<string> { "Афіни", "Салоніки", "Патри", "Іракліон", "Лариса", "Волос", "Яніна", "Трикала", "Халкіда", "Серре" } },
			{ "Румунія", new List<string> { "Бухарест", "Клуж-Напока", "Тімішоара", "Ясси", "Констанца", "Крайова", "Брашов", "Галац", "Плоєшті", "Орадя" } },
			{ "Шотландія", new List<string> { "Глазго", "Единбург", "Абердін", "Данді", "Пейслі", "Іст-Кілбрайд", "Лівінгстон", "Гамільтон", "Інвернесс", "Перт" } },
			{ "Сербія", new List<string> { "Белград", "Новий Сад", "Ниш", "Крагуєваць", "Суботиця", "Лесковаць", "Панчево", "Крушеваць", "Чачак", "Новий Пазар" } },
			{ "Болгарія", new List<string> { "Софія", "Пловдив", "Варна", "Бургас", "Русе", "Стара Загора", "Плевен", "Слівен", "Добрич", "Шумен" } },
			{ "Угорщина", new List<string> { "Будапешт", "Дебрецен", "Сегед", "Мішкольц", "Печ", "Дьєр", "Ніредьгаза", "Кечкемет", "Секешфегервар", "Сомбатгей" } },
			{ "Ірландія", new List<string> { "Дублін", "Корк", "Лімерик", "Голвей", "Вотерфорд", "Дроеда", "Дандолк", "Слайго", "Тралі", "Енніс" } },
			{ "Бразилія", new List<string> { "Бразиліа", "Ріо-де-Жанейро", "Сан-Паулу", "Салвадор", "Форталеза", "Белу-Оризонті", "Куритиба", "Манаус", "Порту-Алегрі", "Ресіфі" } },
			{ "Аргентина", new List<string> { "Буенос-Айрес", "Кордова", "Росаріо", "Мендоса", "Ла-Плата", "Сальта", "Санта-Фе", "Сан-Хуан", "Мар-дель-Плата", "Неукен" } },
			{ "Уругвай", new List<string> { "Монтевідео", "Сальто", "Сьюдад-де-ла-Коста", "Пайсанду", "Лас-П'єдрас", "Ривера", "Мальдонадо", "Такуарембо", "Мело", "Артігас" } },
			{ "Колумбія", new List<string> { "Богота", "Медельїн", "Калі", "Барранкілья", "Картахена", "Кукута", "Букараманга", "Ібаге", "Перейра", "Санта-Марта" } },
			{ "Чилі", new List<string> { "Сантьяго", "Вальпараїсо", "Консепсьйон", "Ла-Серена", "Антофагаста", "Тімуко", "Ікіке", "Ранкагуа", "Пуерто-Монтт", "Талька" } },
			{ "США", new List<string> { "Вашингтон", "Нью-Йорк", "Лос-Анджелес", "Чикаго", "Х'юстон", "Маямі", "Філадельфія", "Фінікс", "Атланта", "Бостон" } },
			{ "Мексика", new List<string> { "Мехіко", "Гвадалахара", "Монтеррей", "Пуебла", "Тіхуана", "Леон", "Сьюдад-Хуарес", "Сапопан", "Меріда", "Сан-Луїс-Потосі" } },
			{ "Канада", new List<string> { "Оттава", "Торонто", "Монреаль", "Ванкувер", "Калгарі", "Едмонтон", "Вінніпег", "Квебек", "Гамільтон", "Лондон" } },
			{ "Марокко", new List<string> { "Рабат", "Касабланка", "Марракеш", "Фес", "Танжер", "Агадір", "Мекнес", "Уджда", "Кенітра", "Тетуан" } },
			{ "Єгипет", new List<string> { "Каїр", "Александрія", "Гіза", "Шубра-ель-Хейма", "Порт-Саїд", "Суец", "Луксор", "Мансура", "Танта", "Асьют" } },
			{ "Нігерія", new List<string> { "Абуджа", "Лагос", "Кано", "Ібадан", "Бенін-Сіті", "Порт-Харкорт", "Кадуна", "Оніча", "Майдугурі", "Ілорін" } },
			{ "Сенегал", new List<string> { "Дакар", "Туба", "Тієс", "Каолак", "Мбур", "Рюфіск", "Сен-Луї", "Зігіншор", "Діурбель", "Луга" } },
			{ "ПАР", new List<string> { "Преторія", "Йоганнесбург", "Кейптаун", "Дурбан", "Гебеха", "Блумфонтейн", "Іст-Лондон", "Полокване", "Нельспрюйт", "Кімберлі" } },
			{ "Японія", new List<string> { "Токіо", "Йокогама", "Осака", "Нагоя", "Саппоро", "Фукуока", "Кобе", "Кіото", "Сайтама", "Хіросіма" } },
			{ "Південна Корея", new List<string> { "Сеул", "Пусан", "Інчхон", "Тегу", "Теджон", "Кванджу", "Ульсан", "Сувон", "Чханвон", "Чонджу" } },
			{ "Саудівська Аравія", new List<string> { "Ер-Ріяд", "Джидда", "Мекка", "Медина", "Даммам", "Ель-Хуфуф", "Таїф", "Табук", "Бурайда", "Хаміс-Мушайт" } },
			{ "Катар", new List<string> { "Доха", "Ер-Раян", "Ель-Вакра", "Ель-Хаур", "Ед-Даїян", "Умм-Салаль", "Еш-Шамаль", "Духан", "Месаїд", "Лусаїл" } },
			{ "Австралія", new List<string> { "Канберра", "Сідней", "Мельбурн", "Брисбен", "Перт", "Аделаїда", "Голд-Кост", "Ньюкасл", "Гобарт", "Дарвін" } },
			{ "Китай", new List<string> { "Пекін", "Шанхай", "Гуанчжоу", "Шеньчжень", "Ченду", "Ухань", "Тяньцзінь", "Чунцин", "Нанкін", "Сіань" } },
			{ "Словаччина", new List<string> { "Братислава", "Кошиці", "Пряшів", "Жиліна", "Нітра", "Банська Бистриця", "Трнава", "Мартін", "Тренчин", "Попрад" } },
			{ "Грузія", new List<string> { "Тбілісі", "Батумі", "Кутаїсі", "Руставі", "Горі", "Зугдіді", "Поті", "Хашурі", "Самтредіа", "Сенакі" } },
			{ "Казахстан", new List<string> { "Астана", "Алмати", "Шимкент", "Караганда", "Актобе", "Тараз", "Павлодар", "Усть-Каменогорськ", "Семей", "Атирау" } },
			{ "Фінляндія", new List<string> { "Гельсінкі", "Еспоо", "Тампере", "Вантаа", "Оулу", "Турку", "Ювяскюля", "Лахті", "Куопіо", "Порі" } },
			{ "Ізраїль", new List<string> { "Єрусалим", "Тель-Авів", "Хайфа", "Рішон-ле-Ціон", "Петах-Тіква", "Ашдод", "Нетанья", "Беер-Шева", "Холон", "Бней-Брак" } },
			{ "Нова Зеландія", new List<string> { "Веллінгтон", "Окленд", "Крайстчерч", "Гамільтон", "Тауранга", "Данідін", "Лоуер-Гатт", "Фангареї", "Нейпір", "Інверкаргілл" } }
		};
		private readonly string[] _clubNames = { "Динамо", "Шахтар", "Зоря", "Ворскла", "Дніпро-1", "Чорноморець", "Металіст", "Кривбас" };
		private readonly string[] _stadiumNames = { "Олімпійський", "Арена Львів", "Металіст", "Дніпро-Арена", "Чорноморець", "Славутич-Арена" };

		public GeneratorRepository(PostgresContext context)
		{
			_context = context;
			_random = new Random(2026);
			_logFilePath = Path.Combine(Directory.GetCurrentDirectory(), "Generation", $"GenerationLog_{DateTime.Now:yyyyMMdd_HHmmss}.txt");
		}

		public string HashPassword(string password)
		{
			using (SHA256 sha256Hash = SHA256.Create())
			{
				string saltPassword = START_SALT + password + END_SALT;
				byte[] bytes = sha256Hash.ComputeHash(Encoding.UTF8.GetBytes(saltPassword));
				StringBuilder builder = new StringBuilder();
				for (int i = 0; i < bytes.Length; i++) builder.Append(bytes[i].ToString("x2"));
				return builder.ToString();
			}
		}

		public async Task GenerateDataAsync(string jsonFilePath)
		{
			Directory.CreateDirectory(Path.GetDirectoryName(_logFilePath)!);
			await File.WriteAllTextAsync(_logFilePath, "--- Початок транзакційної генерації ---\n");

			using var transaction = await _context.Database.BeginTransactionAsync();
			try
			{
				var existingStadiums = new HashSet<(string Name, string Country, string City)>(
					(await _context.Stadiums.Select(s => new { s.Name, s.Country, s.City }).ToListAsync())
					.Select(x => (x.Name.Trim().ToLower(), x.Country.Trim().ToLower(), x.City.Trim().ToLower()))
				);

				var existingEmails = new HashSet<string>(
					await _context.Accounts.Select(a => a.Email).ToListAsync(),
					StringComparer.OrdinalIgnoreCase
				);

				await LoadJsonDataAsync(jsonFilePath, existingEmails, existingStadiums);
				await GenerateMissingBaseEntitiesAsync(100, existingEmails, existingStadiums);

				var clubs = await _context.Clubs.ToListAsync();
				await GeneratePlayersForClubsAsync(clubs);

				var leagues = await GenerateLeaguesAsync();
				int clubsPerLeague = 12;

				for (int i = 0; i < leagues.Count; i++)
				{
					var leagueClubs = clubs.Skip(i * clubsPerLeague).Take(clubsPerLeague).ToList();
					if (leagueClubs.Count < 2) continue;

					foreach (var club in leagueClubs)
					{
						leagues[i].LeagueClubs.Add(new LeagueClub
						{
							LeagueId = leagues[i].LeagueId,
							ClubId = club.ClubId
						});
					}

					if (leagues[i].DateEnd < DateOnly.FromDateTime(DateTime.UtcNow))
					{
						leagues[i].WinnerClubId = leagueClubs[0].ClubId;
					}

					await _context.SaveChangesAsync();

					await GenerateRoundRobinScheduleAsync(leagues[i], leagueClubs);
				}

				var allMatches = await _context.Matches.ToListAsync();
				var now = DateTime.UtcNow;

				foreach (var match in allMatches)
				{
					if (match.MatchStatus == MatchStatus.Finished ||
						match.MatchStatus == MatchStatus.FirstHalf ||
						match.MatchStatus == MatchStatus.HalfTime ||
						match.MatchStatus == MatchStatus.SecondHalf)
					{
						await GenerateMatchDetailsAsync(match, now);
					}
					else if (match.MatchStatus == MatchStatus.Scheduled && match.PlannedDate <= now.AddDays(10))
					{
						await GeneratePartialUpcomingSquadsAsync(match, now);
					}
				}

				await GenerateTransferWindowsAsync(clubs, now);

				await _context.SaveChangesAsync();
				await transaction.CommitAsync();
				await File.AppendAllTextAsync(_logFilePath, "--- Генерація успішно завершена ---\n");
			}
			catch (Exception ex)
			{
				await transaction.RollbackAsync();
				await File.AppendAllTextAsync(_logFilePath, $"!!! КРИТИЧНА ПОМИЛКА: {ex.Message}. Транзакцію відкочено.\n");
				throw;
			}
		}

		private async Task<List<League>> GenerateLeaguesAsync()
		{
			var now = DateTime.UtcNow;
			var today = DateOnly.FromDateTime(now);
			var leagues = new List<League>();

			var finishedStart = today.AddMonths(-10);
			leagues.Add(new League
			{
				Name = $"Україна Прем'єр-Ліга {finishedStart.Year}/{finishedStart.AddMonths(8).Year}",
				DateStart = finishedStart,
				DateEnd = finishedStart.AddMonths(8),
				LogoPhoto = "league_default.png"
			});

			for (int i = 0; i < 3; i++)
			{
				int daysBetweenRounds = 11;
				int liveRoundIndex = 10 + i;
				var activeStart = today.AddDays(-(liveRoundIndex * daysBetweenRounds));
				var activeEnd = activeStart.AddDays(22 * daysBetweenRounds + 14);
				string country = CountryCities.Keys.ElementAt(i + 1);

				leagues.Add(new League
				{
					Name = $"{country} Ліга {activeStart.Year}/{activeEnd.Year}",
					DateStart = activeStart,
					DateEnd = activeEnd,
					LogoPhoto = "league_default.png"
				});
			}

			var upcomingStart = today.AddDays(21);
			leagues.Add(new League
			{
				Name = $"Польща Екстракласа {upcomingStart.Year}/{upcomingStart.AddMonths(8).Year}",
				DateStart = upcomingStart,
				DateEnd = upcomingStart.AddMonths(8),
				LogoPhoto = "league_default.png"
			});

			_context.Leagues.AddRange(leagues);
			await _context.SaveChangesAsync();
			return leagues;
		}

		private async Task GenerateRoundRobinScheduleAsync(League league, List<Club> clubs)
		{
			var now = DateTime.UtcNow;
			int n = clubs.Count;
			if (n % 2 != 0) n--;

			var workingClubs = clubs.Take(n).ToList();
			int halfSize = n / 2;
			int singleLegRounds = n - 1;
			int totalRounds = singleLegRounds * 2;

			DateTime seasonStart = league.DateStart.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
			DateTime seasonEnd = league.DateEnd.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
			double totalSeasonDays = Math.Max(totalRounds * 7, (seasonEnd - seasonStart).TotalDays);
			double daysPerRound = totalSeasonDays / totalRounds;

			var rotation = workingClubs.Skip(1).ToList();

			for (int round = 0; round < totalRounds; round++)
			{
				bool isSecondLeg = round >= singleLegRounds;
				int roundInLeg = round % singleLegRounds;
				DateTime roundDate = seasonStart.AddDays(Math.Round(round * daysPerRound));
				bool isTodayRound = roundDate.Date == now.Date;

				var roundPairs = new List<(Club Home, Club Away)>();

				var firstOpponent = rotation[roundInLeg % rotation.Count];
				if ((!isSecondLeg && round % 2 == 0) || (isSecondLeg && round % 2 != 0))
					roundPairs.Add((workingClubs[0], firstOpponent));
				else
					roundPairs.Add((firstOpponent, workingClubs[0]));

				for (int idx = 1; idx < halfSize; idx++)
				{
					int firstIdx = (roundInLeg + idx) % rotation.Count;
					int secondIdx = (roundInLeg + rotation.Count - idx) % rotation.Count;
					var teamA = rotation[firstIdx];
					var teamB = rotation[secondIdx];

					if ((!isSecondLeg && (round + idx) % 2 == 0) || (isSecondLeg && (round + idx) % 2 != 0))
						roundPairs.Add((teamA, teamB));
					else
						roundPairs.Add((teamB, teamA));
				}

				for (int mIdx = 0; mIdx < roundPairs.Count; mIdx++)
				{
					var (home, away) = roundPairs[mIdx];
					DateTime kickoffTime;

					if (isTodayRound)
					{
						kickoffTime = mIdx switch
						{
							0 => now.AddMinutes(-22),
							1 => now.AddMinutes(-52),
							2 => now.AddMinutes(-74),
							3 => now.AddHours(-3),
							_ => now.AddHours(2 + (mIdx - 4))
						};
						kickoffTime = DateTime.SpecifyKind(kickoffTime, DateTimeKind.Utc);
					}
					else
					{
						int dayOffset = mIdx < halfSize / 2 ? 0 : 1;
						int hour = 13 + ((mIdx % 3) * 2);
						kickoffTime = DateTime.SpecifyKind(
							new DateTime(roundDate.Year, roundDate.Month, roundDate.Day, hour, 0, 0).AddDays(dayOffset),
							DateTimeKind.Utc);
					}

					var match = CreateMatchObject(league, home, away, kickoffTime, (short)(round + 1), now);
					_context.Matches.Add(match);
				}
			}

			await _context.SaveChangesAsync();
		}

		private Match CreateMatchObject(League league, Club home, Club away, DateTime date, short round, DateTime now)
		{
			var match = new Match
			{
				LeagueId = league.LeagueId,
				HomeClubId = home.ClubId,
				HomeCoachId = home.CoachId,
				AwayClubId = away.ClubId,
				AwayCoachId = away.CoachId,
				StadiumId = home.StadiumId,
				PlannedDate = date,
				Round = round,
				RefereeFullName = $"{_firstNames[_random.Next(_firstNames.Length)]} {_lastNames[_random.Next(_lastNames.Length)]}"
			};

			match.StatusHistory.Add(new MatchStatusHistory
			{
				MatchStatus = MatchStatus.Scheduled,
				ChangedAt = date.AddDays(-7)
			});

			if (date < now)
			{
				double minutesPassed = (now - date).TotalMinutes;

				if (minutesPassed >= 105)
				{
					match.MatchStatus = MatchStatus.Finished;
					match.HomeGoalsCount = _random.Next(0, 5);
					match.AwayGoalsCount = _random.Next(0, 5);

					match.StatusHistory.Add(new MatchStatusHistory { MatchStatus = MatchStatus.FirstHalf, ChangedAt = date });
					match.StatusHistory.Add(new MatchStatusHistory { MatchStatus = MatchStatus.HalfTime, ChangedAt = date.AddMinutes(45) });
					match.StatusHistory.Add(new MatchStatusHistory { MatchStatus = MatchStatus.SecondHalf, ChangedAt = date.AddMinutes(60) });
					match.StatusHistory.Add(new MatchStatusHistory { MatchStatus = MatchStatus.Finished, ChangedAt = date.AddMinutes(105) });
				}
				else if (minutesPassed >= 60)
				{
					match.MatchStatus = MatchStatus.SecondHalf;
					match.HomeGoalsCount = _random.Next(0, 4);
					match.AwayGoalsCount = _random.Next(0, 4);

					match.StatusHistory.Add(new MatchStatusHistory { MatchStatus = MatchStatus.FirstHalf, ChangedAt = date });
					match.StatusHistory.Add(new MatchStatusHistory { MatchStatus = MatchStatus.HalfTime, ChangedAt = date.AddMinutes(45) });
					match.StatusHistory.Add(new MatchStatusHistory { MatchStatus = MatchStatus.SecondHalf, ChangedAt = date.AddMinutes(60) });
				}
				else if (minutesPassed >= 45)
				{
					match.MatchStatus = MatchStatus.HalfTime;
					match.HomeGoalsCount = _random.Next(0, 3);
					match.AwayGoalsCount = _random.Next(0, 3);

					match.StatusHistory.Add(new MatchStatusHistory { MatchStatus = MatchStatus.FirstHalf, ChangedAt = date });
					match.StatusHistory.Add(new MatchStatusHistory { MatchStatus = MatchStatus.HalfTime, ChangedAt = date.AddMinutes(45) });
				}
				else
				{
					match.MatchStatus = MatchStatus.FirstHalf;
					match.HomeGoalsCount = _random.Next(0, 2);
					match.AwayGoalsCount = _random.Next(0, 2);

					match.StatusHistory.Add(new MatchStatusHistory { MatchStatus = MatchStatus.FirstHalf, ChangedAt = date });
				}
			}
			else
			{
				match.MatchStatus = MatchStatus.Scheduled;
				match.HomeGoalsCount = null;
				match.AwayGoalsCount = null;
			}

			return match;
		}

		private async Task GeneratePartialUpcomingSquadsAsync(Match match, DateTime now)
		{
			var homePlayers = await _context.Players
				.Where(p => p.ClubId == match.HomeClubId && p.DeletedAt == null)
				.ToListAsync();

			var awayPlayers = await _context.Players
				.Where(p => p.ClubId == match.AwayClubId && p.DeletedAt == null)
				.ToListAsync();

			var homeSquad = GenerateSquad(match, homePlayers, match.HomeClubId, SquadPlayerStatus.Accepted, now.AddHours(-6));
			var awaySquad = GenerateSquad(match, awayPlayers, match.AwayClubId, SquadPlayerStatus.InReview, now.AddHours(-2));

			var combined = homeSquad.Concat(awaySquad).ToList();
			if (combined.Any())
			{
				_context.SquadPlayers.AddRange(combined);
				await _context.SaveChangesAsync();
			}
		}

		private async Task GenerateTransferWindowsAsync(List<Club> clubs, DateTime now)
		{
			var players = await _context.Players
				.Where(p => p.DeletedAt == null && p.ClubId != null)
				.Take(200)
				.ToListAsync();

			if (clubs.Count < 4 || players.Count < 35) return;

			var closedWindow = new TransferWindow
			{
				Name = $"Літнє трансферне вікно {now.AddMonths(-6).Year}",
				Status = TransferWindowStatus.Closed,
				OpenedAt = now.AddMonths(-7),
				ClosedAt = now.AddMonths(-5)
			};

			var activeWindow = new TransferWindow
			{
				Name = $"Поточне трансферне вікно {now.Year}",
				Status = TransferWindowStatus.Open,
				OpenedAt = now.AddDays(-14),
				ClosedAt = null
			};

			_context.TransferWindows.AddRange(closedWindow, activeWindow);
			await _context.SaveChangesAsync();

			for (int i = 0; i < 15; i++)
			{
				var player = players[i];
				var sellerClub = clubs.FirstOrDefault(c => c.ClubId == player.ClubId) ?? clubs[0];
				var buyerClub = clubs.First(c => c.ClubId != sellerClub.ClubId);
				int startPrice = player.Cost ?? _random.Next(100000, 2000000);
				int finalPrice = startPrice + _random.Next(50000, 500000);
				var createdAt = closedWindow.OpenedAt.AddDays(_random.Next(1, 25));
				bool isCancelled = i >= 12;

				var auction = new TransferAuction
				{
					TransferWindowId = closedWindow.TransferWindowId,
					PlayerId = player.PlayerId,
					SellerClubId = sellerClub.ClubId,
					StartingPrice = startPrice,
					Status = isCancelled ? TransferAuctionStatus.Cancelled : TransferAuctionStatus.Completed,
					CreatedAt = createdAt
				};

				auction.StatusHistory.Add(new TransferAuctionStatusHistory
				{
					Status = TransferAuctionStatus.Active,
					ChangedAt = createdAt
				});

				if (isCancelled)
				{
					auction.StatusHistory.Add(new TransferAuctionStatusHistory
					{
						Status = TransferAuctionStatus.Cancelled,
						ChangedAt = createdAt.AddDays(3)
					});
				}
				else
				{
					auction.StatusHistory.Add(new TransferAuctionStatusHistory
					{
						Status = TransferAuctionStatus.PendingApproval,
						ChangedAt = createdAt.AddDays(4)
					});
					auction.StatusHistory.Add(new TransferAuctionStatusHistory
					{
						Status = TransferAuctionStatus.Approved,
						ChangedAt = createdAt.AddDays(5)
					});
					auction.StatusHistory.Add(new TransferAuctionStatusHistory
					{
						Status = TransferAuctionStatus.Completed,
						ChangedAt = createdAt.AddDays(6)
					});

					auction.TransferBids.Add(new TransferBid
					{
						BidderClubId = buyerClub.ClubId,
						Amount = finalPrice,
						CreatedAt = createdAt.AddDays(2)
					});

					auction.TransferHistory = new TransferHistory
					{
						PlayerId = player.PlayerId,
						FromClubId = sellerClub.ClubId,
						ToClubId = buyerClub.ClubId,
						TransferFee = finalPrice,
						ContractSignedAt = createdAt.AddDays(6)
					};
				}

				_context.TransferAuctions.Add(auction);
			}

			var ongoingStatuses = new[]
			{
				TransferAuctionStatus.Active,
				TransferAuctionStatus.Active,
				TransferAuctionStatus.Active,
				TransferAuctionStatus.Active,
				TransferAuctionStatus.Active,
				TransferAuctionStatus.PendingApproval,
				TransferAuctionStatus.PendingApproval,
				TransferAuctionStatus.PendingApproval,
				TransferAuctionStatus.Approved,
				TransferAuctionStatus.Approved,
				TransferAuctionStatus.Completed,
				TransferAuctionStatus.Completed,
				TransferAuctionStatus.Cancelled
			};

			for (int i = 0; i < ongoingStatuses.Length; i++)
			{
				var player = players[15 + i];
				var sellerClub = clubs.FirstOrDefault(c => c.ClubId == player.ClubId) ?? clubs[0];
				var status = ongoingStatuses[i];
				int startPrice = player.Cost ?? _random.Next(100000, 2000000);
				var createdAt = now.AddDays(-_random.Next(3, 12));

				var auction = new TransferAuction
				{
					TransferWindowId = activeWindow.TransferWindowId,
					PlayerId = player.PlayerId,
					SellerClubId = sellerClub.ClubId,
					StartingPrice = startPrice,
					Status = status,
					CreatedAt = createdAt
				};

				auction.StatusHistory.Add(new TransferAuctionStatusHistory
				{
					Status = TransferAuctionStatus.Active,
					ChangedAt = createdAt
				});

				Club? winningClub = null;
				int currentBid = startPrice;
				int bidsCount = status == TransferAuctionStatus.Cancelled ? 0 : _random.Next(1, 4);

				for (int b = 0; b < bidsCount; b++)
				{
					var bidder = clubs[_random.Next(clubs.Count)];
					if (bidder.ClubId == sellerClub.ClubId)
					{
						bidder = clubs.First(c => c.ClubId != sellerClub.ClubId);
					}

					currentBid += _random.Next(25000, 150000);
					winningClub = bidder;

					auction.TransferBids.Add(new TransferBid
					{
						BidderClubId = bidder.ClubId,
						Amount = currentBid,
						CreatedAt = createdAt.AddHours(6 * (b + 1))
					});
				}

				if (status == TransferAuctionStatus.PendingApproval ||
					status == TransferAuctionStatus.Approved ||
					status == TransferAuctionStatus.Completed)
				{
					auction.StatusHistory.Add(new TransferAuctionStatusHistory
					{
						Status = TransferAuctionStatus.PendingApproval,
						ChangedAt = createdAt.AddDays(1)
					});
				}

				if (status == TransferAuctionStatus.Approved || status == TransferAuctionStatus.Completed)
				{
					auction.StatusHistory.Add(new TransferAuctionStatusHistory
					{
						Status = TransferAuctionStatus.Approved,
						ChangedAt = createdAt.AddDays(2)
					});
				}

				if (status == TransferAuctionStatus.Completed && winningClub != null)
				{
					auction.StatusHistory.Add(new TransferAuctionStatusHistory
					{
						Status = TransferAuctionStatus.Completed,
						ChangedAt = createdAt.AddDays(3)
					});

					auction.TransferHistory = new TransferHistory
					{
						PlayerId = player.PlayerId,
						FromClubId = sellerClub.ClubId,
						ToClubId = winningClub.ClubId,
						TransferFee = currentBid,
						ContractSignedAt = createdAt.AddDays(3)
					};
				}
				else if (status == TransferAuctionStatus.Cancelled)
				{
					auction.StatusHistory.Add(new TransferAuctionStatusHistory
					{
						Status = TransferAuctionStatus.Cancelled,
						ChangedAt = createdAt.AddDays(1)
					});
				}

				_context.TransferAuctions.Add(auction);
			}

			await _context.SaveChangesAsync();
		}

		private async Task LoadJsonDataAsync(string jsonFilePath, HashSet<string> emailFilter, HashSet<(string Name, string Country, string City)> stadiumFilter)
		{
			if (!File.Exists(jsonFilePath)) throw new FileNotFoundException("Файл JSON не знайдено.");

			string jsonContent = await File.ReadAllTextAsync(jsonFilePath);
			var data = JObject.Parse(jsonContent);

			var accountDict = new Dictionary<int, Account>();
			var coachDict = new Dictionary<int, Coach>();
			var stadiumDict = new Dictionary<int, Stadium>();
			var clubDict = new Dictionary<int, Club>();

			foreach (var a in data["Accounts"] ?? new JArray())
			{
				int jsonId = (int)a["AccountId"]!;
				string email = a["Email"]!.ToString().Trim();

				if (emailFilter.Contains(email))
				{
					accountDict[jsonId] = await _context.Accounts.FirstAsync(acc => acc.Email.ToLower() == email.ToLower());
					continue;
				}

				var account = new Account
				{
					Email = email,
					Password = HashPassword(DEFAULT_PASSWORD),
					AccountType = AccountType.Coach
				};
				_context.Accounts.Add(account);
				accountDict[jsonId] = account;
				emailFilter.Add(email);
			}

			foreach (var c in data["Coaches"] ?? new JArray())
			{
				int jsonId = (int)c["CoachId"]!;
				int jsonAccId = (int)c["AccountId"]!;

				if (accountDict.ContainsKey(jsonAccId))
				{
					var coach = new Coach { Name = c["Name"]!.ToString(), Account = accountDict[jsonAccId] };
					_context.Coaches.Add(coach);
					coachDict[jsonId] = coach;
				}
			}

			foreach (var s in data["Stadiums"] ?? new JArray())
			{
				int jsonId = s["StadiumId"]?.Value<int>() ?? ((JArray)data["Stadiums"]!).IndexOf(s) + 1;
				string sName = s["Name"]!.ToString().Trim();
				string sCountry = s["Country"]!.ToString().Trim();
				string sCity = s["City"]!.ToString().Trim();

				var key = (sName.ToLower(), sCountry.ToLower(), sCity.ToLower());

				if (stadiumFilter.Contains(key))
				{
					var existing = await _context.Stadiums.FirstOrDefaultAsync(st =>
						st.Name.ToLower() == sName.ToLower() &&
						st.Country.ToLower() == sCountry.ToLower() &&
						st.City.ToLower() == sCity.ToLower());
					if (existing != null) stadiumDict[jsonId] = existing;
					continue;
				}

				var stadium = new Stadium { Name = sName, Country = sCountry, City = sCity, Capacity = (int)s["Capacity"]! };
				_context.Stadiums.Add(stadium);
				stadiumDict[jsonId] = stadium;
				stadiumFilter.Add(key);
			}

			await _context.SaveChangesAsync();

			foreach (var cl in data["Clubs"] ?? new JArray())
			{
				int jsonId = (int)cl["ClubId"]!;
				int jsonCoachId = (int)cl["CoachId"]!;
				int jsonStadiumId = (int)cl["StadiumId"]!;

				if (coachDict.ContainsKey(jsonCoachId) && stadiumDict.ContainsKey(jsonStadiumId))
				{
					var club = new Club
					{
						Name = cl["Name"]!.ToString(),
						Coach = coachDict[jsonCoachId],
						Stadium = stadiumDict[jsonStadiumId],
						LogoPhoto = cl["LogoPhoto"]?.ToString() ?? "default.png"
					};
					_context.Clubs.Add(club);
					clubDict[jsonId] = club;
				}
			}
			await _context.SaveChangesAsync();

			foreach (var p in data["Players"] ?? new JArray())
			{
				int jsonClubId = (int)p["ClubId"]!;
				if (clubDict.ContainsKey(jsonClubId))
				{
					var player = new Player
					{
						ShirtName = p["ShirtName"]!.ToString(),
						FullName = p["FullName"]!.ToString(),
						Country = p["Country"]!.ToString(),
						BirthDate = DateOnly.FromDateTime((DateTime)p["BirthDate"]!),
						Club = clubDict[jsonClubId],
						Position = (PlayerPosition)(int)p["Position"]!,
						Cost = (int?)p["Cost"],
						ContractEndDate = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(3))
					};
					_context.Players.Add(player);
				}
			}
			await _context.SaveChangesAsync();
		}

		private async Task GenerateMissingBaseEntitiesAsync(int target, HashSet<string> emailFilter, HashSet<(string Name, string Country, string City)> stadiumFilter)
		{
			await GenerateExtraAccountsAsync(AccountType.Admin, 10, emailFilter);
			await GenerateExtraAccountsAsync(AccountType.User, 30, emailFilter);

			int current = await _context.Clubs.CountAsync();
			for (int i = 0; i < (target - current); i++)
			{
				string email = $"coach_{Guid.NewGuid().ToString().Substring(0, 8)}@football.ua";
				var account = new Account { Email = email, Password = HashPassword(DEFAULT_PASSWORD), AccountType = AccountType.Coach };
				_context.Accounts.Add(account);

				var coach = new Coach { Name = $"{_firstNames[_random.Next(_firstNames.Length)]} {_lastNames[_random.Next(_lastNames.Length)]}", Account = account };
				_context.Coaches.Add(coach);

				string sCountry = CountryCities.Keys.ElementAt(_random.Next(CountryCities.Count));
				var citiesInCountry = CountryCities[sCountry];
				string sCity = citiesInCountry[_random.Next(citiesInCountry.Count)];
				string sName = $"{_stadiumNames[_random.Next(_stadiumNames.Length)]} {_random.Next(1, 9999)}";
				var sKey = (sName.ToLower(), sCountry.ToLower(), sCity.ToLower());

				if (stadiumFilter.Contains(sKey))
				{
					i--;
					continue;
				}

				var stadium = new Stadium
				{
					Name = sName,
					Country = sCountry,
					City = sCity,
					Capacity = _random.Next(5000, 70000)
				};
				_context.Stadiums.Add(stadium);
				stadiumFilter.Add(sKey);

				var club = new Club
				{
					Name = $"{_clubNames[_random.Next(_clubNames.Length)]} {sCity} {_random.Next(1, 1000)}",
					Coach = coach,
					Stadium = stadium,
					LogoPhoto = "default.png"
				};
				_context.Clubs.Add(club);
			}
			await _context.SaveChangesAsync();
		}

		private async Task GeneratePlayersForClubsAsync(List<Club> clubs)
		{
			foreach (var club in clubs)
			{
				int existingCount = await _context.Players.CountAsync(p => p.ClubId == club.ClubId);
				for (int i = existingCount; i < 22; i++)
				{
					_context.Players.Add(new Player
					{
						FullName = $"{_firstNames[_random.Next(_firstNames.Length)]} {_lastNames[_random.Next(_lastNames.Length)]}",
						ShirtName = _lastNames[_random.Next(_lastNames.Length)],
						Country = CountryCities.Keys.ElementAt(_random.Next(CountryCities.Keys.Count)),
						BirthDate = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-_random.Next(18, 35))),
						ClubId = club.ClubId,
						Position = (PlayerPosition)(i % 4),
						Cost = _random.Next(50000, 5000000),
						ContractEndDate = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(2))
					});
				}
			}
			await _context.SaveChangesAsync();
		}

		private async Task GenerateMatchDetailsAsync(Match match, DateTime now)
		{
			var homePlayers = await _context.Players
				.Where(p => p.ClubId == match.HomeClubId && p.DeletedAt == null)
				.ToListAsync();
			var awayPlayers = await _context.Players
				.Where(p => p.ClubId == match.AwayClubId && p.DeletedAt == null)
				.ToListAsync();

			var squadTime = match.PlannedDate.AddHours(-2);
			var homeSquad = GenerateSquad(match, homePlayers, match.HomeClubId, SquadPlayerStatus.Accepted, squadTime);
			var awaySquad = GenerateSquad(match, awayPlayers, match.AwayClubId, SquadPlayerStatus.Accepted, squadTime);

			var allSquadPlayers = homeSquad.Concat(awaySquad).ToList();

			if (allSquadPlayers.Any())
			{
				_context.SquadPlayers.AddRange(allSquadPlayers);
				await _context.SaveChangesAsync();
			}

			if (homeSquad.Any() && awaySquad.Any())
			{
				int maxMinute = match.MatchStatus switch
				{
					MatchStatus.Finished => 90,
					MatchStatus.FirstHalf => Math.Clamp((int)(now - match.PlannedDate).TotalMinutes, 1, 45),
					MatchStatus.HalfTime => 45,
					MatchStatus.SecondHalf => Math.Clamp((int)(now - match.PlannedDate).TotalMinutes - 15, 46, 90),
					_ => 1
				};

				await GenerateMatchEventsAsync(match, homeSquad, awaySquad, maxMinute);
				await _context.SaveChangesAsync();
			}
		}

		private async Task GenerateExtraAccountsAsync(AccountType type, int count, HashSet<string> emailFilter)
		{
			string typePrefix = type.ToString().ToLower();

			for (int i = 0; i < count; i++)
			{
				string email;
				do
				{
					string uniqueId = Guid.NewGuid().ToString("N").Substring(0, 6);
					email = $"{typePrefix}_{uniqueId}@goalasso.com";
				}
				while (emailFilter.Contains(email.ToLower()));

				_context.Accounts.Add(new Account
				{
					Email = email,
					Password = HashPassword(DEFAULT_PASSWORD),
					AccountType = type
				});
				emailFilter.Add(email.ToLower());
			}

			await _context.SaveChangesAsync();
		}

		private List<SquadPlayer> GenerateSquad(Match match, List<Player> players, int clubId, SquadPlayerStatus status, DateTime changedAt)
		{
			var squad = new List<SquadPlayer>();
			if (players.Count < 15) return squad;

			var gks = players.Where(p => p.Position == PlayerPosition.Goalkeeper).ToList();
			var fieldPlayers = players.Where(p => p.Position != PlayerPosition.Goalkeeper).OrderBy(x => _random.Next()).ToList();

			if (!gks.Any()) return squad;

			var usedNumbers = new HashSet<short>();
			short GetNum()
			{
				short n;
				do { n = (short)_random.Next(1, 99); } while (usedNumbers.Contains(n));
				usedNumbers.Add(n);
				return n;
			}

			squad.Add(CreateSquadPlayer(match, clubId, gks[0], MatchPlayerType.Starting, MatchPosition.GK, true, GetNum(), status, changedAt));
			for (int i = 0; i < 10; i++)
				squad.Add(CreateSquadPlayer(match, clubId, fieldPlayers[i], MatchPlayerType.Starting, MatchPosition.CM, false, GetNum(), status, changedAt));

			if (gks.Count > 1)
				squad.Add(CreateSquadPlayer(match, clubId, gks[1], MatchPlayerType.Substitute, MatchPosition.GK, false, GetNum(), status, changedAt));
			for (int i = 10; i < Math.Min(15, fieldPlayers.Count); i++)
				squad.Add(CreateSquadPlayer(match, clubId, fieldPlayers[i], MatchPlayerType.Substitute, MatchPosition.CM, false, GetNum(), status, changedAt));

			return squad;
		}

		private SquadPlayer CreateSquadPlayer(Match match, int clubId, Player player, MatchPlayerType type, MatchPosition pos, bool isCaptain, short shirtNum, SquadPlayerStatus status, DateTime changedAt)
		{
			var sp = new SquadPlayer
			{
				PlayerId = player.PlayerId,
				MatchId = match.MatchId,
				ClubId = clubId,
				ShirtNumber = shirtNum,
				MatchPlayerType = type,
				MatchPosition = pos,
				IsCaptain = isCaptain,
				PlayerStatus = status
			};

			sp.StatusHistory.Add(new SquadPlayerStatusHistory
			{
				SquadPlayerStatus = SquadPlayerStatus.InReview,
				ChangedAt = changedAt.AddHours(-1)
			});

			if (status != SquadPlayerStatus.InReview)
			{
				sp.StatusHistory.Add(new SquadPlayerStatusHistory
				{
					SquadPlayerStatus = status,
					ChangedAt = changedAt
				});
			}

			return sp;
		}

		private async Task GenerateMatchEventsAsync(Match match, List<SquadPlayer> homeSquad, List<SquadPlayer> awaySquad, int maxMinute)
		{
			if (match.HomeGoalsCount > 0) await GenerateGoalsAsync(homeSquad, awaySquad, match.HomeGoalsCount.Value, maxMinute);
			if (match.AwayGoalsCount > 0) await GenerateGoalsAsync(awaySquad, homeSquad, match.AwayGoalsCount.Value, maxMinute);

			if (maxMinute >= 46)
			{
				await GenerateSubstitutionsAsync(homeSquad, maxMinute);
				await GenerateSubstitutionsAsync(awaySquad, maxMinute);
			}

			await GenerateCardsAsync(homeSquad.Concat(awaySquad).ToList(), maxMinute);
		}

		private async Task GenerateGoalsAsync(List<SquadPlayer> scoringTeam, List<SquadPlayer> concedingTeam, int count, int maxMinute)
		{
			var potentialScorers = scoringTeam.Where(s => s.MatchPosition != MatchPosition.GK).ToList();
			if (!potentialScorers.Any()) return;

			for (int i = 0; i < count; i++)
			{
				var scorer = potentialScorers[_random.Next(potentialScorers.Count)];
				GoalType gType = _random.Next(0, 10) > 8 ? GoalType.Penalty : GoalType.Normal;

				if (_random.Next(0, 100) > 95 && concedingTeam.Any())
				{
					gType = GoalType.OwnGoal;
					scorer = concedingTeam[_random.Next(concedingTeam.Count)];
				}

				SquadPlayer? assister = null;
				if (gType == GoalType.Normal)
				{
					var potentialAssisters = potentialScorers.Where(s => s.SquadPlayerId != scorer.SquadPlayerId).ToList();
					if (potentialAssisters.Any()) assister = potentialAssisters[_random.Next(potentialAssisters.Count)];
				}

				_context.Goals.Add(new Goal
				{
					ScorerSquadPlayerId = scorer.SquadPlayerId,
					AssisterSquadPlayerId = assister?.SquadPlayerId,
					GoalType = gType,
					Minute = (short)_random.Next(1, Math.Max(2, maxMinute + 1)),
					AddedMinute = null
				});
			}
			await Task.CompletedTask;
		}

		private async Task GenerateSubstitutionsAsync(List<SquadPlayer> squad, int maxMinute)
		{
			var starters = squad.Where(s => s.MatchPlayerType == MatchPlayerType.Starting).ToList();
			var subs = squad.Where(s => s.MatchPlayerType == MatchPlayerType.Substitute).ToList();

			int subLimit = Math.Min(_random.Next(1, 4), Math.Min(starters.Count, subs.Count));

			for (int i = 0; i < subLimit; i++)
			{
				_context.Substitutions.Add(new Substitution
				{
					SubbedOnSquadPlayerId = subs[i].SquadPlayerId,
					SubbedOffSquadPlayerId = starters[i].SquadPlayerId,
					Minute = (short)_random.Next(46, Math.Max(47, maxMinute + 1)),
					AddedMinute = null
				});
			}
			await Task.CompletedTask;
		}

		private async Task GenerateCardsAsync(List<SquadPlayer> allPlayers, int maxMinute)
		{
			int cardsCount = _random.Next(1, 5);
			var cardedPlayers = new HashSet<int>();

			for (int i = 0; i < cardsCount; i++)
			{
				var player = allPlayers[_random.Next(allPlayers.Count)];
				if (cardedPlayers.Contains(player.SquadPlayerId)) continue;

				_context.Cards.Add(new Card
				{
					ReceiverSquadPlayerId = player.SquadPlayerId,
					CardType = CardType.Yellow,
					Minute = (short)_random.Next(1, Math.Max(2, maxMinute + 1)),
					AddedMinute = null,
					Reason = "Грубий фол"
				});
				cardedPlayers.Add(player.SquadPlayerId);
			}
			await Task.CompletedTask;
		}
	}
}