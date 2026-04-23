using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace ASP.JWT
{
	public static class JWTManager
	{
		public static string JWT_ISSUER_KEY { get; private set; }

		public static void InitializeEnvironmentFile()
		{
			string envPath = Path.Combine(Directory.GetCurrentDirectory(), ".env");
			if (File.Exists(envPath))
			{
				foreach (var line in File.ReadAllLines(envPath))
				{
					string[] parts = line.Split('=', 2);
					Environment.SetEnvironmentVariable(parts[0].Trim(), parts[1].Trim());
				}
			}

			JWT_ISSUER_KEY = Environment.GetEnvironmentVariable("JWT_ISSUER_KEY")!;
		}

		public static string GenerateToken(string email, string role)
		{
			List<Claim> claims = new List<Claim>
			{
				new Claim(ClaimTypes.Email, email),
				new Claim(ClaimTypes.Role, role),
				new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
			};

			SymmetricSecurityKey key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JWT_ISSUER_KEY));
			SigningCredentials creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

			JwtSecurityToken token = new JwtSecurityToken(
				claims: claims,
				expires: DateTime.UtcNow.AddHours(2),
				signingCredentials: creds
			);

			return new JwtSecurityTokenHandler().WriteToken(token);
		}

		public static bool CheckToken(string token)
		{
			JwtSecurityTokenHandler handler = new JwtSecurityTokenHandler();
			
			JwtSecurityToken jwtToken = handler.ReadJwtToken(token);

			return jwtToken.ValidTo > DateTime.UtcNow;
		}
	}
}
