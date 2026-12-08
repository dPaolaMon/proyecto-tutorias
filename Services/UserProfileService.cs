using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using tutorias.Data;
using tutorias.Helpers;
using tutorias.Models;
using tutorias.Models.ViewModels;

namespace tutorias.Services
{
    public class UserProfileService : IUserProfileService
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _environment;

        private static readonly string[] AllowedImageExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
        private const long MaxImageSizeBytes = 2 * 1024 * 1024; // 2MB

        public UserProfileService(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment environment)
        {
            _context = context;
            _userManager = userManager;
            _environment = environment;
        }

        public async Task<List<Carrera>> GetCarrerasAsync()
        {
            return await _context.Carreras
                .OrderBy(c => c.Nombre)
                .ToListAsync();
        }

        public async Task<SelectList> GetCarrerasSelectListAsync(int? selectedId = null)
        {
            var carreras = await GetCarrerasAsync();
            return new SelectList(carreras, "Id", "Nombre", selectedId);
        }

        public SelectList GetSemestresSelectList(int? selectedSemestre = null)
        {
            var semestres = Enumerable.Range(
                AccountValidationHelper.SemestreMinimo,
                AccountValidationHelper.SemestreMaximo - AccountValidationHelper.SemestreMinimo + 1)
                .Select(i => new { Valor = i, Texto = $"{i}° Semestre" })
                .ToList();

            return new SelectList(semestres, "Valor", "Texto", selectedSemestre);
        }

        public async Task<ProfileViewModel?> GetProfileAsync(ApplicationUser user)
        {
            if (user == null) return null;

            await _context.Entry(user).Reference(u => u.Carrera).LoadAsync();
            var roles = await _userManager.GetRolesAsync(user);

            return new ProfileViewModel
            {
                Id             = user.Id,
                Nombre         = user.Nombre,
                ApellidoPaterno = user.ApellidoPaterno,
                ApellidoMaterno = user.ApellidoMaterno,
                NombreCompleto = user.NombreCompleto,
                Boleta         = user.Boleta,
                Email          = user.Email ?? string.Empty,
                CarreraNombre  = user.Carrera?.Nombre,
                Academia       = user.Academia,
                Semestre       = user.Semestre,
                FotoUrl        = user.FotoUrl,
                TipoTutor      = user.TipoTutor,
                Roles          = roles,
                PerfilCompleto = user.PerfilCompleto,
                Activo         = user.Activo,
                FechaBaja      = user.FechaBaja,
                MotivoBaja     = user.MotivoBaja
            };
        }

        public async Task<EditProfileViewModel?> GetEditProfileAsync(ApplicationUser user)
        {
            if (user == null) return null;

            var roles = await _userManager.GetRolesAsync(user);

            return new EditProfileViewModel
            {
                Nombre         = user.Nombre,
                ApellidoPaterno = user.ApellidoPaterno,
                ApellidoMaterno = user.ApellidoMaterno,
                Boleta         = user.Boleta,
                Email          = user.Email ?? string.Empty, // Solo lectura en vista
                CarreraId      = user.CarreraId,
                Academia       = user.Academia,
                Semestre       = user.Semestre,
                FotoUrlActual  = user.FotoUrl,
                EsDocente      = roles.Contains("Docente")
            };
        }

        public async Task<(bool Succeeded, string? Field, string? ErrorMessage)> UpdateProfileAsync(
            ApplicationUser user,
            EditProfileViewModel model)
        {
            if (user == null)
            {
                return (false, null, "El usuario no fue encontrado.");
            }

            var nombreNormalizado = AccountValidationHelper.NormalizarEspacios(model.Nombre);
            var apellidoPaternoNormalizado = AccountValidationHelper.NormalizarEspacios(model.ApellidoPaterno);
            var apellidoMaternoNormalizado = AccountValidationHelper.NormalizarEspacios(model.ApellidoMaterno);

            if (nombreNormalizado.Length < 2)
            {
                return (false, "Nombre", "El nombre debe tener entre 2 y 100 caracteres.");
            }
            if (apellidoPaternoNormalizado.Length < 2)
            {
                return (false, "ApellidoPaterno", "El apellido paterno debe tener entre 2 y 100 caracteres.");
            }
            if (apellidoMaternoNormalizado.Length < 2)
            {
                return (false, "ApellidoMaterno", "El apellido materno debe tener entre 2 y 100 caracteres.");
            }

            var boletaTrimmed = model.Boleta.Trim();
            if (!boletaTrimmed.All(char.IsDigit))
            {
                return (false, "Boleta", "La boleta o número de empleado solo debe contener dígitos numéricos.");
            }

            var boletaOcupada = await _context.Users.AnyAsync(u => u.Boleta == boletaTrimmed && u.Id != user.Id);
            if (boletaOcupada)
            {
                return (false, "Boleta", "La boleta o número de empleado ingresado ya está registrado por otro usuario.");
            }

            // REGLA: El correo es estrictamente inmutable; no se altera Email ni UserName
            user.Nombre = nombreNormalizado;
            user.ApellidoPaterno = apellidoPaternoNormalizado;
            user.ApellidoMaterno = apellidoMaternoNormalizado;
            user.Boleta = boletaTrimmed;

            if (model.EsDocente)
            {
                if (string.IsNullOrWhiteSpace(model.Academia))
                {
                    return (false, "Academia", "Debe ingresar el nombre de su academia.");
                }
                if (!AccountValidationHelper.EsAcademiaValida(model.Academia))
                {
                    return (false, "Academia", AccountValidationHelper.AcademiaErrorMessage);
                }
                user.Academia = AccountValidationHelper.NormalizarEspacios(model.Academia);
                user.CarreraId = null;
                user.Semestre = null;
            }
            else
            {
                if (!model.CarreraId.HasValue || !await _context.Carreras.AnyAsync(c => c.Id == model.CarreraId.Value))
                {
                    return (false, "CarreraId", "La carrera seleccionada no existe en el catálogo institucional.");
                }
                user.CarreraId = model.CarreraId;
                user.Semestre = model.Semestre;
                user.Academia = null;
            }

            if (model.Foto != null)
            {
                var (saved, fotoUrl, error) = await SaveProfileImageAsync(model.Foto);
                if (!saved)
                {
                    return (false, "Foto", error);
                }
                user.FotoUrl = fotoUrl;
            }

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                var errorMsg = string.Join("; ", result.Errors.Select(e => e.Description));
                return (false, null, errorMsg);
            }

