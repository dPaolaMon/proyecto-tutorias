using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace tutorias.Helpers
{
    public static class AccountValidationHelper
    {
        public const int SemestreMinimo = 1;
        public const int SemestreMaximo = 12;
        public const int EmailMaxLength = 254;
        public const int PasswordMinLength = 8;
        public const int PasswordMaxLength = 20;

        public const string NombreRegex = @"^(?=.*[a-zA-ZáéíóúÁÉÍÓÚñÑüÜ])[a-zA-ZáéíóúÁÉÍÓÚñÑüÜ'\-\s]+$";
        public const string NombreErrorMessage = "Solo se permiten letras, espacios, guiones y apóstrofos.";

        public const string PasswordComplexityRegex = @"^(?=.*[a-z])(?=.*\d).{8,20}$";
        public const string PasswordComplexityErrorMessage = "La contraseña debe tener entre 8 y 20 caracteres, incluir al menos una letra minúscula y un número.";

        public const string AcademiaRegex = @"^(?=.*[a-zA-ZáéíóúÁÉÍÓÚñÑüÜ])[a-zA-ZáéíóúÁÉÍÓÚñÑüÜ\s\.\-,]+$";
        public const string AcademiaErrorMessage = "La academia debe incluir letras y solo admite espacios, puntos, comas o guiones.";

        public const string CorreoInstitucionalErrorMessage = "El correo debe pertenecer al dominio institucional (@alumno.ipn.mx o @ipn.mx).";
        public const string CorreoInstitucionalClientRegex = @"^\s*[^@\s]+@([aA][lL][uU][mM][nN][oO]\.)?[iI][pP][nN]\.[mM][xX]\s*$";

        private static readonly Regex EspaciosMultiplesRegex = new(@"\s+", RegexOptions.Compiled);
        private static readonly Regex AcademiaCompiledRegex = new(AcademiaRegex, RegexOptions.Compiled);

        public static string NormalizarEspacios(string? valor)
        {
            if (string.IsNullOrWhiteSpace(valor)) return string.Empty;
            return EspaciosMultiplesRegex.Replace(valor.Trim(), " ");
        }

        public static bool EsCorreoInstitucional(string? email)
        {
            if (string.IsNullOrWhiteSpace(email)) return false;
            var emailLower = email.Trim().ToLowerInvariant();
            var atIndex = emailLower.IndexOf('@');
            if (atIndex <= 0) return false;
            return emailLower.EndsWith("@alumno.ipn.mx") || emailLower.EndsWith("@ipn.mx");
        }

        public static bool EsAcademiaValida(string? academia)
        {
            if (string.IsNullOrWhiteSpace(academia)) return false;
            return AcademiaCompiledRegex.IsMatch(academia.Trim());
        }
    }

    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false)]
    public sealed class CorreoInstitucionalIpnAttribute : ValidationAttribute, IClientModelValidator
    {
        public CorreoInstitucionalIpnAttribute()
            : base(AccountValidationHelper.CorreoInstitucionalErrorMessage)
        {
        }

        public override bool IsValid(object? value)
        {
            if (value is not string email || string.IsNullOrWhiteSpace(email))
            {
                return true;
            }

            return AccountValidationHelper.EsCorreoInstitucional(email);
        }

        public void AddValidation(ClientModelValidationContext context)
        {
            ArgumentNullException.ThrowIfNull(context);

            var mensaje = FormatErrorMessage(context.ModelMetadata.GetDisplayName());
            MergeAttribute(context.Attributes, "data-val", "true");
            MergeAttribute(context.Attributes, "data-val-regex", mensaje);
            MergeAttribute(context.Attributes, "data-val-regex-pattern", AccountValidationHelper.CorreoInstitucionalClientRegex);
        }

        private static void MergeAttribute(IDictionary<string, string> attributes, string key, string value)
        {
            if (!attributes.ContainsKey(key))
            {
                attributes.Add(key, value);
            }
        }
    }
}
