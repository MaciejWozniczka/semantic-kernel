namespace Chat.Plugins;

/// <summary>
/// Udostępnia funkcję zwracającą bieżącą datę i godzinę.
/// </summary>
public class GetDateTime
{
    /// <summary>
    /// Zwraca bieżącą datę i godzinę wraz ze strefą czasową.
    /// </summary>
    /// <returns>Sformatowana data i godzina.</returns>
    [KernelFunction("get_current_date_time")]
    [Description("Get my current date and time with time zone")]
    [return: Description("date time formatted as dddd, MMMM dd, yyyy HH:mm:ss zzz")]
    public string GetCurrentDateTime()
    {
        return DateTime.Now.ToString("dddd, MMMM dd, yyyy HH:mm:ss zzz");
    }
}
