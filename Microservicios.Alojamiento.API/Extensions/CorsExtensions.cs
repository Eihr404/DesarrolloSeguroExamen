namespace Microservicios.Alojamiento.API.Extensions;

public static class CorsExtensions
{
    public static void AddCorsExtension(this IServiceCollection services)
    {
        services.AddCors(options =>
        {
            options.AddPolicy("AllowAll", builder =>
            {
                builder.WithOrigins("https://localhost:44304", "http://localhost:3000")
                       .WithMethods("GET", "POST", "PUT", "DELETE")
                       .WithHeaders("Content-Type", "Authorization");
            });
        });
    }
}