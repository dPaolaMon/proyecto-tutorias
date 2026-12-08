using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using tutorias.Data;
using tutorias.Helpers;
using tutorias.Models;
using tutorias.Models.ViewModels;

namespace tutorias.Services
{
    public class TutorPerfilService : ITutorPerfilService
    {
        private static readonly Regex LugarValidoRegex = new(
            @"^(?=.*[A-Za-zÁÉÍÓÚáéíóúñÑüÜ0-9])[A-Za-zÁÉÍÓÚáéíóúñÑüÜ0-9\s\.\-\/,#()]+$",
            RegexOptions.Compiled);

        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        private readonly INotificacionAutomaticaService _avisos;

        public TutorPerfilService(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            INotificacionAutomaticaService avisos)
        {
            _avisos = avisos;
            _context = context;
            _userManager = userManager;
        }

        public async Task<TutorPerfilViewModel> GetPerfilAsync(string userId)
        {
            var user = await _context.Users
                .Include(u => u.Carrera)
                .Include(u => u.PerfilTutor!)
                    .ThenInclude(p => p.MateriasImpartidas)
                        .ThenInclude(m => m.Materia)
                            .ThenInclude(mat => mat!.Carrera)
                .Include(u => u.PerfilTutor!)
                    .ThenInclude(p => p.Horarios)
                        .ThenInclude(h => h.Materia)
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
            {
                throw new InvalidOperationException("Usuario no encontrado.");
            }

            var esDocente = user.Email != null && user.Email.EndsWith("@ipn.mx") && !user.Email.EndsWith("@alumno.ipn.mx");
            var programaOAcademia = esDocente
                ? (!string.IsNullOrWhiteSpace(user.Academia) ? user.Academia : "Sin academia asignada")
                : (user.Carrera?.Nombre ?? "Sin carrera asignada");

            var modalidadTitulo = user.TipoTutor switch
            {
                TipoTutor.AlumnoTutor => "Alumno Tutor — Tutoría entre Pares",
                TipoTutor.DocenteTutor => "Docente Tutor — Tutoría Individual",
                _ => "Tutor Académico"
            };

            // Asegurar que existe PerfilTutor
            var perfil = user.PerfilTutor;
            if (perfil == null)
            {
                perfil = new TutorPerfil
                {
                    UserId = user.Id,
                    Biografia = null,
                    EsPublico = false,
                    ReputacionPromedio = 0.0
                };
                _context.TutoresPerfiles.Add(perfil);
                await _context.SaveChangesAsync();
            }

            // Cargar materias disponibles
            var queryMaterias = _context.Materias.Include(m => m.Carrera).AsQueryable();
            if (!esDocente && user.CarreraId.HasValue)
            {
                queryMaterias = queryMaterias.Where(m => m.CarreraId == user.CarreraId.Value);
            }

            var materiasDisponibles = await queryMaterias
                .OrderBy(m => m.Semestre)
                .ThenBy(m => m.Nombre)
                .Select(m => new MateriaItemViewModel
                {
                    Id = m.Id,
                    Clave = m.Clave,
                    Nombre = m.Nombre,
                    Semestre = m.Semestre,
                    CarreraNombre = m.Carrera != null ? m.Carrera.Nombre : string.Empty
                })
                .ToListAsync();

            var materiasAsignadas = perfil.MateriasImpartidas
                .Where(tm => tm.Materia != null)
                .OrderBy(tm => tm.Materia!.Semestre)
                .ThenBy(tm => tm.Materia!.Nombre)
                .Select(tm => new MateriaItemViewModel
                {
                    Id = tm.Materia!.Id,
                    Clave = tm.Materia!.Clave,
                    Nombre = tm.Materia!.Nombre,
                    Semestre = tm.Materia!.Semestre,
                    CarreraNombre = tm.Materia!.Carrera != null ? tm.Materia!.Carrera.Nombre : string.Empty
                })
                .ToList();

            var horarios = perfil.Horarios
                .Where(h => h.Activo)
                .OrderBy(h => h.DiaSemana)
                .ThenBy(h => h.HoraInicio)
                .Select(h => new TutorHorarioItemViewModel
                {
                    Id = h.Id,
                    DiaSemana = h.DiaSemana,
                    HoraInicio = h.HoraInicio,
                    HoraFin = h.HoraFin,
                    Lugar = h.Lugar,
                    MateriaId = h.MateriaId,
                    MateriaNombre = h.Materia != null ? h.Materia.Nombre : "Tutoría General",
                    Activo = h.Activo
                })
                .ToList();

            return new TutorPerfilViewModel
            {
                PerfilId = perfil.Id,
                UserId = user.Id,
                NombreCompleto = user.NombreCompleto,
                Boleta = user.Boleta,
                Email = user.Email ?? string.Empty,
                FotoUrl = user.FotoUrl,
                EsDocente = esDocente,
                ProgramaOAcademia = programaOAcademia,
                ModalidadTitulo = modalidadTitulo,
                Biografia = perfil.Biografia,
                EsPublico = perfil.EsPublico,
                ReputacionPromedio = perfil.ReputacionPromedio,
                MateriasSeleccionadasIds = materiasAsignadas.Select(m => m.Id).ToList(),
                MateriasDisponibles = materiasDisponibles,
                MateriasAsignadas = materiasAsignadas,
                Horarios = horarios
            };
        }

