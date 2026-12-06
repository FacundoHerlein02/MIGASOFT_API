using ApiWeb.Contracts.Seguridad;
using ApiWeb.Extensions;
using ApiWeb.Presenters.Seguridad;
using BizSeguridad.Commands;
using BizSeguridad.UseCases;
using Microsoft.AspNetCore.Mvc;

namespace ApiWeb.Controllers.Seguridad;

/// <summary>
/// ABM de los usuarios del sistema con sus grupos y sus excepciones de permisos. Solo orquesta: las reglas
/// (SISTEMA, autobaja, último administrador) están en los casos de uso.
/// </summary>
[Route("MIGASOFT/usuarios")]
[ApiController]
public class UsuariosController(
    GetUsuarioUseCase getUsuarioUseCase,
    BrowseUsuariosUseCase browseUsuariosUseCase,
    GetPermisosUsuarioUseCase getPermisosUsuarioUseCase,
    AddUsuarioUseCase addUsuarioUseCase,
    UpdateUsuarioUseCase updateUsuarioUseCase,
    DeleteUsuarioUseCase deleteUsuarioUseCase) : ControllerBase
{
    /// <summary>Devuelve un usuario con sus grupos y sus excepciones.</summary>
    [HttpGet("{id:int}", Name = "GetUsuario")]
    public async Task<ActionResult> Get([FromRoute] int id, CancellationToken ct)
    {
        var resultado = await getUsuarioUseCase.ExecuteAsync(id, ct);
        return resultado.ToActionResult(UsuarioPresenter.Present, "Usuario encontrado.");
    }

    /// <summary>Busca usuarios activos e inactivos por nombre de usuario, nombre o apellido.</summary>
    /// <param name="q">Texto a buscar (mínimo 2 caracteres).</param>
    /// <param name="limite">Cantidad máxima de resultados (hasta 100).</param>
    [HttpGet("buscar", Name = "SearchUsuarios")]
    public async Task<ActionResult> Search([FromQuery] string? q, [FromQuery] int limite, CancellationToken ct)
    {
        var resultado = await browseUsuariosUseCase.ExecuteAsync(new BusquedaUsuariosCommand(q ?? string.Empty, limite), ct);
        return resultado.ToActionResult(UsuarioPresenter.PresentResumenes, "Usuarios encontrados.");
    }

    /// <summary>Todo el catálogo de permisos visto desde el usuario: si lo termina teniendo y de dónde le viene.</summary>
    [HttpGet("{id:int}/permisos", Name = "ListPermisosUsuario")]
    public async Task<ActionResult> ListPermisos([FromRoute] int id, CancellationToken ct)
    {
        var resultado = await getPermisosUsuarioUseCase.ExecuteAsync(id, ct);
        return resultado.ToActionResult(UsuarioPresenter.PresentPermisos, "Permisos del usuario.");
    }

    /// <summary>Da de alta un usuario sin clave: no puede ingresar hasta que se le asigne una temporal.</summary>
    [HttpPost(Name = "AddUsuario")]
    public async Task<ActionResult> Add([FromBody] AddUsuarioRequest request, CancellationToken ct)
    {
        var resultado = await addUsuarioUseCase.ExecuteAsync(request.ToCommand(), ct);
        return resultado.ToCreatedResult("GetUsuario", u => new { id = u.Id }, UsuarioPresenter.Present, "Usuario creado.");
    }

    /// <summary>
    /// Deja el usuario con el estado enviado: datos, activo, grupos y excepciones (lo que no viene se quita).
    /// Desactivarlo le cierra las sesiones.
    /// </summary>
    [HttpPut("{id:int}", Name = "UpdateUsuario")]
    public async Task<ActionResult> Update([FromRoute] int id, [FromBody] UpdateUsuarioRequest request, CancellationToken ct)
    {
        var resultado = await updateUsuarioUseCase.ExecuteAsync(request.ToCommand(id), ct);
        return resultado.ToActionResult(UsuarioPresenter.Present, "Usuario actualizado.");
    }

    /// <summary>Da de baja (lógica) un usuario y le cierra las sesiones. Su nombre de usuario no se reutiliza.</summary>
    /// <param name="id">Id del usuario.</param>
    /// <param name="userId">Usuario que da la baja.</param>
    /// <param name="rowVersion">Versión que vino en el GET, en base64 y codificada para la URL.</param>
    [HttpDelete("{id:int}", Name = "DeleteUsuario")]
    public async Task<ActionResult> Delete(
        [FromRoute] int id, [FromQuery] int userId, [FromQuery] byte[]? rowVersion, CancellationToken ct)
    {
        var resultado = await deleteUsuarioUseCase.ExecuteAsync(new BajaUsuarioCommand(userId, id, rowVersion ?? []), ct);
        return resultado.ToActionResult("Usuario dado de baja.");
    }
}
