using System.Collections.Generic;
using System.Threading.Tasks;
using tutorias.Models.ViewModels;

namespace tutorias.Services
{
    public interface IAsistenciaService
    {
        Task<List<BuscarAlumnoResultViewModel>> BuscarAlumnosAsync(string termino, string? tutorIdActual = null);
        Task<PanelTutorAsistenciaViewModel> GetPanelTutorAsync(string tutorId);
        Task<(bool Success, string? ErrorMessage)> RegistrarAsistenciaAutomaticaAsync(string tutorId, string alumnoId, int? materiaId);
        Task<MisAsistenciasViewModel> GetMisAsistenciasAsync(string alumnoId);
        Task<(bool Success, string? ErrorMessage)> ConfirmarAsistenciaAsync(int asistenciaId, string alumnoId);
        Task<(bool Success, string? ErrorMessage)> RechazarAsistenciaAsync(int asistenciaId, string alumnoId);
        Task<(bool Success, SesionQrDetalleViewModel? Detalle, string? ErrorMessage)> ObtenerOGenerarTokenQrAsync(string tutorId, int? materiaId, string baseUrl);
        Task<(bool Success, SesionQrDetalleViewModel? Detalle, string? ErrorMessage)> RegenerarTokenQrAsync(string tutorId, int? materiaId, string baseUrl);
        Task<(bool Success, AsistenciaQrResultadoViewModel? Resultado, string? ErrorMessage)> RegistrarAsistenciaPorQrAsync(string alumnoId, string token);
        Task<(bool Success, string? ErrorMessage)> CalificarAsistenciaAsync(int asistenciaId, string alumnoId, int calificacion);
    }
}
