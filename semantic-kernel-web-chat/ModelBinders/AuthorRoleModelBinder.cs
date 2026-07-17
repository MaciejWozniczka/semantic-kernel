namespace Chat.ModelBinders;

/// <summary>
/// Odtwarza obiekt <see cref="AuthorRole"/> z wartości przesłanej w formularzu.
/// </summary>
public class AuthorRoleModelBinder : IModelBinder
{
    /// <summary>
    /// Wiąże wartość pola formularza z instancją <see cref="AuthorRole"/>.
    /// </summary>
    /// <param name="bindingContext">Kontekst bindowania modelu.</param>
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        ArgumentNullException.ThrowIfNull(bindingContext);

        var modelName = bindingContext.ModelName;

        // Próbuje pobrać wartość argumentu na podstawie jego nazwy.
        var valueProviderResult = bindingContext.ValueProvider.GetValue(modelName);

        if (valueProviderResult == ValueProviderResult.None)
        {
            return Task.CompletedTask;
        }

        bindingContext.ModelState.SetModelValue(modelName, valueProviderResult);

        var value = valueProviderResult.FirstValue;

        // Kończy działanie, jeśli wartość nie została przesłana.
        if (string.IsNullOrEmpty(value))
        {
            return Task.CompletedTask;
        }

        bindingContext.Result = ModelBindingResult.Success(new AuthorRole(value));

        //if (!AuthorRole.TryParse(value, out var id))
        //{
        //    // Nieprawidłowa wartość skutkowałaby błędem stanu modelu.
        //    bindingContext.ModelState.TryAddModelError(
        //        modelName, "Author Id must be an integer.");

        //    return Task.CompletedTask;
        //}

        //// Model byłby pusty, jeśli nie znaleziono wartości
        //// albo gdy identyfikator byłby spoza dozwolonego zakresu.
        //var model = _context.Authors.Find(id);
        //bindingContext.Result = ModelBindingResult.Success(model);
        return Task.CompletedTask;
    }
}
