namespace Chat.Models;

/// <summary>
/// Reprezentuje dane formularza oraz historię rozmowy w czacie.
/// </summary>
public class ChatModel
{
    /// <summary>
    /// Tworzy pusty model czatu.
    /// </summary>
    public ChatModel()
    {
    }

    /// <summary>
    /// Tworzy model czatu z wiadomością systemową inicjalizującą rozmowę.
    /// </summary>
    /// <param name="systemMessage">Treść wiadomości systemowej.</param>
    public ChatModel(string systemMessage)
    {
        ChatHistory = new ChatHistory(systemMessage);
    }

    /// <summary>
    /// Historia wiadomości w bieżącej rozmowie.
    /// </summary>
    public ChatHistory ChatHistory { get; set; } = [];

    /// <summary>
    /// Treść promptu wpisanego przez użytkownika.
    /// </summary>
    public string Prompt { get; set; } = string.Empty;

}
