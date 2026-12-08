using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using tutorias.Helpers;
using tutorias.Models;
using tutorias.Models.ViewModels;
using tutorias.Services;

namespace tutorias.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IUserProfileService _profileService;
        private readonly IEmailSenderService _emailService;
        private readonly IWebHostEnvironment _environment;
        private readonly ICodigoCuentaService _codigos;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IUserProfileService profileService,
            IEmailSenderService emailService,
            IWebHostEnvironment environment,
            ICodigoCuentaService codigos)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _profileService = profileService;
            _emailService = emailService;
            _environment = environment;
            _codigos = codigos;
        }

        [HttpGet]
        public IActionResult Register() => User.Identity?.IsAuthenticated == true ? RedirectToAction("Index", "Home") : View();

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid) return View(model);
            var emailLower = model.Email.Trim().ToLowerInvariant();
            if (!AccountValidationHelper.EsCorreoInstitucional(emailLower))
            {
                ModelState.AddModelError("Email", AccountValidationHelper.CorreoInstitucionalErrorMessage);
                return View(model);
            }

            var nombreNormalizado = AccountValidationHelper.NormalizarEspacios(model.Nombre);
            var apellidoPaternoNormalizado = AccountValidationHelper.NormalizarEspacios(model.ApellidoPaterno);
            var apellidoMaternoNormalizado = AccountValidationHelper.NormalizarEspacios(model.ApellidoMaterno);

            if (nombreNormalizado.Length < 2)
                ModelState.AddModelError("Nombre", "El nombre debe tener entre 2 y 100 caracteres.");
            if (apellidoPaternoNormalizado.Length < 2)
                ModelState.AddModelError("ApellidoPaterno", "El apellido paterno debe tener entre 2 y 100 caracteres.");
            if (apellidoMaternoNormalizado.Length < 2)
                ModelState.AddModelError("ApellidoMaterno", "El apellido materno debe tener entre 2 y 100 caracteres.");
            if (!ModelState.IsValid) return View(model);

            var boletaTrimmed = model.Boleta.Trim();
            if (!boletaTrimmed.All(char.IsDigit))
            {
                ModelState.AddModelError("Boleta", "La boleta o número de empleado solo debe contener dígitos numéricos.");
                return View(model);
            }

            var boletaExiste = await _userManager.Users.AnyAsync(u => u.Boleta == boletaTrimmed);
            if (boletaExiste)
            {
                ModelState.AddModelError("Boleta", "La boleta o número de empleado ingresado ya se encuentra registrado en el sistema.");
                return View(model);
            }

            var rolInicial = emailLower.EndsWith("@alumno.ipn.mx") ? "Alumno" : "Docente";
            var user = new ApplicationUser
            {
                UserName = emailLower,
                Email = emailLower,
                Nombre = nombreNormalizado,
                ApellidoPaterno = apellidoPaternoNormalizado,
                ApellidoMaterno = apellidoMaternoNormalizado,
                Boleta = boletaTrimmed,
                PerfilCompleto = false,
                Activo = true
            };

            var result = await _userManager.CreateAsync(user, model.Password);
            if (!result.Succeeded)
            {
                foreach (var descripcion in result.Errors.Select(e => e.Description).Distinct()) ModelState.AddModelError(string.Empty, descripcion);
                return View(model);
            }

            // Asignar rol inicial
            await _userManager.AddToRoleAsync(user, rolInicial);

            await EnviarCodigoConfirmacionAsync(user);

            TempData["SuccessMessage"] = "Enviamos un código de confirmación a tu correo institucional.";
            return RedirectToAction(nameof(ConfirmEmail), new { email = user.Email });
        }

        [HttpGet]
        public IActionResult ConfirmEmail(string? email = null)
            => View(new ConfirmEmailViewModel { Email = email ?? string.Empty });

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmEmail(ConfirmEmailViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            if (!AccountValidationHelper.EsCorreoInstitucional(model.Email))
            {
                ModelState.AddModelError("Email", AccountValidationHelper.CorreoInstitucionalErrorMessage);
                return View(model);
            }

            if (!await _codigos.ConfirmarCorreoAsync(model.Email, model.Code))
            {
                ModelState.AddModelError(string.Empty, "El código es incorrecto o ya venció. Si fallaste varias veces, espera 5 minutos y solicita uno nuevo.");
                return View(model);
            }

            TempData["SuccessMessage"] = "¡Tu correo institucional ha sido verificado con éxito! Ya puedes iniciar sesión.";
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        public IActionResult ResendConfirmationEmail(string? email = null)
        {
            return View(new ResendConfirmationEmailViewModel { Email = email ?? string.Empty });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ResendConfirmationEmail(ResendConfirmationEmailViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var emailLower = model.Email.Trim().ToLowerInvariant();
            if (!AccountValidationHelper.EsCorreoInstitucional(emailLower))
            {
                ModelState.AddModelError("Email", AccountValidationHelper.CorreoInstitucionalErrorMessage);
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(emailLower);
            if (user != null && !user.EmailConfirmed)
            {
                await EnviarCodigoConfirmacionAsync(user);
            }

            TempData["SuccessMessage"] = "Si hay una cuenta sin confirmar con ese correo, enviamos un código nuevo.";
            return RedirectToAction(nameof(ConfirmEmail), new { email = emailLower });
        }

        private async Task EnviarCodigoConfirmacionAsync(ApplicationUser user)
        {
            var codigo = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            await _emailService.SendConfirmationEmailAsync(user.Email!, codigo, user.NombreCompleto);
            if (_environment.IsDevelopment()) TempData["CodigoDev"] = codigo;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null) { ViewData["ReturnUrl"] = returnUrl; return View(); }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            if (!ModelState.IsValid) return View(model);

            var emailNormalizado = model.Email.Trim();
            var user = await _userManager.FindByEmailAsync(emailNormalizado);
            if (user != null)
            {
                if (!await _userManager.CheckPasswordAsync(user, model.Password))
                {
                    ModelState.AddModelError(string.Empty, "Correo o contraseña incorrectos.");
                    return View(model);
                }

                if (!user.EmailConfirmed)
                {
                    ModelState.AddModelError(string.Empty, "Debes confirmar tu correo institucional antes de iniciar sesión.");
                    ViewBag.RequireEmailConfirmation = true;
                    ViewBag.UnconfirmedEmail = user.Email;
                    return View(model);
                }

                if (!user.Activo)
                {
                    await _signInManager.SignInAsync(user, model.RememberMe);
                    TempData["WarningMessage"] = "Tu cuenta se encuentra dada de baja. Puedes reactivarla a continuación.";
                    return RedirectToAction(nameof(Profile));
                }
            }

            var result = await _signInManager.PasswordSignInAsync(user?.UserName ?? emailNormalizado, model.Password, model.RememberMe, false);
            if (!result.Succeeded)
            {
                ModelState.AddModelError(string.Empty, result.IsLockedOut
                    ? "Tu cuenta está bloqueada por varios códigos incorrectos. Espera 5 minutos."
                    : "Correo o contraseña incorrectos.");
                return View(model);
            }

            if (user != null && !user.PerfilCompleto) return RedirectToAction(nameof(CompleteProfile));
            return (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) ? Redirect(returnUrl) : RedirectToAction("Index", "Catalogo");
        }

        [Authorize, HttpGet]
        public async Task<IActionResult> CompleteProfile()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction(nameof(Login));
            ViewBag.Carreras = await _profileService.GetCarrerasSelectListAsync();
            ViewBag.Semestres = _profileService.GetSemestresSelectList();
            return View(new CompleteProfileViewModel { EsDocente = await _userManager.IsInRoleAsync(user, "Docente") });
        }

        [Authorize, HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> CompleteProfile(CompleteProfileViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction(nameof(Login));

            model.EsDocente = await _userManager.IsInRoleAsync(user, "Docente");
            if (model.EsDocente)
            {
                if (string.IsNullOrWhiteSpace(model.Academia))
                {
                    ModelState.AddModelError("Academia", "Debe ingresar el nombre de su academia.");
                }
                else if (!AccountValidationHelper.EsAcademiaValida(model.Academia))
                {
                    ModelState.AddModelError("Academia", AccountValidationHelper.AcademiaErrorMessage);
                }
            }
            else
            {
                if (!model.CarreraId.HasValue || model.CarreraId.Value <= 0)
                {
                    ModelState.AddModelError("CarreraId", "Debe seleccionar su carrera.");
                }
                if (!model.Semestre.HasValue)
                {
                    ModelState.AddModelError("Semestre", "Debe seleccionar su semestre actual.");
                }
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Carreras = await _profileService.GetCarrerasSelectListAsync(model.CarreraId);
                ViewBag.Semestres = _profileService.GetSemestresSelectList(model.Semestre);
                return View(model);
            }

            var (ok, field, error) = await _profileService.CompleteProfileAsync(user, model);
            if (!ok)
            {
                ModelState.AddModelError(field ?? string.Empty, error ?? "Error al completar el perfil.");
                ViewBag.Carreras = await _profileService.GetCarrerasSelectListAsync(model.CarreraId);
                ViewBag.Semestres = _profileService.GetSemestresSelectList(model.Semestre);
                return View(model);
            }
            TempData["SuccessMessage"] = "¡Perfil completado exitosamente!";
            return RedirectToAction("Index", "Catalogo");
        }

        [Authorize, HttpGet]
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction(nameof(Login));
            var vm = await _profileService.GetProfileAsync(user);
            return vm == null ? RedirectToAction(nameof(Login)) : View(vm);
        }

        [Authorize, HttpGet]
        public async Task<IActionResult> EditProfile()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction(nameof(Login));
            var vm = await _profileService.GetEditProfileAsync(user);
            if (vm == null) return RedirectToAction(nameof(Login));
            ViewBag.Carreras = await _profileService.GetCarrerasSelectListAsync(vm.CarreraId);
            ViewBag.Semestres = _profileService.GetSemestresSelectList(vm.Semestre);
            return View(vm);
        }

        [Authorize, HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProfile(EditProfileViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction(nameof(Login));

            model.EsDocente = await _userManager.IsInRoleAsync(user, "Docente");
            model.Email = user.Email ?? string.Empty; // Inmutable
            model.FotoUrlActual = user.FotoUrl;

            if (model.EsDocente)
            {
                if (string.IsNullOrWhiteSpace(model.Academia))
                {
                    ModelState.AddModelError("Academia", "Debe ingresar el nombre de su academia.");
                }
                else if (!AccountValidationHelper.EsAcademiaValida(model.Academia))
                {
                    ModelState.AddModelError("Academia", AccountValidationHelper.AcademiaErrorMessage);
                }
            }
            else
            {
                if (!model.CarreraId.HasValue || model.CarreraId.Value <= 0)
                {
                    ModelState.AddModelError("CarreraId", "Debe seleccionar su carrera.");
                }
                if (!model.Semestre.HasValue)
                {
                    ModelState.AddModelError("Semestre", "Debe seleccionar su semestre actual.");
                }
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Carreras = await _profileService.GetCarrerasSelectListAsync(model.CarreraId);
                ViewBag.Semestres = _profileService.GetSemestresSelectList(model.Semestre);
                return View(model);
            }

            var (ok, field, error) = await _profileService.UpdateProfileAsync(user, model);
            if (!ok)
            {
                ModelState.AddModelError(field ?? string.Empty, error ?? "Error al actualizar perfil.");
                ViewBag.Carreras = await _profileService.GetCarrerasSelectListAsync(model.CarreraId);
                ViewBag.Semestres = _profileService.GetSemestresSelectList(model.Semestre);
                return View(model);
            }
            TempData["SuccessMessage"] = "Tu perfil ha sido actualizado correctamente.";
            return RedirectToAction(nameof(Profile));
        }

        [Authorize, HttpGet]
        public IActionResult DeleteProfile() => View(new DeleteProfileViewModel());

        [Authorize, HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteProfile(DeleteProfileViewModel model, bool origenModal = false)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction(nameof(Login));

            if (!model.ConfirmarBaja)
            {
                ModelState.AddModelError("ConfirmarBaja", "Debes confirmar que deseas dar de baja tu cuenta.");
            }

            if (!ModelState.IsValid)
            {
                if (origenModal)
                {
                    var primerError = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).FirstOrDefault();
                    TempData["ErrorMessage"] = primerError ?? "Verifica los datos ingresados para dar de baja tu cuenta.";
                    return RedirectToAction(nameof(Profile));
                }
                return View(model);
            }

            var (ok, error) = await _profileService.LogicalDeleteUserAsync(user, model.MotivoBaja);
            if (!ok)
            {
                if (origenModal)
                {
                    TempData["ErrorMessage"] = error ?? "Error al procesar la baja.";
                    return RedirectToAction(nameof(Profile));
                }
                ModelState.AddModelError(string.Empty, error ?? "Error al procesar la baja.");
                return View(model);
            }

            TempData["WarningMessage"] = "Tu cuenta ha sido dada de baja exitosamente. Puedes reactivarla en cualquier momento.";
            return RedirectToAction(nameof(Profile));
        }

        [Authorize, HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ReactivateProfile()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction(nameof(Login));

            var (ok, error) = await _profileService.ReactivateUserAsync(user);
            if (!ok) { TempData["ErrorMessage"] = error ?? "Error al reactivar cuenta."; return RedirectToAction(nameof(Profile)); }

            TempData["SuccessMessage"] = "¡Tu cuenta ha sido reactivada exitosamente! Todas las funciones del sistema han sido restauradas.";
            return RedirectToAction(nameof(Profile));
        }

        [HttpPost, ValidateAntiForgeryToken, Filters.SesionVencidaAlSalir]
        public async Task<IActionResult> Logout() { await _signInManager.SignOutAsync(); return RedirectToAction("Index", "Home"); }

        [HttpGet]
        public IActionResult ForgotPassword() => View();

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var emailLower = model.Email.Trim().ToLowerInvariant();
            if (!AccountValidationHelper.EsCorreoInstitucional(emailLower))
            {
                ModelState.AddModelError("Email", AccountValidationHelper.CorreoInstitucionalErrorMessage);
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(emailLower);
            if (user != null && user.EmailConfirmed)
            {
                var codigo = await _codigos.GenerarCodigoRecuperacionAsync(user);
                await _emailService.SendPasswordResetEmailAsync(user.Email!, codigo, user.NombreCompleto);
                if (_environment.IsDevelopment()) TempData["CodigoDev"] = codigo;
            }

            TempData["SuccessMessage"] = "Si el correo corresponde a una cuenta verificada, enviamos un código para restablecer la contraseña.";
            return RedirectToAction(nameof(ResetPassword), new { email = emailLower });
        }

        [HttpGet]
        public IActionResult ResetPassword(string? email = null)
            => View(new ResetPasswordViewModel { Email = email ?? string.Empty });

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            if (!AccountValidationHelper.EsCorreoInstitucional(model.Email))
            {
                ModelState.AddModelError("Email", AccountValidationHelper.CorreoInstitucionalErrorMessage);
                return View(model);
            }

            var result = await _codigos.RestablecerContrasenaAsync(model.Email, model.Code, model.Password);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Tu contraseña ha sido restablecida exitosamente. Ya puedes iniciar sesión.";
                return RedirectToAction(nameof(Login));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Code == _userManager.ErrorDescriber.InvalidToken().Code
                    ? "El código es incorrecto o ya venció. Si fallaste varias veces, espera 5 minutos y solicita uno nuevo."
                    : error.Description);
            }
            return View(model);
        }

        [HttpGet]
        public IActionResult AccessDenied() => View();
    }
}
