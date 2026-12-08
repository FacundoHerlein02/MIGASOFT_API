using ApiWeb.Contracts.Seguridad;
using ApiWeb.Validators.Seguridad;
using BizCore.Results;
using BizSeguridad.Commands;
using BizSeguridad.Domain;
using BizSeguridad.QueryResults;
using BizSeguridad.UseCases;

namespace ApiWeb.Consola;

/// <summary>
/// Comandos de mantenimiento que se corren en el servidor con el mismo ejecutable (<c>ApiWeb crear-admin ...</c>): no
/// levantan el servidor web. La clave temporal se escribe una sola vez en la salida y nunca pasa por el log. La frontera
/// de confianza es el acceso al servidor: quien puede correr el ejecutable ahí ya llega a la base.
/// </summary>
public static class ComandosConsola
{
    public const string CrearAdmin = "crear-admin";
    public const string ResetearClave = "resetear-clave";

    // Códigos de salida del proceso.
    public const int Ok = 0;
    public const int Fallo = 1;
    public const int UsoIncorrecto = 2;

    public static readonly string Ayuda = $"""
        Uso:
          ApiWeb {CrearAdmin} <usuario> <nombre> <apellido>
              Crea el primer administrador (solo si no hay ninguno activo), en el grupo ADMINISTRADORES.
          ApiWeb {ResetearClave} <usuario>
              Le genera una clave temporal al usuario, lo desbloquea y le cierra todas las sesiones.
        La clave temporal se muestra una sola vez y hay que cambiarla al ingresar.
        Un nombre o apellido con espacios va entre comillas: "María José".
        """;

    /// <summary>El primer argumento pide un comando de consola: la app lo corre y sale, sin levantar el servidor web.</summary>
    public static bool EsComando(string[] args) => args is [CrearAdmin or ResetearClave, ..];

    /// <summary>
    /// Corre el comando de <paramref name="args"/> en su propio scope y devuelve el código de salida. El resultado va a
    /// <paramref name="salida"/>; los errores y la ayuda, a <paramref name="errores"/>.
    /// </summary>
    public static async Task<int> EjecutarAsync(
        string[] args, IServiceProvider servicios, TextWriter salida, TextWriter errores, CancellationToken ct)
    {
        await using var scope = servicios.CreateAsyncScope();
        var origen = OrigenConsola.Describir($"{Environment.UserDomainName}\\{Environment.UserName}", Environment.MachineName);

        switch (args)
        {
            case [CrearAdmin, var usuario, var nombre, var apellido]:
                var pedido = new AddUsuarioRequest
                {
                    NombreUsuario = usuario,
                    Nombre = nombre,
                    Apellido = apellido
                };
                // Las mismas reglas de forma que el alta por la API.
                var validacion = await new AddUsuarioRequestValidator().ValidateAsync(pedido, ct);
                if (!validacion.IsValid)
                {
                    foreach (var error in validacion.Errors)
                        await errores.WriteLineAsync(error.ErrorMessage);
                    return UsoIncorrecto;
                }

                var alta = await scope.ServiceProvider.GetRequiredService<AddAdministradorInicialUseCase>()
                    .ExecuteAsync(new AltaAdministradorInicialCommand(usuario, nombre, apellido, origen), ct);
                return await InformarAsync(alta, $"Administrador {usuario} creado.", salida, errores);

            case [ResetearClave, var usuario]:
                var reseteo = await scope.ServiceProvider.GetRequiredService<AddReseteoClaveConsolaUseCase>()
                    .ExecuteAsync(usuario, origen, ct);
                return await InformarAsync(reseteo,
                    $"Clave de {usuario} reseteada: quedó desbloqueado y se le cerraron todas las sesiones.", salida, errores);

            default:
                await errores.WriteLineAsync(Ayuda);
                return UsoIncorrecto;
        }
    }

    private static async Task<int> InformarAsync(
        Result<ClaveTemporal> resultado, string hecho, TextWriter salida, TextWriter errores)
    {
        if (!resultado.IsSuccess)
        {
            foreach (var error in resultado.Errors)
                await errores.WriteLineAsync($"Error {error.Code}: {error.Message}");
            return Fallo;
        }

        await salida.WriteLineAsync(hecho);
        await salida.WriteLineAsync($"Clave temporal: {resultado.Value!.Clave}");
        await salida.WriteLineAsync("Se muestra una sola vez: pasásela al usuario. La tiene que cambiar al ingresar.");
        return Ok;
    }
}
