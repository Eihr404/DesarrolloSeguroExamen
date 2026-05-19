using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace Microservicios.Alojamiento.API.Controllers;

[ApiController]
[Route("api/lab-vulnerable")]
public class LaboratorioVulnerableController : ControllerBase
{
    private readonly IConfiguration _configuration;
    private readonly IHttpClientFactory _httpClientFactory;

    public LaboratorioVulnerableController(
        IConfiguration configuration,
        IHttpClientFactory httpClientFactory)
    {
        _configuration = configuration;
        _httpClientFactory = httpClientFactory;
    }

    private string GetConnectionString()
    {
        return _configuration.GetConnectionString("PostgresConnection")
               ?? throw new InvalidOperationException("No existe la cadena de conexión.");
    }

    [HttpGet("estado-db")]
    public async Task<IActionResult> EstadoDb()
    {
        await using var connection = new NpgsqlConnection(GetConnectionString());
        await connection.OpenAsync();

        var command = new NpgsqlCommand(
            "SELECT id, nombre, email, rol, token_interno FROM lab_perfil_usuario WHERE id = 1",
            connection
        );

        await using var reader = await command.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
        {
            return NotFound("No existe el usuario de laboratorio.");
        }

        return Ok(new
        {
            id = reader.GetInt32(0),
            nombre = reader.GetString(1),
            email = reader.GetString(2),
            rol = reader.GetString(3),
            tokenInterno = reader.GetString(4)
        });
    }

    [HttpGet("debug/config")]
    public IActionResult DebugConfig()
    {
        return Ok(new
        {
            mensaje = "Endpoint inseguro: expone configuración sensible",
            connectionString = _configuration.GetConnectionString("PostgresConnection"),
            jwtSecret = _configuration["JwtSettings:SecretKey"]
        });
    }

    [HttpPost("cambiar-email-csrf")]
    public async Task<IActionResult> CambiarEmailCsrf([FromForm] string nuevoEmail)
    {
        await using var connection = new NpgsqlConnection(GetConnectionString());
        await connection.OpenAsync();

        var command = new NpgsqlCommand(
            "UPDATE lab_perfil_usuario SET email = @nuevoEmail WHERE id = 1",
            connection
        );

        command.Parameters.AddWithValue("@nuevoEmail", nuevoEmail);
        var filasAfectadas = await command.ExecuteNonQueryAsync();

        return Ok(new
        {
            mensaje = "Email modificado sin defensa CSRF",
            nuevoEmail,
            filasAfectadas
        });
    }

    [HttpGet("cambiar-email-get")]
    public async Task<IActionResult> CambiarEmailGet([FromQuery] string nuevoEmail)
    {
        await using var connection = new NpgsqlConnection(GetConnectionString());
        await connection.OpenAsync();

        var command = new NpgsqlCommand(
            "UPDATE lab_perfil_usuario SET email = @nuevoEmail WHERE id = 1",
            connection
        );

        command.Parameters.AddWithValue("@nuevoEmail", nuevoEmail);
        var filasAfectadas = await command.ExecuteNonQueryAsync();

        return Ok(new
        {
            mensaje = "Email modificado mediante método GET",
            nuevoEmail,
            filasAfectadas
        });
    }

    [HttpGet("consultar-url")]
    public async Task<IActionResult> ConsultarUrl([FromQuery] string url)
    {
        try
        {
            var httpClient = _httpClientFactory.CreateClient();
            var respuesta = await httpClient.GetStringAsync(url);

            return Ok(new
            {
                mensaje = "El servidor consultó una URL controlada por el usuario",
                urlConsultada = url,
                contenido = respuesta
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new
            {
                mensaje = "Error al consultar la URL",
                urlConsultada = url,
                error = ex.Message
            });
        }
    }

    [HttpGet("admin-interno/cambiar-rol")]
    public async Task<IActionResult> CambiarRolInterno([FromQuery] string nuevoRol)
    {
        await using var connection = new NpgsqlConnection(GetConnectionString());
        await connection.OpenAsync();

        var command = new NpgsqlCommand(
            "UPDATE lab_perfil_usuario SET rol = @nuevoRol WHERE id = 1",
            connection
        );

        command.Parameters.AddWithValue("@nuevoRol", nuevoRol);
        var filasAfectadas = await command.ExecuteNonQueryAsync();

        return Ok(new
        {
            mensaje = "Rol modificado desde endpoint interno simulado",
            nuevoRol,
            filasAfectadas
        });
    }
}