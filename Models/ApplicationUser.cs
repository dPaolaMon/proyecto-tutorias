using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using tutorias.Helpers;

namespace tutorias.Models
{
    public class ApplicationUser : IdentityUser
    {
        [Required]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "El campo debe tener entre 2 y 100 caracteres.")]
        [RegularExpression(AccountValidationHelper.NombreRegex, ErrorMessage = AccountValidationHelper.NombreErrorMessage)]
        public string Nombre { get; set; } = string.Empty;

        [Required]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "El campo debe tener entre 2 y 100 caracteres.")]
        [RegularExpression(AccountValidationHelper.NombreRegex, ErrorMessage = AccountValidationHelper.NombreErrorMessage)]
        public string ApellidoPaterno { get; set; } = string.Empty;

        [Required]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "El campo debe tener entre 2 y 100 caracteres.")]
        [RegularExpression(AccountValidationHelper.NombreRegex, ErrorMessage = AccountValidationHelper.NombreErrorMessage)]
        public string ApellidoMaterno { get; set; } = string.Empty;

        [NotMapped]
        public string NombreCompleto
        {
            get
            {
                var completo = $"{Nombre} {ApellidoPaterno} {ApellidoMaterno}".Trim();
                if (!string.IsNullOrWhiteSpace(completo)) return completo;
                if (!string.IsNullOrWhiteSpace(Nombre)) return Nombre;
                return !string.IsNullOrWhiteSpace(Email) ? Email : (!string.IsNullOrWhiteSpace(UserName) ? UserName : string.Empty);
            }
        }

        [Required]
        [StringLength(20)]
        [RegularExpression(@"^[0-9]+$", ErrorMessage = "La boleta solo debe contener dígitos numéricos.")]
        public string Boleta { get; set; } = string.Empty;

        public int? CarreraId { get; set; }
        public Carrera? Carrera { get; set; }

        [StringLength(150)]
        [RegularExpression(AccountValidationHelper.AcademiaRegex, ErrorMessage = AccountValidationHelper.AcademiaErrorMessage)]
        public string? Academia { get; set; }

        public int? Semestre { get; set; }

        [StringLength(255)]
        public string? FotoUrl { get; set; }

        public TipoTutor TipoTutor { get; set; } = TipoTutor.Ninguno;

        public bool PerfilCompleto { get; set; } = false;

        public bool Activo { get; set; } = true;

        public DateTime? FechaBaja { get; set; }

        [StringLength(500)]
        public string? MotivoBaja { get; set; }

        public TutorPerfil? PerfilTutor { get; set; }
    }
}
