namespace ADO.Helpers
{
	public static class ImageUrlHelper
	{
		public static string? ResolveImageUrl(string scheme, string host, string subFolder, string? fileName, string defaultFileName)
		{
			string webRootPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
			string folderPath = Path.Combine("images", subFolder);
			string? resolvedFileName = null;

			if (!string.IsNullOrEmpty(fileName))
			{
				string physicalPath = Path.Combine(webRootPath, folderPath, fileName);
				if (File.Exists(physicalPath))
				{
					resolvedFileName = fileName;
				}
			}

			if (resolvedFileName == null && !string.IsNullOrEmpty(defaultFileName))
			{
				string defaultPhysicalPath = Path.Combine(webRootPath, folderPath, defaultFileName);
				if (File.Exists(defaultPhysicalPath))
				{
					resolvedFileName = defaultFileName;
				}
			}

			return resolvedFileName != null
				? $"{scheme}://{host}/images/{subFolder}/{resolvedFileName}"
				: null;
		}
	}
}
