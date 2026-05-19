using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace Microservicios.Alojamiento.API.Controllers;

[ApiController]
[Route("api/lab-seguro")]
public class LaboratorioSeguroController : ControllerBase
{
    private readonly IConfiguration _configuration;
    private readonly IHttpClientFactory _httpClientFactory;

    public LaboratorioSeguroController(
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
            "SELECT id, nombre, email, rol FROM lab_perfil_usuario WHERE id = 1",
            connection
        );

        await using var reader = await command.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
        {
            return NotFound(new
            {
                mensaje = "No existe el usuario de laboratorio."
            });
        }

        return Ok(new
        {
            id = reader.GetInt32(0),
            nombre = reader.GetString(1),
            email = reader.GetString(2),
            rol = reader.GetString(3)
        });
    }

    [HttpGet("diagnostico/configuracion")]
    public IActionResult DiagnosticoConfiguracion()
    {
        var connectionString = _configuration.GetConnectionString("PostgresConnection");
        var jwtSecret = _configuration["JwtSettings:SecretKey"];

        return Ok(new
        {
            mensaje = "Configuración cargada correctamente",
            baseDatosConfigurada = !string.IsNullOrWhiteSpace(connectionString),
            jwtConfigurado = !string.IsNullOrWhiteSpace(jwtSecret),
            ambiente = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
        });
    }

    [HttpPost("cambiar-email")]
    public async Task<IActionResult> CambiarEmailSeguro([FromBody] CambiarEmailRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.NuevoEmail) || !request.NuevoEmail.Contains("@"))
        {
            return BadRequest(new
            {
                mensaje = "Email inválido."
            });
        }

        await using var connection = new NpgsqlConnection(GetConnectionString());
        await connection.OpenAsync();

        var command = new NpgsqlCommand(
            "UPDATE lab_perfil_usuario SET email = @nuevoEmail WHERE id = 1",
            connection
        );

        command.Parameters.AddWithValue("@nuevoEmail", request.NuevoEmail);

        var filasAfectadas = await command.ExecuteNonQueryAsync();

        return Ok(new
        {
            mensaje = "Email actualizado mediante endpoint seguro.",
            nuevoEmail = request.NuevoEmail,
            filasAfectadas
        });
    }

    [HttpGet("consultar-servicio")]
    public async Task<IActionResult> ConsultarServicio([FromQuery] string servicio)
    {
        var serviciosPermitidos = new Dictionary<string, string>
        {
            {
                "estado",
                "https://localhost:44304/api/lab-seguro/estado-db"
            }
        };

        if (!serviciosPermitidos.ContainsKey(servicio))
        {
            return BadRequest(new
            {
                mensaje = "Servicio no permitido. Solo se pueden consultar servicios definidos en la lista blanca."
            });
        }

        try
        {
            var httpClient = _httpClientFactory.CreateClient();
            var respuesta = await httpClient.GetStringAsync(serviciosPermitidos[servicio]);

            return Ok(new
            {
                mensaje = "Servicio consultado desde lista blanca.",
                servicio,
                contenido = respuesta
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new
            {
                mensaje = "No se pudo consultar el servicio permitido.",
                error = ex.Message
            });
        }
    }
}

public class CambiarEmailRequest
{
    public string NuevoEmail { get; set; } = string.Empty;
}