using ADO.Models;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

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

		// Пули даних українською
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

        // --- ПІВДЕННА АМЕРИКА ---
        { "Бразилія", new List<string> { "Бразиліа", "Ріо-де-Жанейро", "Сан-Паулу", "Салвадор", "Форталеза", "Белу-Оризонті", "Куритиба", "Манаус", "Порту-Алегрі", "Ресіфі" } },
		{ "Аргентина", new List<string> { "Буенос-Айрес", "Кордова", "Росаріо", "Мендоса", "Ла-Плата", "Сальта", "Санта-Фе", "Сан-Хуан", "Мар-дель-Плата", "Неукен" } },
		{ "Уругвай", new List<string> { "Монтевідео", "Сальто", "Сьюдад-де-ла-Коста", "Пайсанду", "Лас-П'єдрас", "Ривера", "Мальдонадо", "Такуарембо", "Мело", "Артігас" } },
		{ "Колумбія", new List<string> { "Богота", "Медельїн", "Калі", "Барранкілья", "Картахена", "Кукута", "Букараманга", "Ібаге", "Перейра", "Санта-Марта" } },
		{ "Чилі", new List<string> { "Сантьяго", "Вальпараїсо", "Консепсьйон", "Ла-Серена", "Антофагаста", "Тімуко", "Ікіке", "Ранкагуа", "Пуерто-Монтт", "Талька" } },

        // --- ПІВНІЧНА АМЕРИКА ---
        { "США", new List<string> { "Вашингтон", "Нью-Йорк", "Лос-Анджелес", "Чикаго", "Х'юстон", "Маямі", "Філадельфія", "Фінікс", "Атланта", "Бостон" } },
		{ "Мексика", new List<string> { "Мехіко", "Гвадалахара", "Монтеррей", "Пуебла", "Тіхуана", "Леон", "Сьюдад-Хуарес", "Сапопан", "Меріда", "Сан-Луїс-Потосі" } },
		{ "Канада", new List<string> { "Оттава", "Торонто", "Монреаль", "Ванкувер", "Калгарі", "Едмонтон", "Вінніпег", "Квебек", "Гамільтон", "Лондон" } },

        // --- АФРИКА ---
        { "Марокко", new List<string> { "Рабат", "Касабланка", "Марракеш", "Фес", "Танжер", "Агадір", "Мекнес", "Уджда", "Кенітра", "Тетуан" } },
		{ "Єгипет", new List<string> { "Каїр", "Александрія", "Гіза", "Шубра-ель-Хейма", "Порт-Саїд", "Суец", "Луксор", "Мансура", "Танта", "Асьют" } },
		{ "Нігерія", new List<string> { "Абуджа", "Лагос", "Кано", "Ібадан", "Бенін-Сіті", "Порт-Харкорт", "Кадуна", "Оніча", "Майдугурі", "Ілорін" } },
		{ "Сенегал", new List<string> { "Дакар", "Туба", "Тієс", "Каолак", "Мбур", "Рюфіск", "Сен-Луї", "Зігіншор", "Діурбель", "Луга" } },
		{ "ПАР", new List<string> { "Преторія", "Йоганнесбург", "Кейптаун", "Дурбан", "Гебеха", "Блумфонтейн", "Іст-Лондон", "Полокване", "Нельспрюйт", "Кімберлі" } },

        // --- АЗІЯ ---
        { "Японія", new List<string> { "Токіо", "Йокогама", "Осака", "Нагоя", "Саппоро", "Фукуока", "Кобе", "Кіото", "Сайтама", "Хіросіма" } },
		{ "Південна Корея", new List<string> { "Сеул", "Пусан", "Інчхон", "Тегу", "Теджон", "Кванджу", "Ульсан", "Сувон", "Чханвон", "Чонджу" } },
		{ "Саудівська Аравія", new List<string> { "Ер-Ріяд", "Джидда", "Мекка", "Медина", "Даммам", "Ель-Хуфуф", "Таїф", "Табук", "Бурайда", "Хаміс-Мушайт" } },
		{ "Катар", new List<string> { "Доха", "Ер-Раян", "Ель-Вакра", "Ель-Хаур", "Ед-Даїян", "Умм-Салаль", "Еш-Шамаль", "Духан", "Месаїд", "Лусаїл" } },
		{ "Австралія", new List<string> { "Канберра", "Сідней", "Мельбурн", "Брисбен", "Перт", "Аделаїда", "Голд-Кост", "Ньюкасл", "Гобарт", "Дарвін" } },
		{ "Китай", new List<string> { "Пекін", "Шанхай", "Гуанчжоу", "Шеньчжень", "Ченду", "Ухань", "Тяньцзінь", "Чунцин", "Нанкін", "Сіань" } },

        // --- ІНШІ ---
        { "Словаччина", new List<string> { "Братислава", "Кошиці", "Пряшів", "Жиліна", "Нітра", "Банська Бистриця", "Трнава", "Мартін", "Тренчин", "Попрад" } },
		{ "Грузія", new List<string> { "Тбілісі", "Батумі", "Кутаїсі", "Руставі", "Горі", "Зугдіді", "Поті", "Хашурі", "Самтредіа", "Сенакі" } },
		{ "Казахстан", new List<string> { "Астана", "Алмати", "Шимкент", "Караганда", "Актобе", "Тараз", "Павлодар", "Усть-Каменогорськ", "Семей", "Атирау" } },
		{ "Мексика ", new List<string> { "Мехіко", "Екатепек", "Гвадалахара", "Пуебла", "Сьюдад-Хуарес", "Тіхуана", "Леон", "Запопан", "Монтеррей", "Несауалькойотль" } },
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
			await File.WriteAllTextAsync(_logFilePath, "--- Початок транзакційної генерації ---\n");

			// Використання однієї великої транзакції
			using var transaction = await _context.Database.BeginTransactionAsync();
			try
			{
				// Кеш для перевірки унікальності (завантажуємо існуючі дані з БД)
				// У методі GenerateDataAsync
				var existingStadiums = new HashSet<(string Name, string Country, string City)>(
					(await _context.Stadiums.Select(s => new { s.Name, s.Country, s.City }).ToListAsync())
					.Select(x => (x.Name.Trim().ToLower(), x.Country.Trim().ToLower(), x.City.Trim().ToLower()))
				);

				var existingEmails = new HashSet<string>(
					await _context.Accounts.Select(a => a.Email).ToListAsync(),
					StringComparer.OrdinalIgnoreCase // Для Email це також критично
				);

				// 1. Завантаження JSON (динамічні зв'язки)
				await LoadJsonDataAsync(jsonFilePath, existingEmails, existingStadiums);

				// 2. Догенерація сутностей до 1000
				await GenerateMissingBaseEntitiesAsync(1000, existingEmails, existingStadiums);

				// 3. Генерація гравців, ліг та матчів
				var clubs = await _context.Clubs.ToListAsync();
				await GeneratePlayersForClubsAsync(clubs);

				var leagues = await GenerateLeaguesAsync(5);
				int clubsPerLeague = 10;

				for (int i = 0; i < leagues.Count; i++)
				{
					// Беремо 20 клубів для цієї ліги
					var leagueClubs = clubs.Skip(i * clubsPerLeague).Take(clubsPerLeague).ToList();

					if (leagueClubs.Count >= 2)
					{
						// 1. Спочатку реєструємо всіх у Standings (важливо для вашого тригера!)
						foreach (var club in leagueClubs)
						{
							_context.Standings.Add(new Standing
							{
								LeagueId = leagues[i].LeagueId,
								ClubId = club.ClubId
							});
						}
						await _context.SaveChangesAsync();

						// 2. Тепер генеруємо ПОВНИЙ чемпіонат (кожен з кожним)
						await GenerateFullSeasonAsync(leagues[i], leagueClubs);
					}
				}

				var matchesToProcess = await _context.Matches
					.Where(m => m.MatchStatus != MatchStatus.Scheduled)
					.ToListAsync();
				foreach (var match in matchesToProcess) await GenerateMatchDetailsAsync(match);

				await _context.SaveChangesAsync();
				await transaction.CommitAsync();
				await File.AppendAllTextAsync(_logFilePath, "--- Генерація успішно завершена ---\n");
			}
			catch (Exception ex)
			{
				await transaction.RollbackAsync();
				await File.AppendAllTextAsync(_logFilePath, $"!!! КРИТИЧНА ПОМИЛКА: {ex.Message}. Транзакцію відкочено.\n");
				throw; // Зупиняємо процес
			}
		}

		private async Task GenerateFullSeasonAsync(League league, List<Club> clubs)
		{
			// 1. Отримуємо існуючі матчі для перевірки конфліктів
			var existingMatches = await _context.Matches
				.Select(m => new MatchConflictInfo
				{
					HomeClubId = m.HomeClubId,
					AwayClubId = m.AwayClubId,
					StadiumId = m.StadiumId,
					StartDate = m.StartDate
				}).ToListAsync();

			var proposedMatches = new List<ProposedMatchDTO>();
			int numClubs = clubs.Count;
			int matchesInLeagueCount = 0; // Лічильник для динамічного розрахунку Round

			// Щоб матчі йшли турами (1 тур: всі команди по 1 матчу), 
			// краще використовувати алгоритм "Колової системи", але якщо залишати ваші цикли,
			// то треба хоча б правильно передавати лічильник:

			for (int i = 0; i < numClubs; i++)
			{
				for (int j = 0; j < numClubs; j++)
				{
					if (i == j) continue;

					var home = clubs[i];
					var away = clubs[j];

					// Конвертація DateOnly в DateTime для FindValidDate
					DateTime searchStart = league.DateStart.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
					DateTime searchEnd = league.DateEnd.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);

					DateTime matchDate = FindValidDate(searchStart, searchEnd,
													 home.ClubId, away.ClubId,
													 home.StadiumId, existingMatches, proposedMatches);


					if (matchDate != DateTime.MinValue)
					{
						// ВИКЛИК з передачею лічильника матчів та кількості клубів
						var match = CreateMatchObject(league, home, away, matchDate, matchesInLeagueCount, numClubs);

						_context.Matches.Add(match);
						matchesInLeagueCount++; // Збільшуємо лічильник після кожного матчу

						proposedMatches.Add(new ProposedMatchDTO
						{
							MatchDate = matchDate,
							HomeClubId = home.ClubId,
							AwayClubId = away.ClubId,
							StadiumId = home.StadiumId
						});
					}
					else
					{
						Console.WriteLine($"Неможливо знайти дату для матчу {home.Name} - {away.Name}. Пропуск.");
						continue;
					}
				}

				// Зберігаємо після кожного циклу одного клубу (кожні 19-38 матчів)
				await _context.SaveChangesAsync();
			}
		}

		private DateTime FindValidDate(DateTime startSearchDate, DateTime maxEndDate, int homeId, int awayId, int stadiumId, dynamic existingMatches, List<ProposedMatchDTO> proposed)
		{
			// Працюємо з Date, але пам'ятаємо про UTC Kind
			DateTime testDate = startSearchDate.Date;

			while (testDate <= maxEndDate.Date)
			{
				bool isValid = true;

				// 1. Ліміт 5 матчів
				int matchesOnThisDay = proposed.Count(p => p.MatchDate.Date == testDate);
				if (matchesOnThisDay >= 5)
				{
					testDate = testDate.AddDays(1);
					continue;
				}

				// Локальна функція для перевірки конфліктів
				bool HasConflict(DateTime otherMatchDate, int? hId, int? aId, int? sId)
				{
					int daysDiff = Math.Abs((otherMatchDate.Date - testDate).Days);

					// Умова <= 2 (мінімум 2 повних дні відпочинку, гра на 4-й день)
					bool teamConflict = (hId == homeId || aId == homeId || hId == awayId || aId == awayId) && daysDiff <= 2;
					// Умова <= 1 для стадіону
					bool stadiumConflict = sId == stadiumId && daysDiff <= 1;

					return teamConflict || stadiumConflict;
				}

				// 2. Перевірка з існуючими матчами в БД
				foreach (var em in existingMatches)
				{
					if (HasConflict(em.StartDate, em.HomeClubId, em.AwayClubId, em.StadiumId))
					{
						isValid = false;
						break;
					}
				}

				// 3. Перевірка з уже запланованими в цьому циклі
				if (isValid)
				{
					foreach (var pm in proposed)
					{
						if (HasConflict(pm.MatchDate, pm.HomeClubId, pm.AwayClubId, pm.StadiumId))
						{
							isValid = false;
							break;
						}
					}
				}

				if (isValid)
				{
					int hour = 12 + (matchesOnThisDay * 2);
					// Створюємо дату і ОБОВ'ЯЗКОВО позначаємо її як Utc
					DateTime result = new DateTime(testDate.Year, testDate.Month, testDate.Day, hour, 0, 0);
					return DateTime.SpecifyKind(result, DateTimeKind.Utc);
				}

				testDate = testDate.AddDays(1);
			}
			return DateTime.MinValue;
		}

		private Match CreateMatchObject(League league, Club home, Club away, DateTime date, int matchesInLeagueCount, int clubsInLeagueCount)
		{
			var now = DateTime.UtcNow;

			// Розрахунок туру: 
			// Якщо у нас 20 команд, то в одному турі 10 матчів.
			// 1-й по 10-й матчі -> 1 тур, 11-й по 20-й -> 2 тур і т.д.
			int matchesPerRound = clubsInLeagueCount / 2;
			short currentRound = (short)((matchesInLeagueCount / matchesPerRound) + 1);

			var match = new Match
			{
				LeagueId = league.LeagueId,
				HomeClubId = home.ClubId,
				HomeCoachId = home.CoachId,
				AwayClubId = away.ClubId,
				AwayCoachId = away.CoachId,
				StadiumId = home.StadiumId,
				StartDate = date,
				Round = currentRound,
				RefereeFullName = $"{_firstNames[_random.Next(_firstNames.Length)]} {_lastNames[_random.Next(_lastNames.Length)]}",
				MatchType = ADO.Models.MatchType.Table,
			};

			if (date < now)
			{
				double minutesPassed = (now - date).TotalMinutes;

				if (minutesPassed > 90) // Завершений (90 хв + перерва + доданий час)
				{
					match.MatchStatus = MatchStatus.Finished;
					match.HomeGoalsCount = (short)_random.Next(0, 6);
					match.AwayGoalsCount = (short)_random.Next(0, 6);
					// Для завершених матчів зазвичай ставлять фінальний тайм (2 або null залежно від логіки)
					match.TimeNumber = null;
					match.BreakStart = null;
				}
				else if (minutesPassed > 45) // Перерва або другий тайм
				{
					match.MatchStatus = MatchStatus.Live;
					match.HomeGoalsCount = (short)_random.Next(0, 4);
					match.AwayGoalsCount = (short)_random.Next(0, 4);
					match.TimeNumber = 1;
					match.BreakStart = date.AddMinutes(45);
				}
				else // Перший тайм
				{
					match.MatchStatus = MatchStatus.Live;
					match.HomeGoalsCount = (short)_random.Next(0, 2);
					match.AwayGoalsCount = (short)_random.Next(0, 2);
					match.TimeNumber = null;
					match.BreakStart = null;
				}
			}
			else // Майбутній матч
			{
				match.MatchStatus = MatchStatus.Scheduled;
				match.HomeGoalsCount = null;
				match.AwayGoalsCount = null;
				match.TimeNumber = null;
				match.BreakStart = null;
			}

			return match;
		}

		private async Task LoadJsonDataAsync(string jsonFilePath, HashSet<string> emailFilter, HashSet<(string Name, string Country, string City)> stadiumFilter)
		{
			if (!File.Exists(jsonFilePath)) throw new FileNotFoundException("Файл JSON не знайдено.");

			string jsonContent = await File.ReadAllTextAsync(jsonFilePath);
			var data = JObject.Parse(jsonContent);

			// Словники для мапінгу JSON-ID -> Об'єкт у пам'яті
			var accountDict = new Dictionary<int, Account>();
			var coachDict = new Dictionary<int, Coach>();
			var stadiumDict = new Dictionary<int, Stadium>();
			var clubDict = new Dictionary<int, Club>();

			// 1. Акаунти
			foreach (var a in data["Accounts"] ?? new JArray())
			{
				int jsonId = (int)a["AccountId"];
				string email = a["Email"].ToString().Trim();

				if (emailFilter.Contains(email))
				{
					accountDict[jsonId] = await _context.Accounts.FirstAsync(acc => acc.Email.ToLower() == email.ToLower());
					continue;
				}

				// Всі акаунти з JSON для тренерів отримують тип Coach
				var account = new Account
				{
					Email = email,
					Password = HashPassword(DEFAULT_PASSWORD),
					AccountType = AccountType.Coach // Чітко вказуємо тип
				};
				_context.Accounts.Add(account);
				accountDict[jsonId] = account;
				emailFilter.Add(email);
			}

			// 2. Тренери
			foreach (var c in data["Coaches"] ?? new JArray())
			{
				int jsonId = (int)c["CoachId"];
				int jsonAccId = (int)c["AccountId"];

				if (accountDict.ContainsKey(jsonAccId))
				{
					var coach = new Coach { Name = c["Name"].ToString(), Account = accountDict[jsonAccId] };
					_context.Coaches.Add(coach);
					coachDict[jsonId] = coach;
				}
			}

			foreach (var s in data["Stadiums"] ?? new JArray())
			{
				// Використовуємо індекс масиву як тимчасовий ID, якщо StadiumId відсутній у JSON
				int jsonId = s["StadiumId"]?.Value<int>() ?? (data["Stadiums"] as JArray).IndexOf(s) + 1;

				string sName = s["Name"].ToString().Trim();
				string sCountry = s["Country"].ToString().Trim();
				string sCity = s["City"].ToString().Trim();

				// Ключ має збігатися з індексом у БД (3 поля)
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

				var stadium = new Stadium { Name = sName, Country = sCountry, City = sCity, Capacity = (int)s["Capacity"] };
				_context.Stadiums.Add(stadium);
				stadiumDict[jsonId] = stadium;
				stadiumFilter.Add(key);
			}

			// Зберігаємо, щоб об'єкти отримали системні ID перед зв'язком з клубами
			await _context.SaveChangesAsync();

			// 4. Клуби
			foreach (var cl in data["Clubs"] ?? new JArray())
			{
				int jsonId = (int)cl["ClubId"];
				int jsonCoachId = (int)cl["CoachId"];
				int jsonStadiumId = (int)cl["StadiumId"];

				if (coachDict.ContainsKey(jsonCoachId) && stadiumDict.ContainsKey(jsonStadiumId))
				{
					var club = new Club
					{
						Name = cl["Name"].ToString(),
						Coach = coachDict[jsonCoachId],
						Stadium = stadiumDict[jsonStadiumId],
						LogoPhoto = cl["LogoPhoto"]?.ToString() ?? "default.png"
					};
					_context.Clubs.Add(club);
					clubDict[jsonId] = club;
				}
			}
			await _context.SaveChangesAsync();

			// 5. Гравці (оновлено з урахуванням можливих обмежень)
			foreach (var p in data["Players"] ?? new JArray())
			{
				int jsonClubId = (int)p["ClubId"];
				if (clubDict.ContainsKey(jsonClubId))
				{
					var player = new Player
					{
						ShirtName = p["ShirtName"].ToString(),
						FullName = p["FullName"].ToString(),
						Country = p["Country"].ToString(),
						BirthDate = DateOnly.FromDateTime((DateTime)p["BirthDate"]),
						Club = clubDict[jsonClubId],
						Position = (PlayerPosition)(int)p["Position"],
						Cost = (int?)p["Cost"],

						// ДОДАЙТЕ ЦЕ: встановлюємо дату контракту, щоб не було 0001-01-01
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
			await GenerateExtraAccountsAsync(AccountType.User, 20, emailFilter);

			int current = await _context.Clubs.CountAsync();
			for (int i = 0; i < (target - current); i++)
			{
				// 1. Створення акаунту
				string email = $"coach_{Guid.NewGuid().ToString().Substring(0, 8)}@football.ua";
				var account = new Account { Email = email, Password = HashPassword(DEFAULT_PASSWORD), AccountType = AccountType.Coach };
				_context.Accounts.Add(account);

				// 2. Створення тренера
				var coach = new Coach { Name = $"{_firstNames[_random.Next(_firstNames.Length)]} {_lastNames[_random.Next(_lastNames.Length)]}", Account = account };
				_context.Coaches.Add(coach);

				// 3. Генерація стадіону з урахуванням словника міст
				// Вибираємо випадкову країну зі словника
				string sCountry = CountryCities.Keys.ElementAt(_random.Next(CountryCities.Count));

				// Отримуємо список міст для цієї країни
				var citiesInCountry = CountryCities[sCountry];
				string sCity = citiesInCountry[_random.Next(citiesInCountry.Count)];

				string sName = $"{_stadiumNames[_random.Next(_stadiumNames.Length)]} {_random.Next(1, 9999)}";
				var sKey = (sName.ToLower(), sCountry.ToLower(), sCity.ToLower());

				// Перевірка на унікальність (назва + країна + місто)
				if (stadiumFilter.Contains(sKey))
				{
					i--; // Повторити ітерацію, якщо такий стадіон вже є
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

				// 4. Створення клубу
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

		// Методи GeneratePlayersForClubsAsync, GenerateLeaguesAsync, GenerateMatchesForLeagueAsync, GenerateMatchDetailsAsync 
		// залишаються аналогічними вашій структурі, але з викликом SaveChangesAsync лише в кінці логічних блоків.
		// Нижче наведено скорочений приклад допоміжного методу вставки для безпеки транзакції:

		private async Task GeneratePlayersForClubsAsync(List<Club> clubs)
		{
			foreach (var club in clubs)
			{
				for (int i = 0; i < 25; i++)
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

		private async Task<List<League>> GenerateLeaguesAsync(int count)
		{
			var list = new List<League>();
			for (int i = 0; i < count; i++)
			{
				// 1. Рандомізуємо рік початку (наприклад, від 2023 до 2026)
				int startYear = _random.Next(2025, 2027);

				// 2. Рандомізуємо місяць початку (більшість ліг стартують у серпні-вересні, але додамо варіанти)
				// Випадково вибираємо між липнем (7), серпнем (8) та вереснем (9)
				int startMonth = _random.Next(7, 10);
				var dateStart = new DateOnly(startYear, startMonth, 1);

				// 3. Кінець сезону зазвичай через 9-10 місяців
				var dateEnd = dateStart.AddMonths(9).AddDays(29); // Приблизно травень-червень наступного року

				// 4. Формуємо назву сезону для імені
				string seasonTitle = $"{startYear}/{dateEnd.Year}";
				string country = CountryCities.Keys.ElementAt(_random.Next(CountryCities.Keys.Count));

				var l = new League
				{
					Name = $"{country} Ліга {seasonTitle}",
					DateStart = dateStart,
					DateEnd = dateEnd,
					LeagueType = LeagueType.Table
				};

				_context.Leagues.Add(l);
				list.Add(l);
			}

			await _context.SaveChangesAsync();
			return list;
		}

		private async Task GenerateMatchesForLeagueAsync(League league, List<Club> clubs)
		{
			var now = DateTime.UtcNow;
			// Генеруємо дату: 2 дні тому, сьогодні або через 2 дні
			var matchDate = now.AddDays(_random.Next(-2, 3));

			var match = new Match
			{
				LeagueId = league.LeagueId,
				HomeClubId = clubs[0].ClubId,
				HomeCoachId = clubs[0].CoachId,
				AwayClubId = clubs[1].ClubId,
				AwayCoachId = clubs[1].CoachId,
				StadiumId = clubs[0].StadiumId,
				Round = 1,
				RefereeFullName = $"{_firstNames[_random.Next(_firstNames.Length)]} {_lastNames[_random.Next(_lastNames.Length)]}",
				MatchType = ADO.Models.MatchType.Table, // Або відповідний enum
				StartDate = DateTime.SpecifyKind(matchDate, DateTimeKind.Utc)
			};

			// 1. ЗАПЛАНОВАНИЙ (Майбутнє)
			if (matchDate > now)
			{
				match.MatchStatus = MatchStatus.Scheduled;
				match.HomeGoalsCount = null;
				match.AwayGoalsCount = null;
				match.TimeNumber = null;
				match.BreakStart = null;
			}
			// 2. ТРИВАЄ (Теперішнє)
			else if (matchDate <= now && matchDate > now.AddMinutes(-105)) // 90 хв + перерва
			{
				match.MatchStatus = MatchStatus.Live;
				match.HomeGoalsCount = (short)_random.Next(0, 3);
				match.AwayGoalsCount = (short)_random.Next(0, 2);

				var minutesPassed = (now - matchDate).TotalMinutes;

				if (minutesPassed > 45)
				{
					// Перерва почалася рівно через 45 хвилин після старту
					match.BreakStart = match.StartDate.AddMinutes(45);
					match.TimeNumber = 1; // Завершено 1-й тайм
				}
				else
				{
					match.BreakStart = null;
					match.TimeNumber = null;
				}
			}
			// 3. ЗАВЕРШЕНИЙ (Минуле)
			else
			{
				match.MatchStatus = MatchStatus.Finished;
				match.HomeGoalsCount = (short)_random.Next(0, 5);
				match.AwayGoalsCount = (short)_random.Next(0, 5);
				match.TimeNumber = 2; // Завершено обидва тайми
				match.BreakStart = match.StartDate.AddMinutes(45);
			}

			_context.Matches.Add(match);
			await _context.SaveChangesAsync();
		}

		private async Task GenerateMatchDetailsAsync(Match match)
		{
			// Отримуємо гравців обох клубів (додано перевірку на null для безпеки)
			var homePlayers = await _context.Players
				.Where(p => p.ClubId == match.HomeClubId && p.DeletedAt == null)
				.ToListAsync();
			var awayPlayers = await _context.Players
				.Where(p => p.ClubId == match.AwayClubId && p.DeletedAt == null)
				.ToListAsync();

			// Генеруємо об'єкти складів. Використовуємо .Value або 0, щоб уникнути Value cannot be null
			var homeSquad = GenerateSquad(match, homePlayers, match.HomeClubId ?? 0);
			var awaySquad = GenerateSquad(match, awayPlayers, match.AwayClubId ?? 0);

			var allSquadPlayers = homeSquad.Concat(awaySquad).ToList();

			if (allSquadPlayers.Any())
			{
				// Додаємо всіх гравців у трекер
				_context.SquadPlayers.AddRange(allSquadPlayers);

				// КРИТИЧНО: Зберігаємо зміни ТУТ, щоб база даних згенерувала SquadPlayerId.
				// Без цього при генерації голів/карток ви отримаєте помилку зовнішнього ключа або null.
				await _context.SaveChangesAsync();
			}

			// Тепер, коли у SquadPlayers вже є ID, генеруємо події (голи, заміни, картки)
			if (homeSquad.Any() && awaySquad.Any())
			{
				await GenerateMatchEventsAsync(match, homeSquad, awaySquad);

				// Остаточне збереження всіх подій матчу
				await _context.SaveChangesAsync();
			}
		}

		private async Task GenerateExtraAccountsAsync(AccountType type, int count, HashSet<string> emailFilter)
		{
			// Отримуємо назву типу для формування префікса email (напр. "admin", "user")
			string typePrefix = type.ToString().ToLower();

			for (int i = 0; i < count; i++)
			{
				string email;
				// Цикл для гарантування унікальності email в межах поточної генерації
				do
				{
					// Генеруємо унікальний email за допомогою Guid, щоб уникнути конфліктів при повторних запусках
					string uniqueId = Guid.NewGuid().ToString("N").Substring(0, 6);
					email = $"{typePrefix}_{uniqueId}@goalasso.com";
				}
				while (emailFilter.Contains(email.ToLower()));

				var account = new Account
				{
					Email = email,
					// Використовуємо ваш метод хешування та дефолтний пароль
					Password = HashPassword(DEFAULT_PASSWORD),
					AccountType = type
				};

				_context.Accounts.Add(account);

				// Додаємо в фільтр, щоб не згенерувати такий же email в цьому ж запуску
				emailFilter.Add(email.ToLower());
			}

			// Зберігаємо зміни в базу
			await _context.SaveChangesAsync();

			// Логування для відстеження (опціонально)
			Console.WriteLine($"[Generator] Сгенеровано {count} додаткових акаунтів типу {type}");
		}

		private List<SquadPlayer> GenerateSquad(Match match, List<Player> players, int clubId)
		{
			var squad = new List<SquadPlayer>();
			if (players.Count < 15) return squad;

			var gks = players.Where(p => p.Position == PlayerPosition.Goalkeeper).ToList();
			var fieldPlayers = players.Where(p => p.Position != PlayerPosition.Goalkeeper).OrderBy(x => _random.Next()).ToList();

			if (!gks.Any()) return squad;

			var usedNumbers = new HashSet<short>();
			short GetNum() { short n; do { n = (short)_random.Next(1, 99); } while (usedNumbers.Contains(n)); usedNumbers.Add(n); return n; }

			squad.Add(CreateSquadPlayer(match, clubId, gks[0], MatchPlayerType.Starting, MatchPosition.GK, true, GetNum()));
			for (int i = 0; i < 10; i++)
				squad.Add(CreateSquadPlayer(match, clubId, fieldPlayers[i], MatchPlayerType.Starting, MatchPosition.CM, false, GetNum()));

			if (gks.Count > 1)
				squad.Add(CreateSquadPlayer(match, clubId, gks[1], MatchPlayerType.Substitute, MatchPosition.GK, false, GetNum()));
			for (int i = 10; i < Math.Min(15, fieldPlayers.Count); i++)
				squad.Add(CreateSquadPlayer(match, clubId, fieldPlayers[i], MatchPlayerType.Substitute, MatchPosition.CM, false, GetNum()));

			return squad;
		}

		private SquadPlayer CreateSquadPlayer(Match match, int clubId, Player player, MatchPlayerType type, MatchPosition pos, bool isCaptain, short shirtNum)
		{
			return new SquadPlayer { PlayerId = player.PlayerId, MatchId = match.MatchId, ClubId = clubId, ShirtNumber = shirtNum, MatchPlayerType = type, MatchPosition = pos, IsCaptain = isCaptain, PlayerStatus = SquadPlayerStatus.Accepted };
		}

		private async Task GenerateMatchEventsAsync(Match match, List<SquadPlayer> homeSquad, List<SquadPlayer> awaySquad)
		{
			if (match.HomeGoalsCount > 0) await GenerateGoalsAsync(match, homeSquad, awaySquad, match.HomeGoalsCount.Value);
			if (match.AwayGoalsCount > 0) await GenerateGoalsAsync(match, awaySquad, homeSquad, match.AwayGoalsCount.Value);

			await GenerateSubstitutionsAsync(match, homeSquad);
			await GenerateSubstitutionsAsync(match, awaySquad);

			await GenerateCardsAsync(match, homeSquad.Concat(awaySquad).ToList());
		}

		private async Task GenerateGoalsAsync(Match match, List<SquadPlayer> scoringTeam, List<SquadPlayer> concedingTeam, int count)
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

				SquadPlayer assister = null;
				if (gType == GoalType.Normal)
				{
					var potentialAssisters = potentialScorers.Where(s => s.SquadPlayerId != scorer.SquadPlayerId).ToList();
					if (potentialAssisters.Any()) assister = potentialAssisters[_random.Next(potentialAssisters.Count)];
				}

				_context.Goals.Add(new Goal
				{
					MatchId = match.MatchId,
					ScorerSquadPlayerId = scorer.SquadPlayerId,
					AssisterSquadPlayerId = assister?.SquadPlayerId,
					GoalType = gType,
					Minute = (short)_random.Next(1, 90)
				});
			}
			await Task.CompletedTask;
		}

		private async Task GenerateSubstitutionsAsync(Match match, List<SquadPlayer> squad)
		{
			var starters = squad.Where(s => s.MatchPlayerType == MatchPlayerType.Starting).ToList();
			var subs = squad.Where(s => s.MatchPlayerType == MatchPlayerType.Substitute).ToList();

			int subLimit = Math.Min(_random.Next(1, 4), Math.Min(starters.Count, subs.Count));

			for (int i = 0; i < subLimit; i++)
			{
				_context.Substitutions.Add(new Substitution
				{
					MatchId = match.MatchId,
					SubbedOnSquadPlayerId = subs[i].SquadPlayerId,
					SubbedOffSquadPlayerId = starters[i].SquadPlayerId,
					Minute = (short)_random.Next(46, 89)
				});
			}
			await Task.CompletedTask;
		}

		private async Task GenerateCardsAsync(Match match, List<SquadPlayer> allPlayers)
		{
			int cardsCount = _random.Next(1, 5);
			var cardedPlayers = new HashSet<int>();

			for (int i = 0; i < cardsCount; i++)
			{
				var player = allPlayers[_random.Next(allPlayers.Count)];
				if (cardedPlayers.Contains(player.SquadPlayerId)) continue;

				_context.Cards.Add(new Card
				{
					MatchId = match.MatchId,
					ReceiverSquadPlayerId = player.SquadPlayerId,
					CardType = CardType.Yellow,
					Minute = (short)_random.Next(10, 90),
					Reason = "Грубий фол"
				});
				cardedPlayers.Add(player.SquadPlayerId);
			}
			await Task.CompletedTask;
		}
	}

	public class MatchConflictInfo
	{
		public int? HomeClubId { get; set; }
		public int? AwayClubId { get; set; }
		public int? StadiumId { get; set; }
		public DateTime StartDate { get; set; }
	}
}