            return (true, null, null);
        }

        public async Task<(bool Succeeded, string? Field, string? ErrorMessage)> CompleteProfileAsync(
            ApplicationUser user,
            CompleteProfileViewModel model)
        {
            if (user == null)
            {
                return (false, null, "El usuario no fue encontrado.");
            }

            if (model.EsDocente)
            {
                if (string.IsNullOrWhiteSpace(model.Academia))
                {
                    return (false, "Academia", "Debe ingresar el nombre de su academia.");
                }
                if (!AccountValidationHelper.EsAcademiaValida(model.Academia))
                {
                    return (false, "Academia", AccountValidationHelper.AcademiaErrorMessage);
                }
                user.Academia = AccountValidationHelper.NormalizarEspacios(model.Academia);
                user.CarreraId = null;
                user.Semestre = null;
            }
            else
            {
                if (!model.CarreraId.HasValue || !await _context.Carreras.AnyAsync(c => c.Id == model.CarreraId.Value))
                {
                    return (false, "CarreraId", "La carrera seleccionada no existe en el catálogo institucional.");
                }
                user.CarreraId = model.CarreraId;
                user.Semestre = model.Semestre;
                user.Academia = null;
            }
            user.PerfilCompleto = true;

            if (model.Foto != null)
            {
                var (saved, fotoUrl, error) = await SaveProfileImageAsync(model.Foto);
                if (!saved)
                {
                    return (false, "Foto", error);
                }
                user.FotoUrl = fotoUrl;
            }

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                var errorMsg = string.Join("; ", result.Errors.Select(e => e.Description));
                return (false, null, errorMsg);
            }

            return (true, null, null);
        }

        public async Task<(bool Succeeded, string? ErrorMessage)> LogicalDeleteUserAsync(
            ApplicationUser user,
            string? motivoBaja)
        {
            if (user == null)
            {
                return (false, "El usuario no fue encontrado.");
            }

            user.Activo = false;
            user.FechaBaja = DateTime.UtcNow;
            user.MotivoBaja = string.IsNullOrWhiteSpace(motivoBaja)
                ? "Baja de cuenta solicitada por el usuario"
                : motivoBaja.Trim();

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                var errorMsg = string.Join("; ", result.Errors.Select(e => e.Description));
                return (false, errorMsg);
            }

            return (true, null);
        }

        public async Task<(bool Succeeded, string? ErrorMessage)> ReactivateUserAsync(ApplicationUser user)
        {
            if (user == null)
            {
                return (false, "El usuario no fue encontrado.");
            }

            user.Activo = true;
            user.FechaBaja = null;
            user.MotivoBaja = null;

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                var errorMsg = string.Join("; ", result.Errors.Select(e => e.Description));
                return (false, errorMsg);
            }

            return (true, null);
        }

        private async Task<(bool Success, string? Url, string? Error)> SaveProfileImageAsync(IFormFile file)
        {
            if (file.Length == 0)
            {
                return (false, null, "El archivo seleccionado está vacío. Elige una imagen válida.");
            }

            if (file.Length > MaxImageSizeBytes)
            {
                return (false, null, "La imagen no debe superar los 2 MB.");
            }

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedImageExtensions.Contains(extension))
            {
                return (false, null, "Formato de imagen inválido. Solo se admiten archivos JPG, PNG o WEBP.");
            }

            if (!await EsImagenValidaAsync(file, extension))
            {
                return (false, null, "El archivo seleccionado no es una imagen válida (JPG, PNG o WEBP).");
            }

            var uploadDir = Path.Combine(_environment.WebRootPath, "uploads", "perfiles");
            if (!Directory.Exists(uploadDir))
            {
                Directory.CreateDirectory(uploadDir);
            }

            var uniqueFileName = $"{Guid.NewGuid():N}{extension}";
            var filePath = Path.Combine(uploadDir, uniqueFileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            return (true, $"/uploads/perfiles/{uniqueFileName}", null);
        }

        private static async Task<bool> EsImagenValidaAsync(IFormFile file, string extension)
        {
            var contentType = (file.ContentType ?? string.Empty).Trim().ToLowerInvariant();
            var contentTypeValido = extension switch
            {
                ".jpg" or ".jpeg" => contentType is "image/jpeg" or "image/pjpeg",
                ".png" => contentType == "image/png",
                ".webp" => contentType == "image/webp",
                _ => false
            };

            if (!contentTypeValido)
            {
                return false;
            }

            var header = new byte[12];
            var totalLeido = 0;
            await using (var stream = file.OpenReadStream())
            {
                while (totalLeido < header.Length)
                {
                    var leido = await stream.ReadAsync(header.AsMemory(totalLeido, header.Length - totalLeido));
                    if (leido == 0) break;
                    totalLeido += leido;
                }
            }

            return extension switch
            {
                ".jpg" or ".jpeg" => totalLeido >= 3
                    && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
                ".png" => totalLeido >= 8
                    && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47
                    && header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A,
                ".webp" => totalLeido >= 12
                    && header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46
                    && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50,
                _ => false
            };
        }
    }
}
