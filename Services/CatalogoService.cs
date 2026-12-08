using Microsoft.EntityFrameworkCore;
using tutorias.Data;
using tutorias.Helpers;
using tutorias.Models;
using tutorias.Models.ViewModels;

namespace tutorias.Services
{
    public class CatalogoService : ICatalogoService
    {
        private const int MaxBusquedaLength = 120;
        private const string CollationCiAi = "Latin1_General_CI_AI";
        private readonly ApplicationDbContext _context;

        public CatalogoService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<CatalogoFiltrosViewModel> GetCatalogoAsync(
            string? busqueda = null,
            int? materiaId = null,
            int? carreraId = null,
            string? modalidad = null,
            int pagina = 1,
            int tamanoPagina = 12)
        {
            if (pagina < 1) pagina = 1;
            if (tamanoPagina < 1) tamanoPagina = 12;

            // 1. Obtener carreras y validar carreraId
            var advertencias = new List<string>();
            var carreras = await _context.Carreras
                .OrderBy(c => c.Nombre)
                .Select(c => new CarreraFiltroItemViewModel
                {
                    Id = c.Id,
                    Clave = c.Clave,
                    Nombre = c.Nombre
                })
                .ToListAsync();

            int? carreraIdValida = carreraId.HasValue && carreras.Any(c => c.Id == carreraId.Value)
                ? carreraId.Value
                : null;
            if (carreraId.HasValue && !carreraIdValida.HasValue)
            {
                advertencias.Add("La carrera seleccionada no es válida; se muestran todos los programas académicos.");
            }

            // 2. Obtener materias (filtradas por carrera si se seleccionó una) y validar materiaId
            var materiasQuery = _context.Materias
                .Include(m => m.Carrera)
                .AsQueryable();

            if (carreraIdValida.HasValue)
            {
                materiasQuery = materiasQuery.Where(m => m.CarreraId == carreraIdValida.Value);
            }

            var materias = await materiasQuery
                .OrderBy(m => m.Nombre)
                .ThenBy(m => m.Clave)
                .Select(m => new MateriaItemViewModel
                {
                    Id = m.Id,
                    Clave = m.Clave,
                    Nombre = m.Nombre,
                    Semestre = m.Semestre,
                    CarreraNombre = m.Carrera != null ? m.Carrera.Nombre : string.Empty
                })
                .ToListAsync();

            int? materiaIdValida = materiaId.HasValue && materias.Any(m => m.Id == materiaId.Value)
                ? materiaId.Value
                : null;
            if (materiaId.HasValue && !materiaIdValida.HasValue)
            {
                advertencias.Add("La unidad de aprendizaje seleccionada no es válida para el filtro actual.");
            }

            var tutoresList = new List<TutorCardViewModel>();

            var queryTutores = _context.TutoresPerfiles
                .Include(p => p.User)
                    .ThenInclude(u => u!.Carrera)
                .Include(p => p.MateriasImpartidas)
                    .ThenInclude(tm => tm.Materia)
                .Include(p => p.Horarios)
                .Where(p => p.EsPublico && p.User != null && p.User.Activo)
                .AsQueryable();

            // Filtro por modalidad (normalizado canónicamente)
            string? modalidadNormalizada = null;
            if (!string.IsNullOrWhiteSpace(modalidad))
            {
                var modTrim = modalidad.Trim();
                if (modTrim.Equals("Pares", StringComparison.OrdinalIgnoreCase))
                {
                    modalidadNormalizada = "Pares";
                    queryTutores = queryTutores.Where(p => p.User!.TipoTutor == TipoTutor.AlumnoTutor);
                }
                else if (modTrim.Equals("Docente", StringComparison.OrdinalIgnoreCase))
                {
                    modalidadNormalizada = "Docente";
                    queryTutores = queryTutores.Where(p => p.User!.TipoTutor == TipoTutor.DocenteTutor);
                }
                else
                {
                    advertencias.Add("Se ignoró una modalidad de filtro no válida.");
                }
            }

            // Filtro por carrera
            if (carreraIdValida.HasValue)
            {
                queryTutores = queryTutores.Where(p =>
                    (p.User!.CarreraId == carreraIdValida.Value) ||
                    p.MateriasImpartidas.Any(tm => tm.Materia != null && tm.Materia.CarreraId == carreraIdValida.Value));
            }

            // Filtro por materia específica
            if (materiaIdValida.HasValue)
            {
                queryTutores = queryTutores.Where(p =>
                    p.MateriasImpartidas.Any(tm => tm.MateriaId == materiaIdValida.Value));
            }

            // Filtro por búsqueda de texto (nombre completo, tokens, materia o salón; insensible a acentos)
            string? busquedaNormalizada = null;
            if (!string.IsNullOrWhiteSpace(busqueda))
            {
                var limpia = AccountValidationHelper.NormalizarEspacios(busqueda);
                if (limpia.Length > MaxBusquedaLength)
                {
                    limpia = limpia.Substring(0, MaxBusquedaLength).TrimEnd();
                }
                busquedaNormalizada = limpia;

                var tokens = limpia.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(5).ToArray();
                foreach (var token in tokens)
                {
                    var pattern = $"%{token}%";
                    queryTutores = queryTutores.Where(p =>
                        EF.Functions.Like(EF.Functions.Collate(p.User!.Nombre + " " + p.User.ApellidoPaterno + " " + p.User.ApellidoMaterno, CollationCiAi), pattern) ||
                        p.MateriasImpartidas.Any(tm => tm.Materia != null && (
                            EF.Functions.Like(EF.Functions.Collate(tm.Materia.Nombre, CollationCiAi), pattern) ||
                            EF.Functions.Like(EF.Functions.Collate(tm.Materia.Clave, CollationCiAi), pattern))) ||
                        p.Horarios.Any(h => h.Activo && EF.Functions.Like(EF.Functions.Collate(h.Lugar, CollationCiAi), pattern)));
                }
            }

            int totalResultados = await queryTutores.CountAsync();
            int totalPaginas = Math.Max(1, (int)Math.Ceiling((double)totalResultados / tamanoPagina));
            pagina = Math.Clamp(pagina, 1, totalPaginas);

            var tutoresDb = await queryTutores
                .OrderByDescending(p => p.ReputacionPromedio)
                .ThenBy(p => p.User!.Nombre)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync();

            foreach (var p in tutoresDb)
            {
                var u = p.User!;
                var esDocente = u.TipoTutor == TipoTutor.DocenteTutor;
                var carreraOAcademia = esDocente
                    ? (!string.IsNullOrWhiteSpace(u.Academia) ? u.Academia : "Academia UPIICSA")
                    : (u.Carrera?.Nombre ?? "UPIICSA");

                var modTitulo = esDocente
                    ? "Tutoría Individual (Docente)"
                    : "Tutoría entre Pares (Alumno)";

                tutoresList.Add(new TutorCardViewModel
                {
                    PerfilId = p.Id,
                    UserId = u.Id,
                    NombreCompleto = u.NombreCompleto,
                    FotoUrl = u.FotoUrl,
                    CarreraOAcademia = carreraOAcademia,
                    ModalidadTitulo = modTitulo,
                    TipoTutor = u.TipoTutor,
                    ReputacionPromedio = p.ReputacionPromedio,
                    MateriasNombres = p.MateriasImpartidas
                        .Where(tm => tm.Materia != null)
                        .Select(tm => tm.Materia!.Nombre)
                        .ToList(),
                    TotalHorarios = p.Horarios.Count(h => h.Activo)
                });
            }

            return new CatalogoFiltrosViewModel
            {
                Busqueda = busquedaNormalizada,
                MateriaId = materiaIdValida,
                CarreraId = carreraIdValida,
                Modalidad = modalidadNormalizada,
                MensajeAdvertencia = advertencias.Count > 0 ? string.Join(" ", advertencias) : null,
                CarrerasDisponibles = carreras,
                MateriasDisponibles = materias,
                Tutores = tutoresList,
                TotalResultados = totalResultados,
                PaginaActual = pagina,
                TamanoPagina = tamanoPagina
            };
        }

