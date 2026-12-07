using Microsoft.AspNetCore.Identity;
using tutorias.Models;

namespace tutorias.Services
{
    public interface ICodigoCuentaService
    {
        Task<bool> ConfirmarCorreoAsync(string correo, string codigo);
        Task<string> GenerarCodigoRecuperacionAsync(ApplicationUser user);
        Task<IdentityResult> RestablecerContrasenaAsync(string correo, string codigo, string contrasena);
    }
}
