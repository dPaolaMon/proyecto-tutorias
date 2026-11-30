using Microsoft.EntityFrameworkCore;
using tutorias.Helpers;
using tutorias.Models;

namespace tutorias.Data
{
    /// <summary>
    /// Genera el historial de demostración (sesiones, asistencias y calificaciones) de los tutores de demostración.
    /// Cubre las semanas anteriores a la fecha actual, según los horarios de cada tutor.
    /// Los tutores que ya tienen alguna sesión no se modifican.
    /// </summary>
    public static class AsistenciasDemoSeeder
    {
        private const int Semanas = 6;
        private const int CupoDocente = 10;

        private static readonly string[] ComentariosBuenos =
        {
            "Explicó con mucha claridad.",
            "Resolvió todas mis dudas.",
            "Los ejemplos me ayudaron bastante.",
            "Muy buena disposición para ayudar.",
            "Ahora entiendo mejor el tema."
        };

        private static readonly string[] ComentariosBajos =
        {
            "La explicación fue muy rápida.",
            "No alcanzamos a resolver mis dudas.",
            "La sesión empezó tarde.",
            "Faltaron ejemplos prácticos."
        };

        public static async Task SeedAsync(
            ApplicationDbContext context,
            IReadOnlyList<string> tutorIds,
            IReadOnlyList<string> alumnoIds,
            ILogger logger)
        {
            // Semilla fija: los datos generados son los mismos en cada ambiente
            var azar = new Random(271);
            var hoy = TimeHelper.TodayMexico;
            var ocupados = new HashSet<(string AlumnoId, DateTime Inicio)>();
            var total = 0;

            for (var indice = 0; indice < tutorIds.Count; indice++)
            {
                var tutorId = tutorIds[indice];
                if (await context.SesionesTutoria.AnyAsync(s => s.TutorId == tutorId))
                {
                    continue;
                }

                var perfil = await context.TutoresPerfiles
                    .Include(p => p.User)
                    .Include(p => p.Horarios)
                        .ThenInclude(h => h.Materia)
                    .FirstOrDefaultAsync(p => p.UserId == tutorId);
                if (perfil?.User == null)
                {
                    continue;
                }

                // Uno de cada diez tutores recibe calificaciones bajas, para mostrar las alertas de atención
                var calificacionBaja = indice % 10 == 6;
                var esDocente = perfil.User.TipoTutor != TipoTutor.AlumnoTutor;
                var calificaciones = new List<int>();

                for (var dias = Semanas * 7; dias >= 1; dias--)
                {
                    var fecha = hoy.AddDays(-dias);
                    foreach (var horario in perfil.Horarios.Where(h => h.Activo && (int)h.DiaSemana == (int)fecha.DayOfWeek))
                    {
                        if (horario.Materia == null)
                        {
                            continue;
                        }

                        var sesion = CrearSesion(tutorId, esDocente, horario, horario.Materia, fecha);
                        var inicioUtc = TimeHelper.GetRangoUtcDia(fecha).InicioUtc + horario.HoraInicio;
                        var asistentes = alumnoIds
                            .Where(id => id != tutorId && !ocupados.Contains((id, sesion.FechaHoraInicio)))
                            .OrderBy(_ => azar.Next())
                            .Take(azar.Next(2, esDocente ? CupoDocente : 8))
                            .ToList();

                        foreach (var alumnoId in asistentes)
                        {
                            ocupados.Add((alumnoId, sesion.FechaHoraInicio));
                            var asistencia = CrearAsistencia(alumnoId, inicioUtc, calificacionBaja, azar);
                            if (asistencia.CalificacionEncuesta.HasValue)
                            {
                                calificaciones.Add(asistencia.CalificacionEncuesta.Value);
                            }

                            sesion.Asistencias.Add(asistencia);
                            total++;
                        }

                        context.SesionesTutoria.Add(sesion);
                    }
                }

                perfil.ReputacionPromedio = calificaciones.Count > 0 ? Math.Round(calificaciones.Average(), 2) : 0.0;
                await context.SaveChangesAsync();
            }

            logger.LogInformation("Asistencias de demostración creadas: {Total}.", total);
        }

        private static SesionTutoria CrearSesion(
            string tutorId, bool esDocente, TutorHorario horario, Materia materia, DateTime fecha)
        {
            return new SesionTutoria
            {
                Titulo = $"Tutoría de {materia.Nombre}",
                MateriaId = materia.Id,
                TutorId = tutorId,
                TipoTutoria = esDocente ? TipoTutoria.IndividualDocente : TipoTutoria.EntrePares,
                FechaHoraInicio = fecha.Add(horario.HoraInicio),
                FechaHoraFin = fecha.Add(horario.HoraFin),
                Lugar = horario.Lugar,
                CapacidadMaxima = esDocente ? CupoDocente : 0,
                Activa = true
            };
        }

        private static Asistencia CrearAsistencia(string alumnoId, DateTime inicioUtc, bool calificacionBaja, Random azar)
        {
            var registro = inicioUtc.AddMinutes(azar.Next(0, 20));
            var porQr = azar.Next(100) < 80;
            var confirmada = porQr || azar.Next(100) < 85;
            int? calificacion = confirmada && azar.Next(100) < 75
                ? (calificacionBaja ? azar.Next(1, 4) : azar.Next(100) < 90 ? azar.Next(4, 6) : 3)
                : null;
            var comentarios = calificacion <= 3 ? ComentariosBajos : ComentariosBuenos;

            return new Asistencia
            {
                AlumnoId = alumnoId,
                FechaHoraRegistro = registro,
                Metodo = porQr ? MetodoAsistencia.CodigoQR : MetodoAsistencia.ManualSignalR,
                Confirmada = confirmada,
                FechaHoraConfirmacion = confirmada ? registro.AddMinutes(azar.Next(1, 10)) : null,
                CalificacionEncuesta = calificacion,
                ComentarioEncuesta = calificacion.HasValue && azar.Next(100) < 50
                    ? comentarios[azar.Next(comentarios.Length)]
                    : null
            };
        }
    }
}
