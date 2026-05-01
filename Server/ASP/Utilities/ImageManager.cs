namespace ASP.Utilities
{
	public static class ImageManager
	{
		public static async Task<string> SaveImageAsync(IFormFile imageFile, string folder)
		{
			// Використовуємо чистий Path.Combine без зайвих слешів у рядках
			string uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", folder);

			if (!Directory.Exists(uploadsFolder))
				Directory.CreateDirectory(uploadsFolder);

			string uniqueFileName = Guid.NewGuid().ToString() + "_" + imageFile.FileName;
			string filePath = Path.Combine(uploadsFolder, uniqueFileName);

			using (var fileStream = new FileStream(filePath, FileMode.Create))
			{
				await imageFile.CopyToAsync(fileStream);
			}

			return uniqueFileName;
		}
	}
}
