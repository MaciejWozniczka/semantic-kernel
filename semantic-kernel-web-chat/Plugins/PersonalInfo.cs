namespace Chat.Plugins;

/// <summary>
/// Udostępnia przykładowe dane osobowe jako funkcję Semantic Kernel.
/// </summary>
public class PersonalInfo
{
    /// <summary>
    /// Zwraca podstawowe informacje osobowe.
    /// </summary>
    /// <returns>Obiekt z danymi osobowymi.</returns>
    [KernelFunction("get_my_information")]
    [Description("call this when my information is needed including name, address, location or birthdate")]
    [return: Description("returns my name, address, location and birthdate formated as JSON")]
    public Info GetInfo() => new Info();
}

/// <summary>
/// Reprezentuje podstawowe informacje osobowe.
/// </summary>
public class Info
{
    /// <summary>
    /// Imię użytkownika.
    /// </summary>
    public string Name { get => "Maciej"; }

    /// <summary>
    /// Data urodzenia użytkownika.
    /// </summary>
    public DateTime Birthdate { get => new DateTime(1994, 4, 1); }

    /// <summary>
    /// Adres użytkownika.
    /// </summary>
    public string Address { get => "Poznań, Polska"; }
}
