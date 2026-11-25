using ADO.Models;
using ADO.DTO;

namespace ADO.Repositories
{
	public struct Result<T>
	{
		public readonly T? Entity;
		public readonly string? ErrorMessage;

		private Result(T? entity, string? errorMessage)
		{
			Entity = entity;
			ErrorMessage = errorMessage;
		}

		public static Result<T> Ok(T entity)
		{
			return new Result<T>(entity, null);
		}

		public static Result<T> Error(string errorMessage)
		{
			return new Result<T>(default(T), errorMessage);
		}
	}
}
