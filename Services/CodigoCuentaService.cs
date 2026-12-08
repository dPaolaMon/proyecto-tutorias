using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;
using tutorias.Models;

namespace tutorias.Services
{
    /// <summary>
    /// Valida los códigos de 6 dígitos enviados por correo, con límite de intentos fallidos.
    /// </summary>
    public class CodigoCuentaService : ICodigoCuentaService
    {
        // Las validaciones van de una en una para que peticiones simultáneas no rebasen el límite de intentos.
        private static readonly SemaphoreSlim Turno = new(1, 1);

        // El código de Identity no permite fijar su vigencia, así que la de recuperación se controla aquí.
        // Se guarda en memoria la huella del último código: pedir otro anula el anterior
        // y, si la app se reinicia, hay que pedir uno nuevo.
        private static readonly TimeSpan VigenciaRecuperacion = TimeSpan.FromMinutes(5);

        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IMemoryCache _cache;

        public CodigoCuentaService(UserManager<ApplicationUser> userManager, IMemoryCache cache)
        {
            _userManager = userManager;
            _cache = cache;
        }

        public async Task<string> GenerarCodigoRecuperacionAsync(ApplicationUser user)
        {
            var codigo = await _userManager.GeneratePasswordResetTokenAsync(user);
            _cache.Set(Clave(user), Huella(codigo), VigenciaRecuperacion);
            return codigo;
        }

        public async Task<bool> ConfirmarCorreoAsync(string correo, string codigo)
        {
            var resultado = await ValidarAsync(correo, cuentaConfirmada: false,
                user => _userManager.ConfirmEmailAsync(user, Limpiar(codigo)));
            return resultado.Succeeded;
        }

        public Task<IdentityResult> RestablecerContrasenaAsync(string correo, string codigo, string contrasena)
            => ValidarAsync(correo, cuentaConfirmada: true,
                async user =>
                {
                    if (!_cache.TryGetValue(Clave(user), out string? huella) || huella != Huella(Limpiar(codigo)))
                    {
                        return IdentityResult.Failed(_userManager.ErrorDescriber.InvalidToken());
                    }

                    var resultado = await _userManager.ResetPasswordAsync(user, Limpiar(codigo), contrasena);
                    if (resultado.Succeeded) _cache.Remove(Clave(user));
                    return resultado;
                });

        private async Task<IdentityResult> ValidarAsync(
            string correo, bool cuentaConfirmada, Func<ApplicationUser, Task<IdentityResult>> operacion)
        {
            // El mismo error para cuenta inexistente, bloqueada o código incorrecto: no revela qué cuentas existen.
            var codigoInvalido = IdentityResult.Failed(_userManager.ErrorDescriber.InvalidToken());

            await Turno.WaitAsync();
            try
            {
                var user = await _userManager.FindByEmailAsync(correo.Trim().ToLowerInvariant());
                if (user == null || user.EmailConfirmed != cuentaConfirmada || await _userManager.IsLockedOutAsync(user))
                {
                    return codigoInvalido;
                }

                var resultado = await operacion(user);
                if (resultado.Succeeded)
                {
                    await _userManager.ResetAccessFailedCountAsync(user);
                    await _userManager.SetLockoutEndDateAsync(user, null);
                }
                else if (resultado.Errors.Any(e => e.Code == codigoInvalido.Errors.First().Code))
                {
                    if (!user.LockoutEnabled) await _userManager.SetLockoutEnabledAsync(user, true);
                    await _userManager.AccessFailedAsync(user);
                }

                return resultado;
            }
            finally
            {
                Turno.Release();
            }
        }

        private static string Clave(ApplicationUser user) => $"recuperacion:{user.Id}";

        private static string Huella(string codigo) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(codigo)));

        private static string Limpiar(string codigo)
            => string.IsNullOrEmpty(codigo)
                ? string.Empty
                : new string(codigo.Where(char.IsDigit).ToArray());
    }
}
