using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using SistemaHipotecario.Models;

namespace SistemaHipotecario.Services;

/// <summary>Error de comunicación o de negocio con la API.</summary>
public class ApiException : Exception
{
    public int Status { get; }

    /// <summary>true cuando el backend no responde (red / caído).</summary>
    public bool SinConexion => Status == 0;

    public ApiException(string mensaje, int status = 0, Exception? interno = null)
        : base(mensaje, interno)
    {
        Status = status;
    }
}

/// <summary>
/// Cliente HTTP único contra la API REST del sistema hipotecario.
/// BaseUrl es la única constante de conexión de toda la aplicación.
/// </summary>
public class ApiClient
{
    public const string BaseUrl = "http://localhost:8081/api";

    public static readonly JsonSerializerOptions Opciones = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly HttpClient _http = new()
    {
        BaseAddress = new Uri(BaseUrl),
        Timeout = TimeSpan.FromSeconds(15)
    };

    public Task<T> GetAsync<T>(string path) => EnviarAsync<T>(HttpMethod.Get, path, null);

    public Task<T> PostAsync<T>(string path, object? cuerpo) =>
        EnviarAsync<T>(HttpMethod.Post, path, cuerpo);

    public Task<T> PatchAsync<T>(string path, object? cuerpo) =>
        EnviarAsync<T>(new HttpMethod("PATCH"), path, cuerpo);

    private async Task<T> EnviarAsync<T>(HttpMethod metodo, string path, object? cuerpo)
    {
        try
        {
            // Se concatena contra BaseUrl para no perder el prefijo "/api"
            // (una ruta que inicia con "/" anularía la ruta base de BaseAddress).
            var uri = BaseUrl.TrimEnd('/') + "/" + path.TrimStart('/');
            using var request = new HttpRequestMessage(metodo, uri);
            if (cuerpo != null || metodo != HttpMethod.Get)
            {
                var json = cuerpo == null ? "{}" : JsonSerializer.Serialize(cuerpo, Opciones);
                request.Content = new StringContent(json, Encoding.UTF8, "application/json");
            }

            using var respuesta = await _http.SendAsync(request);
            var texto = await respuesta.Content.ReadAsStringAsync();

            if (!respuesta.IsSuccessStatusCode)
                throw new ApiException(MensajeError(texto, respuesta.StatusCode), (int)respuesta.StatusCode);

            if (string.IsNullOrWhiteSpace(texto))
                return default!;

            var resultado = JsonSerializer.Deserialize<T>(texto, Opciones);
            if (resultado == null)
                throw new ApiException("La API devolvió una respuesta vacía.", (int)respuesta.StatusCode);

            return resultado;
        }
        catch (ApiException)
        {
            throw;
        }
        catch (HttpRequestException ex)
        {
            throw new ApiException(MensajeConexion(), 0, ex);
        }
        catch (TaskCanceledException ex)
        {
            // Timeout: el backend no respondió a tiempo.
            throw new ApiException(MensajeConexion(), 0, ex);
        }
        catch (JsonException ex)
        {
            // No es un problema de red: no debe activar el banner de conexión.
            throw new ApiException("No se pudo interpretar la respuesta de la API.", -1, ex);
        }
    }

    private static string MensajeError(string cuerpo, HttpStatusCode status)
    {
        try
        {
            var error = JsonSerializer.Deserialize<ApiError>(cuerpo, Opciones);
            if (!string.IsNullOrWhiteSpace(error?.Error))
                return error.Error!;
        }
        catch (JsonException)
        {
            // Se ignora: se usa el mensaje genérico.
        }

        return $"Error {(int)status} al consultar la API.";
    }

    public static string MensajeConexion() =>
        $"No se pudo conectar con la API en {BaseUrl}";
}