        public async Task<(bool Success, string? ErrorMessage)> ActualizarPerfilAsync(string userId, GuardarTutorPerfilInputModel model)
        {
            var perfil = await _context.TutoresPerfiles
                .Include(p => p.MateriasImpartidas)
                .Include(p => p.Horarios)
                .FirstOrDefaultAsync(p => p.UserId == userId);

            if (perfil == null)
            {
                return (false, "Perfil de tutor no encontrado.");
            }

            // Actualizar materias impartidas (mínimo 1, máximo 5)
            var seleccionadas = (model.MateriasSeleccionadasIds ?? new List<int>()).Distinct().ToList();
            if (seleccionadas.Count < 1)
            {
                return (false, "Por favor selecciona al menos una materia para tu perfil académico.");
            }
            if (seleccionadas.Count > 5)
            {
                return (false, "Solo puedes registrar un máximo de 5 materias en tu perfil.");
            }
            if (seleccionadas.Any(id => id <= 0))
            {
                return (false, "Una o más materias seleccionadas no existen en el catálogo institucional.");
            }

            var materiasValidas = await _context.Materias
                .Where(m => seleccionadas.Contains(m.Id))
                .Select(m => m.Id)
                .ToListAsync();

            if (materiasValidas.Count != seleccionadas.Count)
            {
                return (false, "Una o más materias seleccionadas no existen en el catálogo institucional.");
            }

            var biografiaNormalizada = model.Biografia?.Replace("\r\n", "\n").Replace("\r", "\n").Trim();
            if (biografiaNormalizada != null && biografiaNormalizada.Length > 500)
            {
                return (false, "La biografía no puede exceder los 500 caracteres.");
            }

            perfil.Biografia = string.IsNullOrEmpty(biografiaNormalizada) ? null : biografiaNormalizada;
            perfil.EsPublico = model.EsPublico;

            // Remover materias desmarcadas y desactivar los horarios vinculados a ellas
            var aEliminar = perfil.MateriasImpartidas
                .Where(tm => !seleccionadas.Contains(tm.MateriaId))
                .ToList();

            var idsEliminados = aEliminar.Select(tm => tm.MateriaId).ToHashSet();
            foreach (var item in aEliminar)
            {
                _context.TutoresMaterias.Remove(item);
            }

            var horariosDesactivados = Array.Empty<TutorHorario>();
            if (idsEliminados.Count > 0)
            {
                horariosDesactivados = perfil.Horarios
                    .Where(h => h.Activo && h.MateriaId.HasValue && idsEliminados.Contains(h.MateriaId.Value))
                    .ToArray();

                foreach (var horario in horariosDesactivados)
                {
                    horario.Activo = false;
                }
            }

            // Agregar materias nuevas
            var idsActuales = perfil.MateriasImpartidas.Select(tm => tm.MateriaId).ToHashSet();
            foreach (var matId in seleccionadas)
            {
                if (!idsActuales.Contains(matId))
                {
                    _context.TutoresMaterias.Add(new TutorMateria
                    {
                        TutorPerfilId = perfil.Id,
                        MateriaId = matId,
                        FechaAsignacion = DateTime.UtcNow
                    });
                }
            }

            await _context.SaveChangesAsync();
            if (horariosDesactivados.Length > 0)
            {
                await _avisos.HorariosEliminadosAsync(userId, horariosDesactivados);
                return (true, $"Tu perfil académico y materias se han guardado exitosamente. Se desactivaron {horariosDesactivados.Length} horario(s) vinculado(s) a las materias retiradas.");
            }

            return (true, null);
        }

