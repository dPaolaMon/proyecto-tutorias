using System;
using System.Threading.Tasks;
using tutorias.Models.ViewModels;

namespace tutorias.Services
{
    public interface IEncuestasService
    {
        Task<PanelEncuestasViewModel> ObtenerPanelEncuestasAsync(
            DateTime? fechaInicio = null,
            DateTime? fechaFin = null,
            int? carreraId = null);
    }
}
