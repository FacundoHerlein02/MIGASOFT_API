using System.Net;
using System.Text.Json;

namespace TestsIntegracion.Infraestructura;

/// <summary>Status y cuerpo de una respuesta de la API. ToString muestra los dos para que un assert fallido explique qué volvió.</summary>
public sealed record RespuestaApi(HttpStatusCode Status, JsonElement Cuerpo, Uri? Ubicacion = null)
{
    public JsonElement Data => Cuerpo.GetProperty("data");

    /// <summary>Códigos de error de ApiResponse.errors (vacío si la respuesta no trae errores).</summary>
    public IReadOnlyList<string> Codigos =>
        Cuerpo.ValueKind == JsonValueKind.Object && Cuerpo.TryGetProperty("errors", out var errores)
            && errores.ValueKind == JsonValueKind.Array
            ? [.. errores.EnumerateArray().Select(e => e.GetProperty("code").GetString()!)]
            : [];

    public string RowVersion => Data.GetProperty("rowVersion").GetString()!;

    public int Id => Data.GetProperty("id").GetInt32();

    /// <summary>Ruta relativa del header Location (lo trae un 201 Created), lista para pedirla con Api.GetAsync.</summary>
    public string RutaCreada => Ubicacion.ShouldNotBeNull(ToString()).AbsolutePath.TrimStart('/');

    /// <summary>Exige el status y, si se pasan, exactamente esos códigos de error en ese orden.</summary>
    public RespuestaApi Debe(HttpStatusCode status, params string[] codigos)
    {
        Status.ShouldBe(status, ToString());
        if (codigos.Length > 0)
            Codigos.ShouldBe(codigos, ToString());
        return this;
    }

    public override string ToString()
    {
        var texto = Cuerpo.ValueKind == JsonValueKind.Undefined ? string.Empty : Cuerpo.GetRawText();
        return $"[{(int)Status}] {(texto.Length > 600 ? texto[..600] + "…" : texto)}";
    }
}
