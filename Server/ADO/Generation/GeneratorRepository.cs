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
		//private readonly string _logFilePath;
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
			//_logFilePath = Path.Combine(Directory.GetCurrentDirectory(), "Generation", $"GenerationLog_{DateTime.Now:yyyyMMdd_HHmmss}.txt");
		}

		private string GenerateSeededHex(int length)
		{
			const string hexChars = "0123456789abcdef";
			var chars = new char[length];
			for (int i = 0; i < length; i++)
			{
				chars[i] = hexChars[_random.Next(hexChars.Length)];
			}
			return new string(chars);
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

		private static string NextFakeLogo(HashSet<string> usedLogos, ref int counter)
		{
			string fileName;
			do
			{
				fileName = $"fake{counter++}.png";
			}
			while (!usedLogos.Add(fileName));
			return fileName;
		}

		public async Task GenerateDataAsync(string jsonFilePath)
		{
			//Directory.CreateDirectory(Path.GetDirectoryName(_logFilePath)!);
			//await File.WriteAllTextAsync(_logFilePath, "--- Початок транзакційної генерації ---\n");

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

				var existingClubLogos = new HashSet<string>(
					await _context.Clubs.Select(c => c.LogoPhoto).ToListAsync(),
					StringComparer.OrdinalIgnoreCase
				);

				var existingLeagueLogos = new HashSet<string>(
					await _context.Leagues.Select(l => l.LogoPhoto).ToListAsync(),
					StringComparer.OrdinalIgnoreCase
				);

				int clubFakeLogoCounter = 1;
				clubFakeLogoCounter = await LoadJsonDataAsync(jsonFilePath, existingEmails, existingStadiums, existingClubLogos, clubFakeLogoCounter);
				clubFakeLogoCounter = await GenerateMissingBaseEntitiesAsync(100, existingEmails, existingStadiums, existingClubLogos, clubFakeLogoCounter);
				var referees = await GenerateRefereesAsync(45);

				var existingMatchRefDates = await _context.Matches
					.Select(m => new { m.RefereeId, m.PlannedDate })
					.ToListAsync();
				var refereeSchedule = referees.ToDictionary(r => r.RefereeId, _ => new List<DateTime>());
				foreach (var item in existingMatchRefDates)
				{
					if (!refereeSchedule.TryGetValue(item.RefereeId, out var dates))
					{
						dates = new List<DateTime>();
						refereeSchedule[item.RefereeId] = dates;
					}
					dates.Add(item.PlannedDate.Date);
				}

				var clubs = await _context.Clubs.ToListAsync();
				await GeneratePlayersForClubsAsync(clubs);

				var leagues = await GenerateLeaguesAsync(existingLeagueLogos);
				int clubsPerLeague = 12;
				Match? demoIncompleteSquadMatch = null;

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

					await _context.SaveChangesAsync();

					var demoMatch = await GenerateRoundRobinScheduleAsync(
						leagues[i],
						leagueClubs,
						referees,
						refereeSchedule,
						allowDemoMatch: demoIncompleteSquadMatch == null);
					if (demoMatch != null)
					{
						demoIncompleteSquadMatch = demoMatch;
					}

					if (leagues[i].DateEnd < DateOnly.FromDateTime(DateTime.UtcNow))
					{
						var finishedLeagueMatches = await _context.Matches
							.Where(m => m.LeagueId == leagues[i].LeagueId && m.MatchStatus == MatchStatus.Finished)
							.ToListAsync();

						leagues[i].WinnerClubId = DetermineWinnerClubId(finishedLeagueMatches);
						await _context.SaveChangesAsync();
					}
				}

				var allMatches = await _context.Matches.ToListAsync();
				var now = DateTime.UtcNow;

				var historicalTransfers = await GenerateClosedTransferWindowAsync(clubs, now);
				var allActivePlayers = await _context.Players
					.Where(p => p.DeletedAt == null && p.ClubId != null)
					.ToListAsync();

				Match? previousAwayClubMatch = null;
				if (demoIncompleteSquadMatch != null)
				{
					previousAwayClubMatch = allMatches
						.Where(m => m.MatchId != demoIncompleteSquadMatch.MatchId &&
									m.MatchStatus == MatchStatus.Finished &&
									m.PlannedDate < demoIncompleteSquadMatch.PlannedDate &&
									(m.HomeClubId == demoIncompleteSquadMatch.AwayClubId || m.AwayClubId == demoIncompleteSquadMatch.AwayClubId))
						.OrderByDescending(m => m.PlannedDate)
						.FirstOrDefault();
				}

				int? suspendedAwayPlayerId = null;

				foreach (var match in allMatches)
				{
					if (demoIncompleteSquadMatch != null && match.MatchId == demoIncompleteSquadMatch.MatchId)
					{
						continue;
					}

					if (match.MatchStatus == MatchStatus.Finished ||
						match.MatchStatus == MatchStatus.FirstHalf ||
						match.MatchStatus == MatchStatus.HalfTime ||
						match.MatchStatus == MatchStatus.SecondHalf)
					{
						int? forcedRedCardClubId = (previousAwayClubMatch != null && match.MatchId == previousAwayClubMatch.MatchId)
							? demoIncompleteSquadMatch!.AwayClubId
							: null;

						var redCardedPlayerId = await GenerateMatchDetailsAsync(match, now, allActivePlayers, historicalTransfers, forcedRedCardClubId);
						if (redCardedPlayerId.HasValue)
						{
							suspendedAwayPlayerId = redCardedPlayerId;
						}
					}
					else if (match.MatchStatus == MatchStatus.Scheduled && match.PlannedDate <= now.AddDays(10))
					{
						await GeneratePartialUpcomingSquadsAsync(match, now);
					}
				}

				if (demoIncompleteSquadMatch != null)
				{
					await GenerateIncompleteAwaySquadAsync(demoIncompleteSquadMatch, suspendedAwayPlayerId);
				}

				await GenerateOpenTransferWindowAsync(clubs, now, suspendedAwayPlayerId);

				await GenerateFreeAgentsAndTransfersAsync(
					now,
					demoIncompleteSquadMatch?.HomeClubId,
					demoIncompleteSquadMatch?.AwayClubId,
					suspendedAwayPlayerId);

				await _context.SaveChangesAsync();
				await transaction.CommitAsync();
				//await File.AppendAllTextAsync(_logFilePath, "--- Генерація успішно завершена ---\n");
			}
			catch (Exception ex)
			{
				await transaction.RollbackAsync();
				//await File.AppendAllTextAsync(_logFilePath, $"!!! КРИТИЧНА ПОМИЛКА: {ex.Message}. Транзакцію відкочено.\n");
				throw;
			}
		}

		private async Task<List<League>> GenerateLeaguesAsync(HashSet<string> existingLeagueLogos)
		{
			var now = DateTime.UtcNow;
			var today = DateOnly.FromDateTime(now);
			var leagues = new List<League>();
			int leagueFakeLogoCounter = 1;

			var finishedStart = today.AddMonths(-10);
			leagues.Add(new League
			{
				Name = "Україна Прем'єр-Ліга",
				DateStart = finishedStart,
				DateEnd = finishedStart.AddMonths(8),
				LogoPhoto = NextFakeLogo(existingLeagueLogos, ref leagueFakeLogoCounter)
			});

			const int totalRoundsFor12Clubs = 22;
			const int daysBetweenRounds = 7;
			int[] staggerDays = { 0, 0, 1 };

			for (int i = 0; i < 3; i++)
			{
				int currentRoundIndex = 10 + i;
				var activeStart = today.AddDays(-(currentRoundIndex * daysBetweenRounds) + staggerDays[i]);
				var activeEnd = activeStart.AddDays((totalRoundsFor12Clubs - 1) * daysBetweenRounds + 7);
				string country = CountryCities.Keys.ElementAt(i + 1);

				leagues.Add(new League
				{
					Name = $"{country} Ліга",
					DateStart = activeStart,
					DateEnd = activeEnd,
					LogoPhoto = NextFakeLogo(existingLeagueLogos, ref leagueFakeLogoCounter)
				});
			}

			var upcomingStart = today.AddDays(7);
			leagues.Add(new League
			{
				Name = "Польща Екстракласа",
				DateStart = upcomingStart,
				DateEnd = upcomingStart.AddDays((totalRoundsFor12Clubs - 1) * daysBetweenRounds + 7),
				LogoPhoto = NextFakeLogo(existingLeagueLogos, ref leagueFakeLogoCounter)
			});

			_context.Leagues.AddRange(leagues);
			await _context.SaveChangesAsync();
			return leagues;
		}

		private static int? DetermineWinnerClubId(IEnumerable<Match> finishedMatches)
		{
			var stats = new Dictionary<int, (int Points, int Scored, int Conceded)>();

			void Ensure(int clubId)
			{
				if (!stats.ContainsKey(clubId))
				{
					stats[clubId] = (0, 0, 0);
				}
			}

			foreach (var m in finishedMatches)
			{
				if (m.MatchStatus != MatchStatus.Finished || !m.HomeGoalsCount.HasValue || !m.AwayGoalsCount.HasValue)
					continue;

				int hg = m.HomeGoalsCount.Value;
				int ag = m.AwayGoalsCount.Value;
				Ensure(m.HomeClubId);
				Ensure(m.AwayClubId);

				var home = stats[m.HomeClubId];
				var away = stats[m.AwayClubId];

				int homePts = hg > ag ? 3 : (hg == ag ? 1 : 0);
				int awayPts = ag > hg ? 3 : (ag == hg ? 1 : 0);

				stats[m.HomeClubId] = (home.Points + homePts, home.Scored + hg, home.Conceded + ag);
				stats[m.AwayClubId] = (away.Points + awayPts, away.Scored + ag, away.Conceded + hg);
			}

			if (stats.Count == 0) return null;

			return stats
				.OrderByDescending(kv => kv.Value.Points)
				.ThenByDescending(kv => kv.Value.Scored - kv.Value.Conceded)
				.ThenByDescending(kv => kv.Value.Scored)
				.ThenBy(kv => kv.Key)
				.First()
				.Key;
		}

		private async Task<Match?> GenerateRoundRobinScheduleAsync(
			League league,
			List<Club> clubs,
			List<Referee> referees,
			Dictionary<int, List<DateTime>> refereeSchedule,
			bool allowDemoMatch)
		{
			var now = DateTime.UtcNow;
			var baseSlot = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute >= 30 ? 30 : 0, 0, DateTimeKind.Utc);
			Match? demoMatch = null;

			int n = clubs.Count;
			if (n % 2 != 0) n--;

			var workingClubs = clubs.Take(n).ToList();
			int halfSize = n / 2;
			int singleLegRounds = n - 1;
			int totalRounds = singleLegRounds * 2;

			DateTime seasonStart = league.DateStart.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
			DateTime lastRoundDate = league.DateEnd.AddDays(-7).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
			double totalSeasonSpanDays = Math.Max((totalRounds - 1) * 7, (lastRoundDate - seasonStart).TotalDays);
			double daysPerRound = totalRounds > 1 ? totalSeasonSpanDays / (totalRounds - 1) : 0;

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
							0 => baseSlot,
							1 => baseSlot.AddMinutes(-30),
							2 => baseSlot.AddMinutes(-60),
							3 => baseSlot.AddMinutes(-90),
							4 => baseSlot.AddMinutes(-180),
							_ => baseSlot.AddMinutes(90 + (mIdx - 5) * 30)
						};
						kickoffTime = DateTime.SpecifyKind(kickoffTime, DateTimeKind.Utc);
					}
					else
					{
						int dayOffset = mIdx < halfSize / 2 ? 0 : 1;
						int hour = 13 + ((mIdx % 4) * 2);
						int minute = (mIdx % 2) * 30;
						kickoffTime = new DateTime(roundDate.Year, roundDate.Month, roundDate.Day, hour, minute, 0, DateTimeKind.Utc)
							.AddDays(dayOffset);
					}

					bool isDemoMatch = allowDemoMatch && demoMatch == null && isTodayRound && mIdx == 0;
					var match = CreateMatchObject(league, home, away, kickoffTime, (short)(round + 1), mIdx, now, referees, refereeSchedule, forceScheduled: isDemoMatch);
					_context.Matches.Add(match);

					if (isDemoMatch)
					{
						demoMatch = match;
					}
				}
			}

			await _context.SaveChangesAsync();
			return demoMatch;
		}

		private Match CreateMatchObject(
			League league,
			Club home,
			Club away,
			DateTime date,
			short round,
			int matchIndexInRound,
			DateTime now,
			List<Referee> referees,
			Dictionary<int, List<DateTime>> refereeSchedule,
			bool forceScheduled = false)
		{
			var eligibleReferees = referees
				.Where(r => !refereeSchedule.TryGetValue(r.RefereeId, out var dates) ||
							!dates.Any(d => Math.Abs((d - date.Date).Days) <= 5))
				.ToList();

			var chosenReferee = eligibleReferees.Count > 0
				? eligibleReferees[_random.Next(eligibleReferees.Count)]
				: referees[_random.Next(referees.Count)];

			if (!refereeSchedule.TryGetValue(chosenReferee.RefereeId, out var assignedDates))
			{
				assignedDates = new List<DateTime>();
				refereeSchedule[chosenReferee.RefereeId] = assignedDates;
			}
			assignedDates.Add(date.Date);

			var match = new Match
			{
				LeagueId = league.LeagueId,
				HomeClubId = home.ClubId,
				HomeCoachId = home.CoachId,
				AwayClubId = away.ClubId,
				AwayCoachId = away.CoachId,
				StadiumId = home.StadiumId,
				RefereeId = chosenReferee.RefereeId,
				PlannedDate = date,
				Round = round
			};

			match.StatusHistory.Add(new MatchStatusHistory
			{
				MatchStatus = MatchStatus.Scheduled,
				ChangedAt = date.AddDays(-7)
			});

			if (!forceScheduled && date <= now)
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
					match.HomeGoalsCount = _random.Next(1, 4);
					match.AwayGoalsCount = _random.Next(0, 3);

					match.StatusHistory.Add(new MatchStatusHistory { MatchStatus = MatchStatus.FirstHalf, ChangedAt = date });
					match.StatusHistory.Add(new MatchStatusHistory { MatchStatus = MatchStatus.HalfTime, ChangedAt = date.AddMinutes(45) });
					match.StatusHistory.Add(new MatchStatusHistory { MatchStatus = MatchStatus.SecondHalf, ChangedAt = date.AddMinutes(60) });
				}
				else if (minutesPassed >= 45)
				{
					match.MatchStatus = MatchStatus.HalfTime;
					bool hasEvents = matchIndexInRound % 2 == 1;
					match.HomeGoalsCount = hasEvents ? _random.Next(1, 3) : 0;
					match.AwayGoalsCount = hasEvents ? _random.Next(0, 2) : 0;

					match.StatusHistory.Add(new MatchStatusHistory { MatchStatus = MatchStatus.FirstHalf, ChangedAt = date });
					match.StatusHistory.Add(new MatchStatusHistory { MatchStatus = MatchStatus.HalfTime, ChangedAt = date.AddMinutes(45) });
				}
				else
				{
					match.MatchStatus = MatchStatus.FirstHalf;
					bool hasEvents = matchIndexInRound > 0;
					match.HomeGoalsCount = hasEvents ? _random.Next(1, 3) : 0;
					match.AwayGoalsCount = hasEvents ? _random.Next(0, 2) : 0;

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

		private async Task GenerateIncompleteAwaySquadAsync(Match match, int? excludedAwayPlayerId = null)
		{
			var homePlayers = await _context.Players
				.Where(p => p.ClubId == match.HomeClubId && p.DeletedAt == null)
				.ToListAsync();

			var awayPlayers = await _context.Players
				.Where(p => p.ClubId == match.AwayClubId && p.DeletedAt == null && p.PlayerId != excludedAwayPlayerId)
				.ToListAsync();

			var squadTime = match.PlannedDate.AddHours(-2);
			var homeSquad = GenerateSquad(match, homePlayers, match.HomeClubId, SquadPlayerStatus.Accepted, squadTime);
			var awaySquad = GenerateSquad(
				match,
				awayPlayers,
				match.AwayClubId,
				SquadPlayerStatus.Accepted,
				squadTime,
				startingFieldPlayersCount: 9,
				includeSubstitutes: false);

			var combined = homeSquad.Concat(awaySquad).ToList();
			if (combined.Any())
			{
				_context.SquadPlayers.AddRange(combined);
				await _context.SaveChangesAsync();
			}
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

		private async Task<Dictionary<int, (int FromClubId, int ToClubId, DateTime CompletedAt)>> GenerateClosedTransferWindowAsync(
			List<Club> clubs,
			DateTime now)
		{
			var historicalTransfers = new Dictionary<int, (int FromClubId, int ToClubId, DateTime CompletedAt)>();
			var allPlayers = await _context.Players
				.Where(p => p.DeletedAt == null && p.ClubId != null)
				.ToListAsync();

			if (clubs.Count < 4 || allPlayers.Count < 15) return historicalTransfers;

			var clubPlayerCounts = allPlayers
				.GroupBy(p => p.ClubId!.Value)
				.ToDictionary(g => g.Key, g => g.Count());
			var clubGkCounts = allPlayers
				.Where(p => p.Position == PlayerPosition.Goalkeeper)
				.GroupBy(p => p.ClubId!.Value)
				.ToDictionary(g => g.Key, g => g.Count());

			var playersByClub = allPlayers
				.GroupBy(p => p.ClubId!.Value)
				.OrderBy(_ => _random.Next())
				.Select(g => new Queue<Player>(g.OrderBy(_ => _random.Next())))
				.ToList();

			var closedWindowPlayers = new List<Player>();
			while (closedWindowPlayers.Count < 15 && playersByClub.Count > 0)
			{
				for (int idx = playersByClub.Count - 1; idx >= 0; idx--)
				{
					if (playersByClub[idx].Count > 0)
					{
						var candidate = playersByClub[idx].Dequeue();
						int cId = candidate.ClubId!.Value;
						if (clubPlayerCounts.GetValueOrDefault(cId) <= 18) continue;
						if (candidate.Position == PlayerPosition.Goalkeeper && clubGkCounts.GetValueOrDefault(cId) <= 2) continue;

						clubPlayerCounts[cId]--;
						if (candidate.Position == PlayerPosition.Goalkeeper) clubGkCounts[cId]--;

						closedWindowPlayers.Add(candidate);
						if (closedWindowPlayers.Count == 15) break;
					}
					else
					{
						playersByClub.RemoveAt(idx);
					}
				}
			}

			if (closedWindowPlayers.Count < 15) return historicalTransfers;
			closedWindowPlayers = closedWindowPlayers.OrderBy(_ => _random.Next()).ToList();

			var closedWindow = new TransferWindow
			{
				Name = "Літнє трансферне вікно",
				Status = TransferWindowStatus.Open,
				OpenedAt = now.AddMonths(-7),
				ClosedAt = null
			};

			_context.TransferWindows.Add(closedWindow);
			await _context.SaveChangesAsync();

			var closedWindowAuctions = new List<(TransferAuction Auction, Player Player, Club? WinningClub, int FinalPrice, DateTime CreatedAt)>();

			for (int i = 0; i < closedWindowPlayers.Count; i++)
			{
				var player = closedWindowPlayers[i];
				var sellerClub = clubs.FirstOrDefault(c => c.ClubId == player.ClubId) ?? clubs[0];
				int startPrice = player.Cost ?? _random.Next(100000, 2000000);
				var createdAt = closedWindow.OpenedAt.AddDays(_random.Next(1, 25));
				bool hasBids = i < 13;

				var auction = new TransferAuction
				{
					TransferWindowId = closedWindow.TransferWindowId,
					PlayerId = player.PlayerId,
					SellerClubId = sellerClub.ClubId,
					StartingPrice = startPrice,
					Status = TransferAuctionStatus.Active,
					CreatedAt = createdAt
				};

				auction.StatusHistory.Add(new TransferAuctionStatusHistory
				{
					Status = TransferAuctionStatus.Active,
					ChangedAt = createdAt
				});

				Club? winningClub = null;
				int currentBid = startPrice;

				if (hasBids)
				{
					int bidsCount = _random.Next(1, 4);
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
				}

				_context.TransferAuctions.Add(auction);
				closedWindowAuctions.Add((auction, player, winningClub, currentBid, createdAt));
			}

			await _context.SaveChangesAsync();

			DateTime closedAt = now.AddMonths(-5);
			closedWindow.Status = TransferWindowStatus.Closed;
			closedWindow.ClosedAt = closedAt;
			await _context.SaveChangesAsync();

			var closedAuctionIds = closedWindowAuctions.Select(x => x.Auction.TransferAuctionId).ToList();
			var triggerHistories = await _context.TransferAuctionStatusHistories
				.Where(h => closedAuctionIds.Contains(h.TransferAuctionId) &&
							(h.Status == TransferAuctionStatus.PendingApproval || h.Status == TransferAuctionStatus.Cancelled))
				.ToListAsync();

			foreach (var history in triggerHistories)
			{
				history.ChangedAt = closedAt;
			}
			await _context.SaveChangesAsync();

			foreach (var item in closedWindowAuctions)
			{
				await _context.Entry(item.Auction).ReloadAsync();
			}

			for (int i = 0; i < 12 && i < closedWindowAuctions.Count; i++)
			{
				var item = closedWindowAuctions[i];
				if (item.Auction.Status != TransferAuctionStatus.PendingApproval) continue;

				item.Auction.Status = TransferAuctionStatus.Approved;
				item.Auction.StatusHistory.Add(new TransferAuctionStatusHistory
				{
					Status = TransferAuctionStatus.Approved,
					ChangedAt = closedAt.AddDays(1)
				});
			}

			await _context.SaveChangesAsync();

			for (int i = 0; i < 10 && i < closedWindowAuctions.Count; i++)
			{
				var item = closedWindowAuctions[i];
				if (item.Auction.Status != TransferAuctionStatus.Approved || item.WinningClub == null) continue;

				DateTime completedAt = closedAt.AddDays(2);
				item.Auction.Status = TransferAuctionStatus.Completed;
				item.Auction.StatusHistory.Add(new TransferAuctionStatusHistory
				{
					Status = TransferAuctionStatus.Completed,
					ChangedAt = completedAt
				});

				item.Auction.TransferHistory = new TransferHistory
				{
					PlayerId = item.Player.PlayerId,
					FromClubId = item.Auction.SellerClubId,
					ToClubId = item.WinningClub.ClubId,
					TransferFee = item.FinalPrice,
					ContractSignedAt = completedAt
				};

				historicalTransfers[item.Player.PlayerId] = (item.Auction.SellerClubId, item.WinningClub.ClubId, completedAt);
				item.Player.ClubId = item.WinningClub.ClubId;
				item.Player.Cost = item.FinalPrice;
			}

			await _context.SaveChangesAsync();
			return historicalTransfers;
		}

		private async Task GenerateOpenTransferWindowAsync(List<Club> clubs, DateTime now, int? protectedPlayerId = null)
		{
			var nonFinishedMatchIds = await _context.Matches
				.Where(m => m.MatchStatus != MatchStatus.Finished)
				.Select(m => m.MatchId)
				.ToListAsync();

			var lockedPlayerIds = (await _context.SquadPlayers
				.Where(sp => nonFinishedMatchIds.Contains(sp.MatchId))
				.Select(sp => sp.PlayerId)
				.Distinct()
				.ToListAsync())
				.ToHashSet();

			if (protectedPlayerId.HasValue)
			{
				lockedPlayerIds.Add(protectedPlayerId.Value);
			}

			var existingAuctionPlayerIds = (await _context.TransferAuctions
				.Select(ta => ta.PlayerId)
				.Distinct()
				.ToListAsync())
				.ToHashSet();

			var allPlayers = await _context.Players
				.Where(p => p.DeletedAt == null && p.ClubId != null && !existingAuctionPlayerIds.Contains(p.PlayerId))
				.ToListAsync();

			var availablePlayers = allPlayers.Where(p => !lockedPlayerIds.Contains(p.PlayerId)).ToList();
			if (availablePlayers.Count < 13)
			{
				availablePlayers = allPlayers.Where(p => p.PlayerId != protectedPlayerId).ToList();
			}

			if (clubs.Count < 4 || availablePlayers.Count < 13) return;

			var playersByClub = availablePlayers
				.GroupBy(p => p.ClubId!.Value)
				.OrderBy(_ => _random.Next())
				.Select(g => new Queue<Player>(g.OrderBy(_ => _random.Next())))
				.ToList();

			var activeWindowPlayers = new List<Player>();
			while (activeWindowPlayers.Count < 13 && playersByClub.Count > 0)
			{
				for (int idx = playersByClub.Count - 1; idx >= 0; idx--)
				{
					if (playersByClub[idx].Count > 0)
					{
						activeWindowPlayers.Add(playersByClub[idx].Dequeue());
						if (activeWindowPlayers.Count == 13) break;
					}
					else
					{
						playersByClub.RemoveAt(idx);
					}
				}
			}

			if (activeWindowPlayers.Count < 13) return;

			var activeWindow = new TransferWindow
			{
				Name = "Поточне трансферне вікно",
				Status = TransferWindowStatus.Open,
				OpenedAt = now.AddDays(-14),
				ClosedAt = null
			};

			_context.TransferWindows.Add(activeWindow);
			await _context.SaveChangesAsync();

			for (int i = 0; i < activeWindowPlayers.Count; i++)
			{
				var player = activeWindowPlayers[i];
				var sellerClub = clubs.FirstOrDefault(c => c.ClubId == player.ClubId) ?? clubs[0];
				int startPrice = player.Cost ?? _random.Next(100000, 2000000);
				var createdAt = now.AddDays(-_random.Next(3, 12));

				var auction = new TransferAuction
				{
					TransferWindowId = activeWindow.TransferWindowId,
					PlayerId = player.PlayerId,
					SellerClubId = sellerClub.ClubId,
					StartingPrice = startPrice,
					Status = TransferAuctionStatus.Active,
					CreatedAt = createdAt
				};

				auction.StatusHistory.Add(new TransferAuctionStatusHistory
				{
					Status = TransferAuctionStatus.Active,
					ChangedAt = createdAt
				});

				int currentBid = startPrice;
				int bidsCount = i >= 10 ? 0 : _random.Next(1, 4);

				for (int b = 0; b < bidsCount; b++)
				{
					var bidder = clubs[_random.Next(clubs.Count)];
					if (bidder.ClubId == sellerClub.ClubId)
					{
						bidder = clubs.First(c => c.ClubId != sellerClub.ClubId);
					}

					currentBid += _random.Next(25000, 150000);

					auction.TransferBids.Add(new TransferBid
					{
						BidderClubId = bidder.ClubId,
						Amount = currentBid,
						CreatedAt = createdAt.AddHours(6 * (b + 1))
					});
				}

				_context.TransferAuctions.Add(auction);
			}

			await _context.SaveChangesAsync();
		}

		private async Task GenerateFreeAgentsAndTransfersAsync(
			DateTime now,
			int? protectedHomeClubId,
			int? protectedAwayClubId,
			int? protectedPlayerId)
		{
			var nonFinishedMatchIds = await _context.Matches
				.Where(m => m.MatchStatus != MatchStatus.Finished)
				.Select(m => m.MatchId)
				.ToListAsync();

			var lockedInNonFinishedMatches = (await _context.SquadPlayers
				.Where(sp => nonFinishedMatchIds.Contains(sp.MatchId))
				.Select(sp => sp.PlayerId)
				.Distinct()
				.ToListAsync())
				.ToHashSet();

			var auctionPlayerIds = (await _context.TransferAuctions
				.Select(ta => ta.PlayerId)
				.Distinct()
				.ToListAsync())
				.ToHashSet();

			var historyPlayerIds = (await _context.Set<TransferHistory>()
				.Select(th => th.PlayerId)
				.Distinct()
				.ToListAsync())
				.ToHashSet();

			var playerMatchDates = await (
				from sp in _context.SquadPlayers
				join m in _context.Matches on sp.MatchId equals m.MatchId
				group m.PlannedDate by sp.PlayerId into g
				select new
				{
					PlayerId = g.Key,
					EarliestMatchDate = g.Min(),
					LatestMatchDate = g.Max()
				}
			).ToDictionaryAsync(x => x.PlayerId, x => (x.EarliestMatchDate, x.LatestMatchDate));

			var activeClubPlayers = await _context.Players
				.Where(p => p.DeletedAt == null && p.ClubId != null)
				.ToListAsync();

			var clubPlayerCounts = activeClubPlayers
				.GroupBy(p => p.ClubId!.Value)
				.ToDictionary(g => g.Key, g => g.Count());

			var clubGkCounts = activeClubPlayers
				.Where(p => p.Position == PlayerPosition.Goalkeeper)
				.GroupBy(p => p.ClubId!.Value)
				.ToDictionary(g => g.Key, g => g.Count());

			// 1. Перехід від вільного агента до клубу (до першого матчу гравця)
			var signedClubsUsed = new HashSet<int>();
			var freeAgentToClubCandidates = activeClubPlayers
				.Where(p => p.Photo == null &&
							!auctionPlayerIds.Contains(p.PlayerId) &&
							!historyPlayerIds.Contains(p.PlayerId))
				.OrderBy(_ => _random.Next())
				.ToList();

			int signedFromFreeAgentCount = 0;
			foreach (var player in freeAgentToClubCandidates)
			{
				if (signedFromFreeAgentCount >= 10) break;
				int clubId = player.ClubId!.Value;
				if (!signedClubsUsed.Add(clubId)) continue;

				DateTime signedAt = playerMatchDates.TryGetValue(player.PlayerId, out var bounds)
					? bounds.EarliestMatchDate.AddDays(-_random.Next(10, 30))
					: now.AddMonths(-_random.Next(2, 9));

				_context.Set<TransferHistory>().Add(new TransferHistory
				{
					PlayerId = player.PlayerId,
					FromClubId = null,
					ToClubId = clubId,
					TransferAuctionId = null,
					TransferFee = 0,
					ContractSignedAt = signedAt
				});

				historyPlayerIds.Add(player.PlayerId);
				signedFromFreeAgentCount++;
			}

			// 2. Перехід із клубу у вільні агенти (+ завершення кар'єри для 3 гравців)
			var releaseCandidates = activeClubPlayers
				.Where(p => p.Photo == null &&
							p.PlayerId != protectedPlayerId &&
							p.ClubId != protectedHomeClubId &&
							p.ClubId != protectedAwayClubId &&
							!lockedInNonFinishedMatches.Contains(p.PlayerId) &&
							!auctionPlayerIds.Contains(p.PlayerId) &&
							!historyPlayerIds.Contains(p.PlayerId) &&
							(!playerMatchDates.TryGetValue(p.PlayerId, out var bounds) || bounds.LatestMatchDate <= now.AddDays(-5)))
				.OrderBy(_ => _random.Next())
				.ToList();

			var releasedClubsUsed = new HashSet<int>();
			var playersToRelease = new List<Player>();

			foreach (var player in releaseCandidates)
			{
				if (playersToRelease.Count >= 12) break;
				int clubId = player.ClubId!.Value;

				if (!releasedClubsUsed.Add(clubId)) continue;
				if (clubPlayerCounts.GetValueOrDefault(clubId) <= 18) continue;
				if (player.Position == PlayerPosition.Goalkeeper && clubGkCounts.GetValueOrDefault(clubId) <= 2) continue;

				playersToRelease.Add(player);
				clubPlayerCounts[clubId]--;
				if (player.Position == PlayerPosition.Goalkeeper)
				{
					clubGkCounts[clubId]--;
				}
			}

			// Найстарші 3 гравці серед звільнених завершують кар'єру
			var orderedToRelease = playersToRelease.OrderBy(p => p.BirthDate).ToList();
			const int retiredCount = 3;

			for (int i = 0; i < orderedToRelease.Count; i++)
			{
				var player = orderedToRelease[i];
				int oldClubId = player.ClubId!.Value;

				DateTime releaseDate = playerMatchDates.TryGetValue(player.PlayerId, out var bounds)
					? bounds.LatestMatchDate.AddDays(_random.Next(1, 4))
					: now.AddDays(-_random.Next(10, 45));

				if (releaseDate > now.AddDays(-1))
				{
					releaseDate = now.AddDays(-1);
				}

				player.ClubId = null;
				player.Cost = null;
				player.ContractEndDate = null;

				if (i < retiredCount)
				{
					player.DeletedAt = releaseDate.AddHours(12);
				}

				_context.Set<TransferHistory>().Add(new TransferHistory
				{
					PlayerId = player.PlayerId,
					FromClubId = oldClubId,
					ToClubId = null,
					TransferAuctionId = null,
					TransferFee = 0,
					ContractSignedAt = releaseDate
				});
			}

			await _context.SaveChangesAsync();
		}

		private async Task<int> LoadJsonDataAsync(string jsonFilePath, HashSet<string> emailFilter, HashSet<(string Name, string Country, string City)> stadiumFilter, HashSet<string> existingClubLogos, int clubFakeLogoCounter)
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
					string? jsonLogo = cl["LogoPhoto"]?.ToString()?.Trim();
					string clubLogo = !string.IsNullOrWhiteSpace(jsonLogo) && existingClubLogos.Add(jsonLogo)
						? jsonLogo
						: NextFakeLogo(existingClubLogos, ref clubFakeLogoCounter);

					var club = new Club
					{
						Name = cl["Name"]!.ToString(),
						Coach = coachDict[jsonCoachId],
						Stadium = stadiumDict[jsonStadiumId],
						LogoPhoto = clubLogo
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
						Photo = p["Photo"]?.ToString(),
						Club = clubDict[jsonClubId],
						Position = (PlayerPosition)(int)p["Position"]!,
						Cost = (int?)p["Cost"],
						ContractEndDate = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(3))
					};
					_context.Players.Add(player);
				}
			}
			await _context.SaveChangesAsync();
			return clubFakeLogoCounter;
		}

		private async Task<int> GenerateMissingBaseEntitiesAsync(int target, HashSet<string> emailFilter, HashSet<(string Name, string Country, string City)> stadiumFilter, HashSet<string> existingClubLogos, int clubFakeLogoCounter)
		{
			await GenerateExtraAccountsAsync(AccountType.Admin, 10, emailFilter);
			await GenerateExtraAccountsAsync(AccountType.User, 30, emailFilter);

			int current = await _context.Clubs.CountAsync();
			for (int i = 0; i < (target - current); i++)
			{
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

				string email;
				do
				{
					email = $"coach_{GenerateSeededHex(8)}@football.ua";
				}
				while (emailFilter.Contains(email));
				emailFilter.Add(email);

				var account = new Account { Email = email, Password = HashPassword(DEFAULT_PASSWORD), AccountType = AccountType.Coach };
				_context.Accounts.Add(account);

				var coach = new Coach { Name = $"{_firstNames[_random.Next(_firstNames.Length)]} {_lastNames[_random.Next(_lastNames.Length)]}", Account = account };
				_context.Coaches.Add(coach);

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
					LogoPhoto = NextFakeLogo(existingClubLogos, ref clubFakeLogoCounter)
				};
				_context.Clubs.Add(club);
			}
			await _context.SaveChangesAsync();
			return clubFakeLogoCounter;
		}

		private async Task<List<Referee>> GenerateRefereesAsync(int target)
		{
			var activeReferees = await _context.Referees
				.Where(r => r.DeletedAt == null)
				.ToListAsync();

			int missing = target - activeReferees.Count;
			if (missing > 0)
			{
				var countries = CountryCities.Keys.ToList();
				for (int i = 0; i < missing; i++)
				{
					string fullName = $"{_firstNames[_random.Next(_firstNames.Length)]} {_lastNames[_random.Next(_lastNames.Length)]}";
					string country = countries[_random.Next(countries.Count)];

					var referee = new Referee
					{
						FullName = fullName,
						Country = country
					};
					_context.Referees.Add(referee);
					activeReferees.Add(referee);
				}

				await _context.SaveChangesAsync();
			}

			return activeReferees;
		}

		private static PlayerPosition GetRealisticSquadPosition(int squadSlotIndex)
		{
			int slot = squadSlotIndex % 22;
			if (slot < 3) return PlayerPosition.Goalkeeper;
			if (slot < 10) return PlayerPosition.Defender;
			if (slot < 17) return PlayerPosition.Midfielder;
			return PlayerPosition.Forward;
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
						Photo = null,
						Country = CountryCities.Keys.ElementAt(_random.Next(CountryCities.Keys.Count)),
						BirthDate = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-_random.Next(18, 35))),
						ClubId = club.ClubId,
						Position = GetRealisticSquadPosition(i),
						Cost = _random.Next(50000, 5000000),
						ContractEndDate = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(2))
					});
				}
			}
			await _context.SaveChangesAsync();
		}

		private static int? GetPlayerClubAtDate(
			Player player,
			DateTime matchDate,
			IReadOnlyDictionary<int, (int FromClubId, int ToClubId, DateTime CompletedAt)> historicalTransfers)
		{
			if (historicalTransfers.TryGetValue(player.PlayerId, out var tr))
			{
				return matchDate < tr.CompletedAt ? tr.FromClubId : tr.ToClubId;
			}
			return player.ClubId;
		}

		private async Task<int?> GenerateMatchDetailsAsync(
			Match match,
			DateTime now,
			List<Player> allActivePlayers,
			IReadOnlyDictionary<int, (int FromClubId, int ToClubId, DateTime CompletedAt)> historicalTransfers,
			int? forcedRedCardClubId = null)
		{
			var homePlayers = allActivePlayers
				.Where(p => GetPlayerClubAtDate(p, match.PlannedDate, historicalTransfers) == match.HomeClubId)
				.ToList();
			var awayPlayers = allActivePlayers
				.Where(p => GetPlayerClubAtDate(p, match.PlannedDate, historicalTransfers) == match.AwayClubId)
				.ToList();

			var squadTime = match.PlannedDate.AddHours(-2);
			var homeSquad = GenerateSquad(match, homePlayers, match.HomeClubId, SquadPlayerStatus.Accepted, squadTime);
			var awaySquad = GenerateSquad(match, awayPlayers, match.AwayClubId, SquadPlayerStatus.Accepted, squadTime);

			var allSquadPlayers = homeSquad.Concat(awaySquad).ToList();

			if (allSquadPlayers.Any())
			{
				_context.SquadPlayers.AddRange(allSquadPlayers);
				await _context.SaveChangesAsync();
			}

			SquadPlayer? forcedRedCardPlayer = null;

			if (homeSquad.Any() && awaySquad.Any())
			{
				if (forcedRedCardClubId.HasValue)
				{
					var targetSquad = match.HomeClubId == forcedRedCardClubId.Value ? homeSquad : awaySquad;
					forcedRedCardPlayer = targetSquad
						.FirstOrDefault(sp => sp.MatchPlayerType == MatchPlayerType.Starting && sp.MatchPosition != MatchPosition.GK)
						?? targetSquad.FirstOrDefault(sp => sp.MatchPlayerType == MatchPlayerType.Starting);
				}

				int maxMinute = match.MatchStatus switch
				{
					MatchStatus.Finished => 90,
					MatchStatus.FirstHalf => Math.Clamp((int)(now - match.PlannedDate).TotalMinutes, 1, 45),
					MatchStatus.HalfTime => 45,
					MatchStatus.SecondHalf => Math.Clamp((int)(now - match.PlannedDate).TotalMinutes - 15, 46, 90),
					_ => 1
				};

				bool leaveUnfilledEvents =
					(match.MatchStatus == MatchStatus.FirstHalf || match.MatchStatus == MatchStatus.HalfTime)
					&& (match.HomeGoalsCount ?? 0) == 0
					&& (match.AwayGoalsCount ?? 0) == 0;

				await GenerateMatchEventsAsync(match, homeSquad, awaySquad, maxMinute, leaveUnfilledEvents, forcedRedCardPlayer);
				await _context.SaveChangesAsync();
			}

			return forcedRedCardPlayer?.PlayerId;
		}

		private async Task GenerateExtraAccountsAsync(AccountType type, int count, HashSet<string> emailFilter)
		{
			string typePrefix = type.ToString().ToLower();

			for (int i = 0; i < count; i++)
			{
				string email;
				do
				{
					string uniqueId = GenerateSeededHex(6);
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

		private static readonly MatchPosition[][] OutfieldFormations = new[]
		{
			new[] { MatchPosition.LB, MatchPosition.CB, MatchPosition.CB, MatchPosition.RB, MatchPosition.LM, MatchPosition.CM, MatchPosition.CM, MatchPosition.RM, MatchPosition.ST, MatchPosition.ST },
			new[] { MatchPosition.LB, MatchPosition.CB, MatchPosition.CB, MatchPosition.RB, MatchPosition.CDM, MatchPosition.CM, MatchPosition.CM, MatchPosition.LW, MatchPosition.ST, MatchPosition.RW },
			new[] { MatchPosition.LB, MatchPosition.CB, MatchPosition.CB, MatchPosition.RB, MatchPosition.CDM, MatchPosition.CDM, MatchPosition.LM, MatchPosition.CAM, MatchPosition.RM, MatchPosition.ST },
			new[] { MatchPosition.CB, MatchPosition.CB, MatchPosition.CB, MatchPosition.LWB, MatchPosition.CDM, MatchPosition.CM, MatchPosition.CAM, MatchPosition.RWB, MatchPosition.ST, MatchPosition.ST },
			new[] { MatchPosition.CB, MatchPosition.CB, MatchPosition.CB, MatchPosition.LM, MatchPosition.CM, MatchPosition.CM, MatchPosition.RM, MatchPosition.LW, MatchPosition.ST, MatchPosition.RW },
			new[] { MatchPosition.LB, MatchPosition.CB, MatchPosition.CB, MatchPosition.RB, MatchPosition.CDM, MatchPosition.LM, MatchPosition.CM, MatchPosition.CM, MatchPosition.RM, MatchPosition.ST },
			new[] { MatchPosition.LWB, MatchPosition.CB, MatchPosition.CB, MatchPosition.CB, MatchPosition.RWB, MatchPosition.CM, MatchPosition.CM, MatchPosition.CM, MatchPosition.ST, MatchPosition.ST }
		};

		private static readonly MatchPosition[] OutfieldPositions = new[]
		{
			MatchPosition.LB, MatchPosition.CB, MatchPosition.RB, MatchPosition.LWB, MatchPosition.RWB,
			MatchPosition.CDM, MatchPosition.CM, MatchPosition.LM, MatchPosition.RM, MatchPosition.CAM,
			MatchPosition.LW, MatchPosition.RW, MatchPosition.ST
		};

		private static PlayerPosition GetPreferredPlayerPosition(MatchPosition matchPos)
		{
			return matchPos switch
			{
				MatchPosition.GK => PlayerPosition.Goalkeeper,
				MatchPosition.LB or MatchPosition.CB or MatchPosition.RB or MatchPosition.LWB or MatchPosition.RWB => PlayerPosition.Defender,
				MatchPosition.CDM or MatchPosition.CM or MatchPosition.LM or MatchPosition.RM or MatchPosition.CAM => PlayerPosition.Midfielder,
				MatchPosition.LW or MatchPosition.RW or MatchPosition.ST => PlayerPosition.Forward,
				_ => PlayerPosition.Midfielder
			};
		}

		private List<SquadPlayer> GenerateSquad(
			Match match,
			List<Player> players,
			int clubId,
			SquadPlayerStatus status,
			DateTime changedAt,
			int startingFieldPlayersCount = 10,
			bool includeSubstitutes = true)
		{
			var squad = new List<SquadPlayer>();
			if (players.Count < startingFieldPlayersCount + 1) return squad;

			var gks = players.Where(p => p.Position == PlayerPosition.Goalkeeper).OrderBy(_ => _random.Next()).ToList();
			var availableFieldPlayers = players.Where(p => p.Position != PlayerPosition.Goalkeeper).OrderBy(_ => _random.Next()).ToList();

			if (!gks.Any() || availableFieldPlayers.Count < startingFieldPlayersCount) return squad;

			var usedNumbers = new HashSet<short>();
			short GetNum()
			{
				short n;
				do { n = (short)_random.Next(1, 99); } while (usedNumbers.Contains(n));
				usedNumbers.Add(n);
				return n;
			}

			squad.Add(CreateSquadPlayer(match, clubId, gks[0], MatchPlayerType.Starting, MatchPosition.GK, true, GetNum(), status, changedAt));

			var formation = OutfieldFormations[_random.Next(OutfieldFormations.Length)];
			int slotsCount = Math.Min(startingFieldPlayersCount, formation.Length);

			for (int i = 0; i < slotsCount; i++)
			{
				MatchPosition slotPos = formation[i];
				PlayerPosition preferredPos = GetPreferredPlayerPosition(slotPos);

				var selectedPlayer = availableFieldPlayers.FirstOrDefault(p => p.Position == preferredPos)
					?? availableFieldPlayers[0];
				availableFieldPlayers.Remove(selectedPlayer);

				squad.Add(CreateSquadPlayer(match, clubId, selectedPlayer, MatchPlayerType.Starting, slotPos, false, GetNum(), status, changedAt));
			}

			if (includeSubstitutes)
			{
				Player? subGk = gks.Count > 1 ? gks[1] : null;
				if (subGk == null && availableFieldPlayers.Count > 0)
				{
					subGk = availableFieldPlayers[0];
					availableFieldPlayers.RemoveAt(0);
				}

				if (subGk != null)
				{
					squad.Add(CreateSquadPlayer(match, clubId, subGk, MatchPlayerType.Substitute, MatchPosition.GK, false, GetNum(), status, changedAt));
				}

				int subsLimit = Math.Min(5, availableFieldPlayers.Count);
				for (int i = 0; i < subsLimit; i++)
				{
					MatchPosition randomOutfieldPos = OutfieldPositions[_random.Next(OutfieldPositions.Length)];
					squad.Add(CreateSquadPlayer(match, clubId, availableFieldPlayers[i], MatchPlayerType.Substitute, randomOutfieldPos, false, GetNum(), status, changedAt));
				}
			}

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

		private async Task GenerateMatchEventsAsync(
			Match match,
			List<SquadPlayer> homeSquad,
			List<SquadPlayer> awaySquad,
			int maxMinute,
			bool leaveUnfilledEvents = false,
			SquadPlayer? forcedRedCardPlayer = null)
		{
			int? excludedSquadPlayerId = forcedRedCardPlayer?.SquadPlayerId;

			var pitchIntervals = new Dictionary<int, (int EnterMinute, int LeaveMinute)>();
			foreach (var sp in homeSquad.Concat(awaySquad))
			{
				if (sp.MatchPlayerType == MatchPlayerType.Starting)
				{
					pitchIntervals[sp.SquadPlayerId] = (1, maxMinute);
				}
			}

			if (maxMinute >= 46)
			{
				GenerateSubstitutionsForTeam(homeSquad, maxMinute, excludedSquadPlayerId, pitchIntervals);
				GenerateSubstitutionsForTeam(awaySquad, maxMinute, excludedSquadPlayerId, pitchIntervals);
			}

			if (!leaveUnfilledEvents || forcedRedCardPlayer != null)
			{
				GenerateCardsConsistent(homeSquad.Concat(awaySquad).ToList(), maxMinute, forcedRedCardPlayer, pitchIntervals);
			}

			if (match.HomeGoalsCount > 0)
			{
				GenerateGoalsConsistent(homeSquad, awaySquad, match.HomeGoalsCount.Value, maxMinute, pitchIntervals);
			}
			if (match.AwayGoalsCount > 0)
			{
				GenerateGoalsConsistent(awaySquad, homeSquad, match.AwayGoalsCount.Value, maxMinute, pitchIntervals);
			}

			await Task.CompletedTask;
		}

		private void GenerateGoalsConsistent(
			List<SquadPlayer> scoringTeam,
			List<SquadPlayer> concedingTeam,
			int count,
			int maxMinute,
			IReadOnlyDictionary<int, (int EnterMinute, int LeaveMinute)> pitchIntervals)
		{
			var scoringOutfieldActive = scoringTeam
				.Where(s => s.MatchPosition != MatchPosition.GK && pitchIntervals.ContainsKey(s.SquadPlayerId))
				.ToList();
			if (!scoringOutfieldActive.Any()) return;

			var concedingActive = concedingTeam
				.Where(s => pitchIntervals.ContainsKey(s.SquadPlayerId))
				.ToList();

			int minGoalBound = 1;
			int maxGoalBound = Math.Max(1, maxMinute);

			for (int i = 0; i < count; i++)
			{
				short minute = (short)_random.Next(minGoalBound, maxGoalBound + 1);
				GoalType gType = _random.Next(0, 10) > 8 ? GoalType.Penalty : GoalType.Normal;

				var onFieldScorers = scoringOutfieldActive
					.Where(s =>
					{
						var iv = pitchIntervals[s.SquadPlayerId];
						return iv.EnterMinute <= minute && minute <= iv.LeaveMinute;
					})
					.ToList();

				var onFieldConceding = concedingActive
					.Where(s =>
					{
						var iv = pitchIntervals[s.SquadPlayerId];
						return iv.EnterMinute <= minute && minute <= iv.LeaveMinute;
					})
					.ToList();

				SquadPlayer scorer;
				if (_random.Next(0, 100) > 95 && onFieldConceding.Any())
				{
					gType = GoalType.OwnGoal;
					scorer = onFieldConceding[_random.Next(onFieldConceding.Count)];
				}
				else if (onFieldScorers.Any())
				{
					scorer = onFieldScorers[_random.Next(onFieldScorers.Count)];
				}
				else
				{
					scorer = scoringOutfieldActive[_random.Next(scoringOutfieldActive.Count)];
					var iv = pitchIntervals[scorer.SquadPlayerId];
					minute = (short)_random.Next(iv.EnterMinute, iv.LeaveMinute + 1);
				}

				SquadPlayer? assister = null;
				if (gType == GoalType.Normal)
				{
					var potentialAssisters = scoringTeam
						.Where(s => s.SquadPlayerId != scorer.SquadPlayerId &&
									pitchIntervals.TryGetValue(s.SquadPlayerId, out var iv) &&
									iv.EnterMinute <= minute && minute <= iv.LeaveMinute)
						.ToList();
					if (potentialAssisters.Any())
					{
						assister = potentialAssisters[_random.Next(potentialAssisters.Count)];
					}
				}

				_context.Goals.Add(new Goal
				{
					ScorerSquadPlayerId = scorer.SquadPlayerId,
					AssisterSquadPlayerId = assister?.SquadPlayerId,
					GoalType = gType,
					Minute = minute,
					AddedMinute = null
				});
			}
		}

		private void GenerateSubstitutionsForTeam(
			List<SquadPlayer> squad,
			int maxMinute,
			int? excludedSquadPlayerId,
			Dictionary<int, (int EnterMinute, int LeaveMinute)> pitchIntervals)
		{
			var starters = squad
				.Where(s => s.MatchPlayerType == MatchPlayerType.Starting &&
							s.MatchPosition != MatchPosition.GK &&
							s.SquadPlayerId != excludedSquadPlayerId)
				.ToList();
			var subs = squad
				.Where(s => s.MatchPlayerType == MatchPlayerType.Substitute &&
							s.MatchPosition != MatchPosition.GK &&
							s.SquadPlayerId != excludedSquadPlayerId)
				.ToList();

			int subLimit = Math.Min(_random.Next(1, 4), Math.Min(starters.Count, subs.Count));
			int upperSubMin = Math.Max(46, Math.Min(88, maxMinute));

			for (int i = 0; i < subLimit; i++)
			{
				short subMinute = (short)_random.Next(46, upperSubMin + 1);

				_context.Substitutions.Add(new Substitution
				{
					SubbedOnSquadPlayerId = subs[i].SquadPlayerId,
					SubbedOffSquadPlayerId = starters[i].SquadPlayerId,
					Minute = subMinute,
					AddedMinute = null
				});

				pitchIntervals[starters[i].SquadPlayerId] = (1, Math.Max(1, subMinute - 1));
				pitchIntervals[subs[i].SquadPlayerId] = (subMinute < maxMinute ? subMinute + 1 : subMinute, maxMinute);
			}
		}

		private void GenerateCardsConsistent(
			List<SquadPlayer> allPlayers,
			int maxMinute,
			SquadPlayer? forcedRedCardPlayer,
			Dictionary<int, (int EnterMinute, int LeaveMinute)> pitchIntervals)
		{
			var cardedPlayers = new HashSet<int>();

			if (forcedRedCardPlayer != null && pitchIntervals.TryGetValue(forcedRedCardPlayer.SquadPlayerId, out var forcedInterval))
			{
				int minRedMinute = Math.Min(55, Math.Max(forcedInterval.EnterMinute, maxMinute));
				int maxRedMinute = Math.Min(86, Math.Max(minRedMinute, forcedInterval.LeaveMinute));
				short redMinute = (short)_random.Next(minRedMinute, maxRedMinute + 1);

				_context.Cards.Add(new Card
				{
					ReceiverSquadPlayerId = forcedRedCardPlayer.SquadPlayerId,
					CardType = CardType.Red,
					Minute = redMinute,
					AddedMinute = null,
					Reason = "Агресивна поведінка"
				});

				cardedPlayers.Add(forcedRedCardPlayer.SquadPlayerId);
				pitchIntervals[forcedRedCardPlayer.SquadPlayerId] = (forcedInterval.EnterMinute, Math.Max(forcedInterval.EnterMinute, redMinute - 1));
			}

			var onFieldCandidates = allPlayers
				.Where(p => pitchIntervals.ContainsKey(p.SquadPlayerId) && !cardedPlayers.Contains(p.SquadPlayerId))
				.OrderBy(_ => _random.Next())
				.ToList();

			int cardsCount = Math.Min(_random.Next(1, 5), onFieldCandidates.Count);

			for (int i = 0; i < cardsCount; i++)
			{
				var player = onFieldCandidates[i];
				var iv = pitchIntervals[player.SquadPlayerId];
				if (iv.EnterMinute > iv.LeaveMinute) continue;

				_context.Cards.Add(new Card
				{
					ReceiverSquadPlayerId = player.SquadPlayerId,
					CardType = CardType.Yellow,
					Minute = (short)_random.Next(iv.EnterMinute, iv.LeaveMinute + 1),
					AddedMinute = null,
					Reason = "Грубий фол"
				});
				cardedPlayers.Add(player.SquadPlayerId);
			}
		}
	}
}