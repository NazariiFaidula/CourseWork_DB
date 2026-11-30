using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ADO.Helpers
{
	public static class DbExceptionHelper
	{
		public static string ExtractErrorMessage(Exception ex, string fallbackMessage = "Помилка при збереженні даних у базі даних")
		{
			PostgresException? pgEx = FindPostgresException(ex);
			if (pgEx == null)
			{
				return $"{fallbackMessage}: {ex.Message}";
			}

			// Помилка з тригера БД (RAISE EXCEPTION)
			if (pgEx.SqlState == PostgresErrorCodes.RaiseException && !string.IsNullOrWhiteSpace(pgEx.MessageText))
			{
				return pgEx.MessageText;
			}

			// Порушення унікальності (23505)
			if (pgEx.SqlState == PostgresErrorCodes.UniqueViolation)
			{
				return pgEx.ConstraintName switch
				{
					"idx_accounts_email_lower" => "Користувач з таким Email вже існує",
					"idx_clubs_name_unique_active" => "Клуб з такою назвою вже існує",
					"clubs_coach_id_key" => "Цей тренер вже закріплений за іншим клубом",
					"idx_stadiums_name_unique_active" => "Стадіон з такою назвою вже існує у цьому місті та країні",
					"leagues_name_date_start_date_end_key" => "Ліга з такою назвою та датами проведення вже існує",
					"leagues_logo_photo_key" => "Такий логотип ліги вже використовується",
					"players_photo_key" => "Таке фото гравця вже використовується",
					"squadplayers_player_id_match_id_key" => "Гравець вже заявлений на цей матч",
					"squadplayers_match_id_club_id_shirt_number_key" => "Гравці однієї команди не можуть мати однаковий ігровий номер у матчі",
					"idx_one_captain_per_team" => "У команді може бути лише один капітан на матч",
					"idx_one_main_goalkeeper_per_team" => "У стартовому складі команди може бути лише один основний воротар",
					"idx_one_open_transfer_window" => "Вже існує відкрите трансферне вікно",
					"idx_unique_active_auction_per_window" => "Для цього гравця вже існує активний або незакритий аукціон у поточному трансферному вікні",
					"matchstatushistory_match_id_match_status_key" => "Цей статус матчу вже зафіксовано в історії",
					"transferauctionstatushistory_transfer_auction_id_status_key" => "Цей статус аукціону вже зафіксовано в історії",
					_ => $"Порушення унікальності даних: {pgEx.MessageText}"
				};
			}

			// Порушення CHECK constraint (23514)
			if (pgEx.SqlState == PostgresErrorCodes.CheckViolation)
			{
				return $"Порушено обмеження цілісності даних у БД: {pgEx.ConstraintName ?? pgEx.MessageText}";
			}

			// Порушення зовнішнього ключа (23503)
			if (pgEx.SqlState == PostgresErrorCodes.ForeignKeyViolation)
			{
				return $"Операція неможлива через зв'язки з іншими записами у БД: {pgEx.ConstraintName ?? pgEx.MessageText}";
			}

			return $"{fallbackMessage}: {pgEx.MessageText}";
		}

		private static PostgresException? FindPostgresException(Exception? ex)
		{
			while (ex != null)
			{
				if (ex is PostgresException pgEx)
				{
					return pgEx;
				}
				ex = ex.InnerException;
			}
			return null;
		}
	}
}