        public async Task<(bool Success, string? ErrorMessage)> GuardarHorarioAsync(string userId, GuardarHorarioInputModel model)
        {
            var perfil = await _context.TutoresPerfiles
                .Include(p => p.Horarios)
                .Include(p => p.MateriasImpartidas)
                .FirstOrDefaultAsync(p => p.UserId == userId);

            if (perfil == null)
            {
                return (false, "Perfil de tutor no encontrado.");
            }

            if (model.DiaSemana is not { } dia || model.HoraInicio is not { } inicio || model.HoraFin is not { } fin)
            {
                return (false, "Completa el día y las horas del horario.");
            }

            // Validaciones de día y rango
            if (dia < DiaSemana.Lunes || dia > DiaSemana.Viernes)
            {
                return (false, "Las tutorías solo pueden programarse de Lunes a Viernes.");
            }

            // Rechazar TimeSpan con días (> 24h), negativos o segundos no nulos antes de comparar
            if (inicio < TimeSpan.Zero || inicio >= TimeSpan.FromHours(24) ||
                fin < TimeSpan.Zero || fin > TimeSpan.FromHours(24) ||
                inicio.Seconds != 0 || fin.Seconds != 0 ||
                inicio.Milliseconds != 0 || fin.Milliseconds != 0)
            {
                return (false, "Las horas deben expresarse en formato HH:mm dentro de un mismo día.");
            }

            var horaMin = TimeSpan.FromHours(7);
            var horaMax = TimeSpan.FromHours(22);

            if (inicio < horaMin || fin > horaMax)
            {
                return (false, "El horario de atención debe ubicarse dentro del rango de 07:00 a 22:00.");
            }

            if (inicio >= fin)
            {
                return (false, "La hora de inicio debe ser anterior a la hora de fin.");
            }

            if (fin - inicio < TimeSpan.FromMinutes(30))
            {
                return (false, "Cada bloque de tutoría debe tener una duración mínima de 30 minutos.");
            }

            var horaInicio = inicio;
            var horaFin = fin;

            var lugarLimpio = model.Lugar?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(lugarLimpio))
            {
                return (false, "Debes especificar el salón o lugar físico asignado.");
            }
            if (lugarLimpio.Length < 3 || lugarLimpio.Length > 100)
            {
                return (false, "El salón o lugar debe tener entre 3 y 100 caracteres.");
            }
            if (!LugarValidoRegex.IsMatch(lugarLimpio))
            {
                return (false, "El salón o lugar debe contener al menos una letra o número y solo caracteres válidos.");
            }

            if (model.MateriaId.HasValue)
            {
                if (model.MateriaId.Value <= 0 || !perfil.MateriasImpartidas.Any(tm => tm.MateriaId == model.MateriaId.Value))
                {
                    return (false, "La materia seleccionada no forma parte de las materias asignadas a tu perfil de tutor.");
                }
            }

            // Validar no solapamiento para el mismo tutor directamente contra BD (incluye cruces de 1 minuto)
            var horariosDelDia = await _context.TutoresHorarios
                .AsNoTracking()
                .Where(h =>
                    h.TutorPerfilId == perfil.Id &&
                    h.Activo &&
                    h.DiaSemana == dia &&
                    h.Id != (model.Id ?? 0))
                .ToListAsync();

            var solapado = horariosDelDia.Any(h =>
            {
                var hInicio = new TimeSpan(h.HoraInicio.Hours, h.HoraInicio.Minutes, 0);
                var hFin = new TimeSpan(h.HoraFin.Hours, h.HoraFin.Minutes, 0);
                return hInicio < horaFin && hFin > horaInicio;
            });

            if (solapado)
            {
                return (false, $"El horario seleccionado se cruza con otro existente el día {dia.ObtenerNombre()}.");
            }

            TutorHorario? anterior = null;
            TutorHorario? modificado = null;

