namespace Chat.Models;

/// <summary>
/// Model widoku błędu.
/// </summary>
public class ErrorViewModel
{
    /// <summary>
    /// Identyfikator bieżącego żądania.
    /// </summary>
    public string? RequestId { get; set; }

    /// <summary>
    /// Określa, czy identyfikator żądania powinien zostać pokazany.
    /// </summary>
    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}
