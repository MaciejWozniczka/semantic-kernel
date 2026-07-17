namespace Chat.ModelBinders;

/// <summary>
/// Dostarcza binder modelu dla typu <see cref="AuthorRole"/>.
/// </summary>
public class AuthorRoleBinderProvider : IModelBinderProvider
{
    /// <summary>
    /// Zwraca binder dla typu <see cref="AuthorRole"/>, jeśli jest wymagany.
    /// </summary>
    /// <param name="context">Kontekst dostawcy binderów.</param>
    /// <returns>Binder dla <see cref="AuthorRole"/> albo <c>null</c>.</returns>
    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return context.Metadata.ModelType == typeof(AuthorRole) ? new BinderTypeModelBinder(typeof(AuthorRoleModelBinder)) : null;
    }
}