            if (model.Id.HasValue && model.Id.Value > 0)
            {
                var horarioExistente = perfil.Horarios.FirstOrDefault(h => h.Id == model.Id.Value);
                if (horarioExistente == null)
                {
                    return (false, "El bloque de horario no fue encontrado.");
                }

                var cambio = horarioExistente.DiaSemana != dia
                    || horarioExistente.HoraInicio != horaInicio
                    || horarioExistente.HoraFin != horaFin
                    || horarioExistente.Lugar != lugarLimpio;
                if (cambio)
                {
                    anterior = new TutorHorario
                    {
                        DiaSemana = horarioExistente.DiaSemana,
                        HoraInicio = horarioExistente.HoraInicio,
                        HoraFin = horarioExistente.HoraFin,
                        Lugar = horarioExistente.Lugar
                    };
                    modificado = horarioExistente;
                }

                horarioExistente.DiaSemana = dia;
                horarioExistente.HoraInicio = horaInicio;
                horarioExistente.HoraFin = horaFin;
                horarioExistente.Lugar = lugarLimpio;
                horarioExistente.MateriaId = model.MateriaId;
            }
            else
            {
                var nuevoHorario = new TutorHorario
                {
                    TutorPerfilId = perfil.Id,
                    DiaSemana = dia,
                    HoraInicio = horaInicio,
                    HoraFin = horaFin,
                    Lugar = lugarLimpio,
                    MateriaId = model.MateriaId,
                    Activo = true
                };
                _context.TutoresHorarios.Add(nuevoHorario);
            }

            await _context.SaveChangesAsync();
            if (anterior != null && modificado != null)
            {
                await _avisos.HorarioModificadoAsync(userId, anterior, modificado);
            }
            return (true, null);
        }

        public async Task<(bool Success, string? ErrorMessage)> EliminarHorarioAsync(string userId, int horarioId)
        {
            var perfil = await _context.TutoresPerfiles
                .Include(p => p.Horarios)
                .FirstOrDefaultAsync(p => p.UserId == userId);

            if (perfil == null)
            {
                return (false, "Perfil de tutor no encontrado.");
            }

            var horario = perfil.Horarios.FirstOrDefault(h => h.Id == horarioId);
            if (horario == null)
            {
                return (false, "El horario no fue encontrado o no pertenece a tu perfil.");
            }

            _context.TutoresHorarios.Remove(horario);
            await _context.SaveChangesAsync();
            if (horario.Activo) await _avisos.HorariosEliminadosAsync(userId, horario);
            return (true, null);
        }

        public async Task<(bool Success, string? ErrorMessage)> CambiarVisibilidadAsync(string userId, bool esPublico)
        {
            var perfil = await _context.TutoresPerfiles
                .Include(p => p.MateriasImpartidas)
                .FirstOrDefaultAsync(p => p.UserId == userId);
            if (perfil == null)
            {
                return (false, "Perfil de tutor no encontrado.");
            }

            // Publicar exige de 1 a 5 materias; despublicar siempre se permite
            var totalMaterias = perfil.MateriasImpartidas.Count;
            if (esPublico && totalMaterias < 1)
            {
                return (false, "Para publicar tu perfil, primero selecciona y guarda al menos una materia.");
            }
            if (esPublico && totalMaterias > 5)
            {
                return (false, "Para publicar tu perfil, deja un máximo de 5 materias.");
            }

            perfil.EsPublico = esPublico;
            await _context.SaveChangesAsync();
            return (true, null);
        }

        public async Task<(bool Success, string? ErrorMessage)> EliminarPerfilAcademicoAsync(string userId)
        {
            var perfil = await _context.TutoresPerfiles
                .Include(p => p.MateriasImpartidas)
                .Include(p => p.Horarios)
                .FirstOrDefaultAsync(p => p.UserId == userId);

            if (perfil == null)
            {
                return (false, "Perfil de tutor no encontrado.");
            }

            var tieneHorariosActivos = perfil.Horarios.Any(h => h.Activo);
            if (!perfil.EsPublico && string.IsNullOrWhiteSpace(perfil.Biografia) && !perfil.MateriasImpartidas.Any() && !tieneHorariosActivos)
            {
                return (false, "No hay un perfil público activo para eliminar.");
            }

            if (perfil.MateriasImpartidas.Any())
            {
                _context.TutoresMaterias.RemoveRange(perfil.MateriasImpartidas);
            }

            var desactivados = perfil.Horarios.Where(h => h.Activo).ToArray();
            foreach (var horario in desactivados)
            {
                horario.Activo = false;
            }

            perfil.Biografia = null;
            perfil.EsPublico = false;

            await _context.SaveChangesAsync();
            await _avisos.HorariosEliminadosAsync(userId, desactivados);
            return (true, null);
        }
    }
}
