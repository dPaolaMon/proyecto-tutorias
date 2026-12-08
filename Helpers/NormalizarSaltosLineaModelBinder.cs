using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace tutorias.Helpers
{
    /// <summary>
    /// Normaliza saltos de línea CRLF (\r\n) y CR (\r) a LF (\n) antes de la validación
    /// para que [StringLength] coincida exactamente con maxlength y contadores en cliente.
    /// </summary>
    public sealed class NormalizarSaltosLineaModelBinder : IModelBinder
    {
        public Task BindModelAsync(ModelBindingContext bindingContext)
        {
            ArgumentNullException.ThrowIfNull(bindingContext);

            var valueProviderResult = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);
            if (valueProviderResult == ValueProviderResult.None)
            {
                return Task.CompletedTask;
            }

            bindingContext.ModelState.SetModelValue(bindingContext.ModelName, valueProviderResult);
            var valor = valueProviderResult.FirstValue;
            if (valor != null)
            {
                valor = valor.Replace("\r\n", "\n").Replace("\r", "\n");
            }

            bindingContext.Result = ModelBindingResult.Success(valor);
            return Task.CompletedTask;
        }
    }
}
