using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using TokenyRefresh.Models;
using TokenyRefresh.Utils;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly SqliteDbService _dbService;

    public AuthController(SqliteDbService dbService)
    {
        _dbService = dbService;
    }

    [HttpPost("login")]
    public IActionResult Login([FromBody] LoginRequest model, string? DeviceID = "")
    {
        using var connection = _dbService.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, PasswordHash FROM Users WHERE UPPER(Username) = UPPER(@Username);";
        command.Parameters.AddWithValue("@Username", model.Username);

        using var reader = command.ExecuteReader();
        if (!reader.Read()) return Unauthorized("Credenciales inválidas.");

        var userId = reader.GetInt32(0);
        var storedPasswordHash = reader.GetString(1);

        if (!BCrypt.Net.BCrypt.Verify(model.Password, storedPasswordHash))
            return Unauthorized("Credenciales inválidas.");

        // Generar tokens
        var accessToken = Generador.GenerateAccessToken(new User { Id = userId, Username = model.Username });
        var refreshToken = Generador.GenerateRefreshToken();

        var expiryDate = DateTime.UtcNow.AddMinutes(15);    //tiempo minimo para renovar el refresh token
        var maxExpiryDate = DateTime.UtcNow.AddHours(12);   //tiempo total de vida del refresh token

        // Guardar refresh token junto con el access token
        using var insertCommand = connection.CreateCommand();
        insertCommand.CommandText = @"
            INSERT INTO RefreshTokens 
            (Token, UserId, TokenType, AccessToken, ExpiryDate, MaxExpiryDate, Revoked, CreatedAt)
            VALUES (@Token, @UserId, 'Refresh', @AccessToken, @ExpiryDate, @MaxExpiryDate, 0, datetime('now'));";
        insertCommand.Parameters.AddWithValue("@Token", refreshToken);
        insertCommand.Parameters.AddWithValue("@UserId", userId);
        insertCommand.Parameters.AddWithValue("@AccessToken", accessToken);
        insertCommand.Parameters.AddWithValue("@ExpiryDate", expiryDate);
        insertCommand.Parameters.AddWithValue("@MaxExpiryDate", maxExpiryDate);
        insertCommand.ExecuteNonQuery();

        // Guardar cookies HttpOnly
        Response.Cookies.Append("accessToken", accessToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.None,
            Expires = expiryDate
        });

        Response.Cookies.Append("refreshToken", refreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.None,
            Expires = maxExpiryDate
        });

        return Ok(new { message = "Login OK" });
    }

    [HttpPost("refresh")]
    public IActionResult Refresh(string DeviceID = "")
    {
        var oldRefreshToken = Request.Cookies["refreshToken"];
        if (string.IsNullOrEmpty(oldRefreshToken))
            return BadRequest("Refresh token missing.");

        using var connection = _dbService.GetConnection();

        // Validar token existente y no revocado
        using var command = connection.CreateCommand();
        command.CommandText = @"
            SELECT UserId, MaxExpiryDate, ExpiryDate, AccessToken
            FROM RefreshTokens 
            WHERE Token = @Token AND TokenType = 'Refresh' AND Revoked = 0;";
        command.Parameters.AddWithValue("@Token", oldRefreshToken);

        using var reader = command.ExecuteReader();
        if (!reader.Read())
            return BadRequest("Invalid or expired refresh token.");

        var userId = reader.GetInt32(0);
        var maxExpiryDate = reader.GetDateTime(1);
        var currentAccessExpiry = reader.GetDateTime(2);
        var currentAccessToken = reader.GetString(3);
        reader.Close();

        if (maxExpiryDate < DateTime.UtcNow)
            return BadRequest("Session expired. Please login again.");

        // Obtener usuario
        using var userCommand = connection.CreateCommand();
        userCommand.CommandText = "SELECT Id, Username FROM Users WHERE Id = @UserId;";
        userCommand.Parameters.AddWithValue("@UserId", userId);
        using var userReader = userCommand.ExecuteReader();
        if (!userReader.Read()) return NotFound("User not found.");
        var user = new User { Id = userReader.GetInt32(0), Username = userReader.GetString(1) };
        userReader.Close();


        // Verificar si al access token le faltan más de 60s para expirar, Devuelve el mismo token
        /*Se comenta para dejarlos rotativos, así no expiren se renuevan.
        var now = DateTime.UtcNow;
        if ((currentAccessExpiry - now).TotalSeconds > 60)
        {
            // Todavía válido → devolvemos el mismo sin regenerar
            return Ok(new
            {
                AccessToken = currentAccessToken,
                RefreshToken = oldRefreshToken,
                RefreshExpiry = currentAccessExpiry,
                RefreshMaxExpiry = maxExpiryDate
            });
        }
        */

        // Generar nuevos tokens
        var newAccessToken = Generador.GenerateAccessToken(user);
        var newRefreshToken = Generador.GenerateRefreshToken();
        var newExpiryDate = DateTime.UtcNow.AddMinutes(15); //tiempo minimo para renovar el refresh token

        // Insertar nuevo refresh token con el access token
        using var insertCommand = connection.CreateCommand();
        insertCommand.CommandText = @"
            INSERT INTO RefreshTokens
            (Token, UserId, TokenType, AccessToken, ExpiryDate, MaxExpiryDate, Revoked, CreatedAt)
            VALUES (@Token, @UserId, 'Refresh', @AccessToken, @ExpiryDate, @MaxExpiryDate, 0, datetime('now'));";
        insertCommand.Parameters.AddWithValue("@Token", newRefreshToken);
        insertCommand.Parameters.AddWithValue("@UserId", userId);
        insertCommand.Parameters.AddWithValue("@AccessToken", newAccessToken);
        insertCommand.Parameters.AddWithValue("@ExpiryDate", newExpiryDate);
        insertCommand.Parameters.AddWithValue("@MaxExpiryDate", maxExpiryDate);
        insertCommand.ExecuteNonQuery();

        // Revocar token viejo
        using var revokeCommand = connection.CreateCommand();
        revokeCommand.CommandText = "UPDATE RefreshTokens SET Revoked = 1 WHERE Token = @Token;";
        revokeCommand.Parameters.AddWithValue("@Token", oldRefreshToken);
        revokeCommand.ExecuteNonQuery();

        // Actualizar cookie
        Response.Cookies.Append("refreshToken", newRefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Expires = newExpiryDate
        });

        return Ok(new
        {
            AccessToken = newAccessToken,
            RefreshToken = newRefreshToken,
            RefreshExpiry = newExpiryDate,
            RefreshMaxExpiry = maxExpiryDate
        });
    }

    [HttpPost("logout")]
    public IActionResult Logout(string DeviceID = "")
    {
        var refreshToken = Request.Cookies["refreshToken"];
        if (!string.IsNullOrEmpty(refreshToken))
        {
            using var connection = _dbService.GetConnection();
            using var command = connection.CreateCommand();
            command.CommandText = "UPDATE RefreshTokens SET Revoked = 1 WHERE Token = @Token;";
            command.Parameters.AddWithValue("@Token", refreshToken);
            command.ExecuteNonQuery();
        }

        Response.Cookies.Delete("accessToken");
        Response.Cookies.Delete("refreshToken");

        return Ok();
    }

    [HttpPost("register")]
    public IActionResult Register([FromBody] RegisterRequest model, string DeviceID = "")
    {
        using var connection = _dbService.GetConnection();
        using var checkUserCommand = connection.CreateCommand();
        checkUserCommand.CommandText = "SELECT Id FROM Users WHERE UPPER(Username) = UPPER(@Username);";
        checkUserCommand.Parameters.AddWithValue("@Username", model.Username);

        using var reader = checkUserCommand.ExecuteReader();
        if (reader.Read()) return BadRequest("El nombre de usuario ya existe.");

        var hashedPassword = Security.HashPassword(model.Password);

        using var insertCommand = connection.CreateCommand();
        insertCommand.CommandText = "INSERT INTO Users (Username, PasswordHash) VALUES (@Username, @PasswordHash);";
        insertCommand.Parameters.AddWithValue("@Username", model.Username);
        insertCommand.Parameters.AddWithValue("@PasswordHash", hashedPassword);

        try
        {
            insertCommand.ExecuteNonQuery();
            return Ok("Usuario registrado con éxito.");
        }
        catch
        {
            return StatusCode(500, "Error al registrar el usuario.");
        }
    }

    [Authorize]
    [HttpGet("protected")]
    public IActionResult GetProtectedData(string DeviceID = "")
    {
        return Ok(new { message = "Acceso concedido. Esta es información protegida." });
    }

    [HttpGet("status")]
    public IActionResult Status(string DeviceID = "")
    {
        var token = Request.Cookies["accessToken"];
        bool authenticated = false;
        string username = null;

        if (!string.IsNullOrEmpty(token))
        {
            var handler = new JwtSecurityTokenHandler();
            try
            {
                var jwtToken = handler.ReadJwtToken(token);
                if (jwtToken.ValidTo > DateTime.UtcNow)
                {
                    authenticated = true;
                    username = jwtToken.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Name)?.Value;
                }
            }
            catch { }
        }

        return Ok(new { authenticated, username });
    }

    [HttpGet("datos")]
    [Authorize] // solo accesible con token válido
    public IActionResult GetDatos(string DeviceID = "")
    {
        var datos = new List<object>
        {
            new { Id = 1, Nombre = "Elemento A" },
            new { Id = 2, Nombre = "Elemento B" },
            new { Id = 3, Nombre = "Elemento C" }
        };

        return Ok(datos);
    }

}
