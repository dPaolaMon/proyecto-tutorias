using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using tutorias.Helpers;
using tutorias.Models;
using tutorias.Models.ViewModels;
using tutorias.Services;

namespace tutorias.Controllers
{
    [Authorize(Roles = "Tutor")]
    public class TutorPerfilController : Controller
    {
        private readonly ITutorPerfilService _tutorPerfilService;
        private readonly UserManager<ApplicationUser> _userManager;

        public TutorPerfilController(
            ITutorPerfilService tutorPerfilService,
            UserManager<ApplicationUser> userManager)
        {
            _tutorPerfilService = tutorPerfilService;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId)) return Challenge();

            var vm = await _tutorPerfilService.GetPerfilAsync(userId);
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GuardarPerfil(GuardarTutorPerfilInputModel model)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId)) return Challenge();

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = ModelState.ResumenErrores();
                var vmError = await _tutorPerfilService.GetPerfilAsync(userId);
                vmError.Biografia = model.Biografia;
                vmError.EsPublico = model.EsPublico;
                vmError.MateriasSeleccionadasIds = model.MateriasSeleccionadasIds ?? new List<int>();
                ViewData["ActiveTab"] = "perfil";
                return View(nameof(Index), vmError);
            }

            var (success, mensaje) = await _tutorPerfilService.ActualizarPerfilAsync(userId, model);
            if (success)
            {
                TempData["SuccessMessage"] = mensaje ?? "Tu perfil académico y materias se han guardado exitosamente.";
                return RedirectToAction(nameof(Index));
            }

            TempData["ErrorMessage"] = mensaje ?? "Error al actualizar el perfil.";
            var vm = await _tutorPerfilService.GetPerfilAsync(userId);
            vm.Biografia = model.Biografia;
            vm.EsPublico = model.EsPublico;
            vm.MateriasSeleccionadasIds = model.MateriasSeleccionadasIds ?? new List<int>();
            ViewData["ActiveTab"] = "perfil";
            return View(nameof(Index), vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GuardarHorario(GuardarHorarioInputModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = ModelState.ResumenErrores();
                return RedirectToAction(nameof(Index));
            }

            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId)) return Challenge();

            var (success, error) = await _tutorPerfilService.GuardarHorarioAsync(userId, model);
            if (success)
            {
                TempData["SuccessMessage"] = "Horario y aula asignada guardados correctamente.";
            }
            else
            {
                TempData["ErrorMessage"] = error ?? "Error al guardar el horario.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EliminarHorario(int id)
        {
            if (id <= 0)
            {
                TempData["ErrorMessage"] = "Identificador de horario inválido.";
                return RedirectToAction(nameof(Index));
            }

            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId)) return Challenge();

            var (success, error) = await _tutorPerfilService.EliminarHorarioAsync(userId, id);
            if (success)
            {
                TempData["SuccessMessage"] = "Bloque de horario eliminado exitosamente.";
            }
            else
            {
                TempData["ErrorMessage"] = error ?? "Error al eliminar el horario.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleVisibilidad(bool? esPublico)
        {
            if (!ModelState.IsValid || !esPublico.HasValue)
            {
                TempData["ErrorMessage"] = "Valor de visibilidad inválido.";
                return RedirectToAction(nameof(Index));
            }

            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId)) return Challenge();

            var (success, error) = await _tutorPerfilService.CambiarVisibilidadAsync(userId, esPublico.Value);
            if (success)
            {
                TempData["SuccessMessage"] = esPublico.Value
                    ? "Tu perfil ahora es público y visible en el Catálogo de Tutorías."
                    : "Tu perfil ha sido despublicado y se encuentra oculto en el Catálogo.";
            }
            else
            {
                TempData["ErrorMessage"] = error ?? "Error al cambiar la visibilidad del perfil.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> VistaPrevia()
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId)) return Challenge();

            var vm = await _tutorPerfilService.GetPerfilAsync(userId);
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EliminarPerfil()
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId)) return Challenge();

            var (success, error) = await _tutorPerfilService.EliminarPerfilAcademicoAsync(userId);
            if (success)
            {
                TempData["SuccessMessage"] = "Tu perfil académico público ha sido eliminado y despublicado del catálogo.";
            }
            else
            {
                TempData["ErrorMessage"] = error ?? "Error al eliminar el perfil académico.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