        public async Task<TutorDetalleViewModel?> GetTutorDetalleAsync(int perfilId)
        {
            var perfil = await _context.TutoresPerfiles
                .Include(p => p.User)
                    .ThenInclude(u => u!.Carrera)
                .Include(p => p.MateriasImpartidas)
                    .ThenInclude(tm => tm.Materia)
                        .ThenInclude(m => m!.Carrera)
                .Include(p => p.Horarios)
                    .ThenInclude(h => h.Materia)
                .FirstOrDefaultAsync(p => p.Id == perfilId && p.EsPublico && p.User != null && p.User.Activo);

            if (perfil == null) return null;

            var u = perfil.User!;
            var esDocente = u.TipoTutor == TipoTutor.DocenteTutor;
            var carreraOAcademia = esDocente
                ? (!string.IsNullOrWhiteSpace(u.Academia) ? u.Academia : "Academia UPIICSA")
                : (u.Carrera?.Nombre ?? "UPIICSA");

            var modTitulo = esDocente
                ? "Tutoría Individual (Docente)"
                : "Tutoría entre Pares (Alumno)";

            var materias = perfil.MateriasImpartidas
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

            return new TutorDetalleViewModel
            {
                PerfilId = perfil.Id,
                UserId = u.Id,
                NombreCompleto = u.NombreCompleto,
                FotoUrl = u.FotoUrl,
                CarreraOAcademia = carreraOAcademia,
                ModalidadTitulo = modTitulo,
                TipoTutor = u.TipoTutor,
                Biografia = perfil.Biografia,
                ReputacionPromedio = perfil.ReputacionPromedio,
                Materias = materias,
                Horarios = horarios
            };
        }
    }
}
