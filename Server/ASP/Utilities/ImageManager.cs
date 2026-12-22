namespace ASP.Utilities
{
	public static class ImageManager
	{
		public static async Task<string> SaveImageAsync(IFormFile imageFile, string folder)
		{
			string? pngError = InputValidationHelper.ValidatePngFile(imageFile);
			if (pngError != null)
			{
				throw new InvalidOperationException(pngError);
			}

			string uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", folder);

			if (!Directory.Exists(uploadsFolder))
				Directory.CreateDirectory(uploadsFolder);

			string safeFileName = Path.GetFileName(imageFile.FileName);
			string uniqueFileName = Guid.NewGuid().ToString() + "_" + safeFileName;
			string filePath = Path.Combine(uploadsFolder, uniqueFileName);

			using (var fileStream = new FileStream(filePath, FileMode.Create))
			{
				await imageFile.CopyToAsync(fileStream);
			}

			return uniqueFileName;
		}
	}
}
