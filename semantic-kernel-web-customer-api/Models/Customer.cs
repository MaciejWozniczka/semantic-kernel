using System.ComponentModel.DataAnnotations;

namespace Customer.API.Models;

/// <summary>
/// Reprezentuje klienta przechowywanego i zwracanego przez API.
/// </summary>
public class Customer
{
    /// <summary>
    /// Unikalny identyfikator klienta.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Nazwa klienta lub firmy.
    /// </summary>
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Adres ulicy klienta.
    /// </summary>
    [Required]
    [StringLength(200)]
    public string Address { get; set; } = string.Empty;

    /// <summary>
    /// Miasto klienta.
    /// </summary>
    [Required]
    [StringLength(100)]
    public string City { get; set; } = string.Empty;

    /// <summary>
    /// Stan lub region klienta.
    /// </summary>
    [Required]
    [StringLength(50)]
    public string State { get; set; } = string.Empty;

    /// <summary>
    /// Kod pocztowy klienta.
    /// </summary>
    [Required]
    [StringLength(20)]
    public string Zip { get; set; } = string.Empty;

    /// <summary>
    /// Adres e-mail klienta.
    /// </summary>
    [EmailAddress]
    [StringLength(100)]
    public string? Email { get; set; }
}
