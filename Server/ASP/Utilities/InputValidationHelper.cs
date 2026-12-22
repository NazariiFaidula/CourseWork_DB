using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;

namespace ASP.Utilities
{
	public static class InputValidationHelper
	{
		public const long MaxImageSizeBytes = 2 * 1024 * 1024;

		private static readonly Regex ClubNameRegex = new(@"^[А-Яа-яІіЇїЄєҐґ0-9 '-]+$", RegexOptions.Compiled);
		private static readonly Regex FacilityOrLeagueNameRegex = new(@"^[А-Яа-яІіЇїЄєҐґ0-9 '/-]+$", RegexOptions.Compiled);
		private static readonly Regex PersonNameRegex = new(@"^[А-Яа-яІіЇїЄєҐґ '-]+$", RegexOptions.Compiled);
		private static readonly Regex EmailRegex = new(@"^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$", RegexOptions.Compiled);
		private static readonly Regex PasswordRegex = new(@"^(?=.*[A-Za-z])(?=.*\d)(?=.*[\W_]).{8,64}$", RegexOptions.Compiled);
		private static readonly byte[] PngMagicBytes = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

		public static string? ValidateClubName(string? name)
		{
			string trimmed = name?.Trim() ?? string.Empty;
			if (trimmed.Length < 3 || trimmed.Length > 50)
				return "Довжина назви клубу має бути від 3 до 50 символів";

			if (!ClubNameRegex.IsMatch(trimmed))
				return "Назву клубу введено некоректно (латиниця заборонена)";

			return null;
		}

		public static string? ValidateStadiumName(string? name)
		{
			string trimmed = name?.Trim() ?? string.Empty;
			if (trimmed.Length < 3 || trimmed.Length > 50)
				return "Довжина назви стадіону має бути від 3 до 50 символів";

			if (!FacilityOrLeagueNameRegex.IsMatch(trimmed))
				return "Назву стадіону введено некоректно (латиниця заборонена)";

			return null;
		}

		public static string? ValidateLeagueName(string? name)
		{
			string trimmed = name?.Trim() ?? string.Empty;
			if (trimmed.Length < 3 || trimmed.Length > 50)
				return "Довжина назви ліги має бути від 3 до 50 символів";

			if (!FacilityOrLeagueNameRegex.IsMatch(trimmed))
				return "Назву ліги введено некоректно (латиниця заборонена)";

			return null;
		}

		public static string? ValidatePersonName(string? value, string emptyError, string lengthError, string formatError, int minLen = 3, int maxLen = 50)
		{
			string trimmed = value?.Trim() ?? string.Empty;
			if (string.IsNullOrEmpty(trimmed))
				return emptyError;

			if (trimmed.Length < minLen || trimmed.Length > maxLen)
				return lengthError;

			if (!PersonNameRegex.IsMatch(trimmed))
				return formatError;

			return null;
		}

		public static string? ValidateEmail(string? email)
		{
			string trimmed = email?.Trim() ?? string.Empty;
			if (trimmed.Length < 3 || trimmed.Length > 254)
				return "Довжина e-mail має бути від 3 до 254 символів";

			if (!EmailRegex.IsMatch(trimmed))
				return "E-mail введено некоректно";

			return null;
		}

		public static string? ValidatePassword(string? password)
		{
			if (string.IsNullOrEmpty(password) || password.Length < 8 || password.Length > 64)
				return "Довжина пароля має бути від 8 до 64 символів";

			if (!PasswordRegex.IsMatch(password))
				return "Пароль повинен містити латинські літери, цифри та спецсимволи";

			return null;
		}

		public static string? ValidatePngFile(IFormFile? file)
		{
			if (file == null || file.Length <= 0)
				return "Файл зображення не може бути порожнім";

			if (file.Length > MaxImageSizeBytes)
				return "Файл занадто великий! Максимальний розмір — 2 МБ";

			string extension = Path.GetExtension(file.FileName);
			if (!string.Equals(extension, ".png", StringComparison.OrdinalIgnoreCase))
				return "Дозволено завантажувати лише зображення формату PNG (.png)";

			if (!string.IsNullOrWhiteSpace(file.ContentType) &&
				!string.Equals(file.ContentType, "image/png", StringComparison.OrdinalIgnoreCase))
			{
				return "Некоректний MIME-тип файлу: дозволено лише image/png";
			}

			Span<byte> header = stackalloc byte[PngMagicBytes.Length];
			using Stream stream = file.OpenReadStream();
			int bytesRead = stream.Read(header);
			if (bytesRead < PngMagicBytes.Length || !header.SequenceEqual(PngMagicBytes))
				return "Файл не є дійсним PNG-зображенням";

			return null;
		}
	}
}
