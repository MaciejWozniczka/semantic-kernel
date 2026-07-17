namespace Chat.ModelBinders;

public class AuthorRoleBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return context.Metadata.ModelType == typeof(AuthorRole) ? new BinderTypeModelBinder(typeof(AuthorRoleModelBinder)) : null;
    }
}