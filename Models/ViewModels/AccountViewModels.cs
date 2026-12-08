using System.ComponentModel.DataAnnotations;
using tutorias.Helpers;

namespace tutorias.Models.ViewModels
{
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 100 caracteres.")]
        [RegularExpression(AccountValidationHelper.NombreRegex, ErrorMessage = AccountValidationHelper.NombreErrorMessage)]
        [Display(Name = "Nombre(s)")]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "El apellido paterno es obligatorio.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "El apellido paterno debe tener entre 2 y 100 caracteres.")]
        [RegularExpression(AccountValidationHelper.NombreRegex, ErrorMessage = AccountValidationHelper.NombreErrorMessage)]
        [Display(Name = "Apellido Paterno")]
        public string ApellidoPaterno { get; set; } = string.Empty;

        [Required(ErrorMessage = "El apellido materno es obligatorio.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "El apellido materno debe tener entre 2 y 100 caracteres.")]
        [RegularExpression(AccountValidationHelper.NombreRegex, ErrorMessage = AccountValidationHelper.NombreErrorMessage)]
        [Display(Name = "Apellido Materno")]
        public string ApellidoMaterno { get; set; } = string.Empty;

        [Required(ErrorMessage = "La boleta o número de empleado es obligatorio.")]
        [RegularExpression(@"^[0-9]+$", ErrorMessage = "La boleta o número de empleado solo debe contener dígitos numéricos.")]
        [StringLength(20, ErrorMessage = "La boleta o número de empleado no puede exceder 20 dígitos.")]
        [Display(Name = "Boleta / Número de Empleado")]
        public string Boleta { get; set; } = string.Empty;

        [Required(ErrorMessage = "El correo institucional es obligatorio.")]
        [StringLength(AccountValidationHelper.EmailMaxLength, ErrorMessage = "El correo institucional no puede exceder 254 caracteres.")]
        [EmailAddress(ErrorMessage = "Formato de correo inválido.")]
        [CorreoInstitucionalIpn]
        [Display(Name = "Correo Institucional")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contraseña es obligatoria.")]
        [StringLength(AccountValidationHelper.PasswordMaxLength, ErrorMessage = "La {0} debe tener entre {2} y {1} caracteres.", MinimumLength = AccountValidationHelper.PasswordMinLength)]
        [RegularExpression(AccountValidationHelper.PasswordComplexityRegex, ErrorMessage = AccountValidationHelper.PasswordComplexityErrorMessage)]
        [DataType(DataType.Password)]
        [Display(Name = "Contraseña")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Confirma tu contraseña.")]
        [StringLength(AccountValidationHelper.PasswordMaxLength, ErrorMessage = "La confirmación de contraseña no puede exceder 20 caracteres.")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirmar contraseña")]
        [Compare("Password", ErrorMessage = "La contraseña y la confirmación no coinciden.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public class LoginViewModel
    {
        [Required(ErrorMessage = "El correo institucional es obligatorio.")]
        [StringLength(AccountValidationHelper.EmailMaxLength, ErrorMessage = "El correo institucional no puede exceder 254 caracteres.")]
        [EmailAddress(ErrorMessage = "Formato de correo inválido.")]
        [Display(Name = "Correo Institucional")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contraseña es obligatoria.")]
        [StringLength(100, ErrorMessage = "Correo o contraseña incorrectos.")]
        [DataType(DataType.Password)]
        [Display(Name = "Contraseña")]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Recordarme en este dispositivo")]
        public bool RememberMe { get; set; }
    }

    public class CompleteProfileViewModel
    {
        [Display(Name = "Carrera")]
        public int? CarreraId { get; set; }

        [StringLength(150, ErrorMessage = "La academia no puede exceder 150 caracteres.")]
        [RegularExpression(AccountValidationHelper.AcademiaRegex, ErrorMessage = AccountValidationHelper.AcademiaErrorMessage)]
        [Display(Name = "Academia")]
        public string? Academia { get; set; }

        [Range(AccountValidationHelper.SemestreMinimo, AccountValidationHelper.SemestreMaximo, ErrorMessage = "El semestre debe estar entre 1 y 12.")]
        [Display(Name = "Semestre")]
        public int? Semestre { get; set; }

        [Display(Name = "Fotografía de Perfil (Opcional)")]
        public IFormFile? Foto { get; set; }

        public bool EsDocente { get; set; }
    }

    public class ProfileViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string ApellidoPaterno { get; set; } = string.Empty;
        public string ApellidoMaterno { get; set; } = string.Empty;
        public string NombreCompleto { get; set; } = string.Empty;
        public string Boleta { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? CarreraNombre { get; set; }
        public string? Academia { get; set; }
        public int? Semestre { get; set; }
        public string? FotoUrl { get; set; }
        public TipoTutor TipoTutor { get; set; }
        public IList<string> Roles { get; set; } = new List<string>();
        public bool PerfilCompleto { get; set; }
        public bool Activo { get; set; }
        public DateTime? FechaBaja { get; set; }
        public string? MotivoBaja { get; set; }
        public bool EsDocente => Roles.Contains("Docente");
    }

    public class EditProfileViewModel
    {
        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 100 caracteres.")]
        [RegularExpression(AccountValidationHelper.NombreRegex, ErrorMessage = AccountValidationHelper.NombreErrorMessage)]
        [Display(Name = "Nombre(s)")]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "El apellido paterno es obligatorio.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "El apellido paterno debe tener entre 2 y 100 caracteres.")]
        [RegularExpression(AccountValidationHelper.NombreRegex, ErrorMessage = AccountValidationHelper.NombreErrorMessage)]
        [Display(Name = "Apellido Paterno")]
        public string ApellidoPaterno { get; set; } = string.Empty;

        [Required(ErrorMessage = "El apellido materno es obligatorio.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "El apellido materno debe tener entre 2 y 100 caracteres.")]
        [RegularExpression(AccountValidationHelper.NombreRegex, ErrorMessage = AccountValidationHelper.NombreErrorMessage)]
        [Display(Name = "Apellido Materno")]
        public string ApellidoMaterno { get; set; } = string.Empty;

        [Required(ErrorMessage = "La boleta o número de empleado es obligatorio.")]
        [RegularExpression(@"^[0-9]+$", ErrorMessage = "La boleta o número de empleado solo debe contener dígitos numéricos.")]
        [StringLength(20, ErrorMessage = "La boleta o número de empleado no puede exceder 20 dígitos.")]
        [Display(Name = "Boleta / Número de Empleado")]
        public string Boleta { get; set; } = string.Empty;

        // Inmutable: solo lectura informativa
        [Display(Name = "Correo Institucional (Inmutable)")]
        public string Email { get; set; } = string.Empty;

        [Display(Name = "Carrera")]
        public int? CarreraId { get; set; }

        [StringLength(150, ErrorMessage = "La academia no puede exceder 150 caracteres.")]
        [RegularExpression(AccountValidationHelper.AcademiaRegex, ErrorMessage = AccountValidationHelper.AcademiaErrorMessage)]
        [Display(Name = "Academia")]
        public string? Academia { get; set; }

        [Range(AccountValidationHelper.SemestreMinimo, AccountValidationHelper.SemestreMaximo, ErrorMessage = "El semestre debe estar entre 1 y 12.")]
        [Display(Name = "Semestre actual")]
        public int? Semestre { get; set; }

        public string? FotoUrlActual { get; set; }

        [Display(Name = "Actualizar Fotografía (Opcional)")]
        public IFormFile? Foto { get; set; }

        public bool EsDocente { get; set; }
    }

    public class DeleteProfileViewModel
    {
        [Display(Name = "Motivo de la baja (Opcional)")]
        [StringLength(500, ErrorMessage = "El motivo no puede exceder 500 caracteres.")]
        public string? MotivoBaja { get; set; }

        [Display(Name = "Confirmo que deseo dar de baja mi cuenta y desactivar mi perfil institucional.")]
        public bool ConfirmarBaja { get; set; }
    }

    public class ConfirmEmailViewModel
    {
        [Required(ErrorMessage = "El correo institucional es obligatorio.")]
        [StringLength(AccountValidationHelper.EmailMaxLength, ErrorMessage = "El correo institucional no puede exceder 254 caracteres.")]
        [EmailAddress(ErrorMessage = "Formato de correo inválido.")]
        [CorreoInstitucionalIpn]
        [Display(Name = "Correo Institucional")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Escribe el código que recibiste.")]
        [RegularExpression(@"^\s*(\d\s*){6}$", ErrorMessage = "El código tiene 6 dígitos.")]
        [Display(Name = "Código de 6 dígitos")]
        public string Code { get; set; } = string.Empty;
    }

    public class ResendConfirmationEmailViewModel
    {
        [Required(ErrorMessage = "El correo institucional es obligatorio.")]
        [StringLength(AccountValidationHelper.EmailMaxLength, ErrorMessage = "El correo institucional no puede exceder 254 caracteres.")]
        [EmailAddress(ErrorMessage = "Formato de correo inválido.")]
        [CorreoInstitucionalIpn]
        [Display(Name = "Correo Institucional")]
        public string Email { get; set; } = string.Empty;
    }

    public class ForgotPasswordViewModel
    {
        [Required(ErrorMessage = "El correo institucional es obligatorio.")]
        [StringLength(AccountValidationHelper.EmailMaxLength, ErrorMessage = "El correo institucional no puede exceder 254 caracteres.")]
        [EmailAddress(ErrorMessage = "Formato de correo inválido.")]
        [CorreoInstitucionalIpn]
        [Display(Name = "Correo Institucional")]
        public string Email { get; set; } = string.Empty;
    }

    public class ResetPasswordViewModel
    {
        [Required(ErrorMessage = "El correo institucional es obligatorio.")]
        [StringLength(AccountValidationHelper.EmailMaxLength, ErrorMessage = "El correo institucional no puede exceder 254 caracteres.")]
        [EmailAddress(ErrorMessage = "Formato de correo inválido.")]
        [CorreoInstitucionalIpn]
        [Display(Name = "Correo Institucional")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Escribe el código que recibiste.")]
        [RegularExpression(@"^\s*(\d\s*){6}$", ErrorMessage = "El código tiene 6 dígitos.")]
        [Display(Name = "Código de 6 dígitos")]
        public string Code { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contraseña es obligatoria.")]
        [StringLength(AccountValidationHelper.PasswordMaxLength, ErrorMessage = "La {0} debe tener entre {2} y {1} caracteres.", MinimumLength = AccountValidationHelper.PasswordMinLength)]
        [RegularExpression(AccountValidationHelper.PasswordComplexityRegex, ErrorMessage = AccountValidationHelper.PasswordComplexityErrorMessage)]
        [DataType(DataType.Password)]
        [Display(Name = "Nueva Contraseña")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Confirma tu contraseña.")]
        [StringLength(AccountValidationHelper.PasswordMaxLength, ErrorMessage = "La confirmación de contraseña no puede exceder 20 caracteres.")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirmar nueva contraseña")]
        [Compare("Password", ErrorMessage = "La contraseña y la confirmación no coinciden.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
