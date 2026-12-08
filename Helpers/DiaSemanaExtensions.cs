using tutorias.Models;

namespace tutorias.Helpers
{
    public static class DiaSemanaExtensions
    {
        public static string ObtenerNombre(this DiaSemana dia) => dia switch
        {
            DiaSemana.Lunes => "Lunes",
            DiaSemana.Martes => "Martes",
            DiaSemana.Miercoles => "Miércoles",
            DiaSemana.Jueves => "Jueves",
            DiaSemana.Viernes => "Viernes",
            _ => dia.ToString()
        };
    }
}
