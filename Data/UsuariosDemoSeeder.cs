using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using tutorias.Models;

namespace tutorias.Data
{
    /// <summary>
    /// Carga los usuarios de demostración de Data/Seeds/usuarios_demo.json.
    /// La contraseña de cada cuenta es su propio correo, así que solo debe activarse en un ambiente de demo.
    /// No modifica las cuentas ni los perfiles que ya existen.
    /// </summary>
    public static class UsuariosDemoSeeder
    {
        public static async Task SeedAsync(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            ILogger logger)
        {
            var ruta = Path.Combine(AppContext.BaseDirectory, "Data", "Seeds", "usuarios_demo.json");
            if (!File.Exists(ruta))
            {
                logger.LogWarning("No se encontró el archivo de usuarios de demostración: {Ruta}", ruta);
                return;
            }

            var usuarios = JsonSerializer.Deserialize<List<UsuarioDemoDto>>(
                await File.ReadAllTextAsync(ruta),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();

            var carreras = await context.Carreras.ToDictionaryAsync(c => c.Clave, c => c.Id);
            var materias = (await context.Materias.ToListAsync())
                .GroupBy(m => m.Clave)
                .ToDictionary(g => g.Key, g => g.First().Id);

            var creados = 0;
            var tutorIds = new List<string>();
            var alumnoIds = new List<string>();
            foreach (var dto in usuarios)
            {
                var user = await userManager.FindByEmailAsync(dto.Correo);
                if (user == null)
                {
                    if (await context.Users.AnyAsync(u => u.Boleta == dto.Boleta))
                    {
                        logger.LogWarning("Usuario de demostración {Correo} omitido: la boleta ya está registrada.", dto.Correo);
                        continue;
                    }

                    user = new ApplicationUser
                    {
                        UserName = dto.Correo,
                        Email = dto.Correo,
                        EmailConfirmed = true,
                        Nombre = dto.Nombre,
                        ApellidoPaterno = dto.ApellidoPaterno,
                        ApellidoMaterno = dto.ApellidoMaterno,
                        Boleta = dto.Boleta,
                        CarreraId = dto.Carrera == null ? null : carreras[dto.Carrera],
                        Semestre = dto.Semestre,
                        Academia = dto.Academia,
                        TipoTutor = Enum.Parse<TipoTutor>(dto.TipoTutor),
                        PerfilCompleto = true,
                        Activo = true
                    };

                    var resultado = await userManager.CreateAsync(user, dto.Correo);
                    if (resultado.Succeeded)
                    {
                        resultado = await userManager.AddToRolesAsync(user, dto.Roles);
                    }

                    if (!resultado.Succeeded)
                    {
                        logger.LogError("No se pudo crear el usuario de demostración {Correo}: {Errores}",
                            dto.Correo, string.Join("; ", resultado.Errors.Select(e => e.Description)));
                        continue;
                    }

                    creados++;
                }

                if (dto.PerfilTutor != null && !await context.TutoresPerfiles.AnyAsync(p => p.UserId == user.Id))
                {
                    context.TutoresPerfiles.Add(CrearPerfil(user.Id, dto.PerfilTutor, materias));
                    await context.SaveChangesAsync();
                }

                if (dto.PerfilTutor != null)
                {
                    tutorIds.Add(user.Id);
                }

                if (dto.Roles.Contains("Alumno"))
                {
                    alumnoIds.Add(user.Id);
                }
            }

            logger.LogInformation("Usuarios de demostración creados: {Creados} de {Total}.", creados, usuarios.Count);

            await AsistenciasDemoSeeder.SeedAsync(context, tutorIds, alumnoIds, logger);
        }

        private static TutorPerfil CrearPerfil(string userId, PerfilDemoDto dto, IReadOnlyDictionary<string, int> materias)
        {
            return new TutorPerfil
            {
                UserId = userId,
                Biografia = dto.Biografia,
                EsPublico = true,
                MateriasImpartidas = dto.Materias
                    .Select(clave => new TutorMateria { MateriaId = materias[clave] })
                    .ToList(),
                Horarios = dto.Horarios
                    .Select(h => new TutorHorario
                    {
                        DiaSemana = (DiaSemana)h.Dia,
                        HoraInicio = TimeSpan.Parse(h.Inicio, CultureInfo.InvariantCulture),
                        HoraFin = TimeSpan.Parse(h.Fin, CultureInfo.InvariantCulture),
                        Lugar = h.Lugar,
                        MateriaId = materias[h.Materia],
                        Activo = true
                    })
                    .ToList()
            };
        }

        private sealed record UsuarioDemoDto(
            string Nombre, string ApellidoPaterno, string ApellidoMaterno, string Correo, string Boleta,
            List<string> Roles, string TipoTutor, string? Carrera, int? Semestre, string? Academia,
            PerfilDemoDto? PerfilTutor);

        private sealed record PerfilDemoDto(string Biografia, List<string> Materias, List<HorarioDemoDto> Horarios);

        private sealed record HorarioDemoDto(int Dia, string Inicio, string Fin, string Lugar, string Materia);
    }
}
