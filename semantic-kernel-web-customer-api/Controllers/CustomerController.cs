using Microsoft.AspNetCore.Mvc;
using Customer.API.Models;
using Customer.API.Services;
using System.ComponentModel;

namespace Customer.API.Controllers;

/// <summary>
/// Zarządza danymi klientów oraz operacjami wykonywanymi na nich.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class CustomerController : ControllerBase
{
    private readonly CustomerRepository _repository;
    private readonly ILogger<CustomerController> _logger;

    /// <summary>
    /// Tworzy kontroler odpowiedzialny za obsługę klientów.
    /// </summary>
    /// <param name="repository">Repozytorium przechowujące dane klientów.</param>
    /// <param name="logger">Logger kontrolera.</param>
    public CustomerController(CustomerRepository repository, ILogger<CustomerController> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    /// <summary>
    /// Pobiera wszystkich klientów.
    /// </summary>
    /// <returns>Lista wszystkich klientów.</returns>
    /// <response code="200">Zwraca listę klientów.</response>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<Models.Customer>), StatusCodes.Status200OK)]
    public IActionResult GetAll()
    {
        return Ok(_repository.GetAll());
    }

    /// <summary>
    /// Pobiera klienta na podstawie identyfikatora.
    /// </summary>
    /// <param name="id">Identyfikator klienta do pobrania.</param>
    /// <returns>Dane wskazanego klienta.</returns>
    /// <response code="200">Zwraca wskazanego klienta.</response>
    /// <response code="404">Zwraca, gdy klient nie został znaleziony.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(Models.Customer), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult GetById(int id)
    {
        var customer = _repository.GetById(id);
        if (customer == null) return NotFound();
        return Ok(customer);
    }

    /// <summary>
    /// Wyszukuje klientów po nazwie firmy.
    /// </summary>
    /// <param name="companyName">Nazwa firmy używana do wyszukiwania.</param>
    /// <returns>Lista pasujących klientów.</returns>
    /// <response code="200">Zwraca listę znalezionych klientów.</response>
    [HttpGet("search")]
    [ProducesResponseType(typeof(IEnumerable<Models.Customer>), StatusCodes.Status200OK)]
    public IActionResult Search([FromQuery] string companyName)
    {
        return Ok(_repository.SearchByName(companyName));
    }

    /// <summary>
    /// Tworzy nowego klienta.
    /// </summary>
    /// <param name="customer">Dane klienta do utworzenia.</param>
    /// <returns>Utworzony klient.</returns>
    /// <response code="201">Zwraca nowo utworzonego klienta.</response>
    /// <response code="400">Zwraca, gdy dane klienta są nieprawidłowe.</response>
    [HttpPost]
    [ProducesResponseType(typeof(Models.Customer), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public IActionResult Create(Models.Customer customer)
    {
        _repository.Add(customer);
        return CreatedAtAction(nameof(GetById), new { id = customer.Id }, customer);
    }

    /// <summary>
    /// Aktualizuje istniejącego klienta.
    /// </summary>
    /// <param name="id">Identyfikator klienta do aktualizacji.</param>
    /// <param name="customer">Zaktualizowane dane klienta.</param>
    /// <returns>Pustą odpowiedź przy powodzeniu.</returns>
    /// <response code="204">Zwraca, gdy klient został poprawnie zaktualizowany.</response>
    /// <response code="400">Zwraca, gdy identyfikator w adresie nie zgadza się z identyfikatorem klienta.</response>
    /// <response code="404">Zwraca, gdy klient nie został znaleziony.</response>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult Update(int id, Models.Customer customer)
    {
        if (id != customer.Id) return BadRequest();

        var success = _repository.Update(customer);
        if (!success) return NotFound();

        return NoContent();
    }

    /// <summary>
    /// Usuwa wskazanego klienta.
    /// </summary>
    /// <param name="id">Identyfikator klienta do usunięcia.</param>
    /// <returns>Pustą odpowiedź przy powodzeniu.</returns>
    /// <response code="204">Zwraca, gdy klient został poprawnie usunięty.</response>
    /// <response code="404">Zwraca, gdy klient nie został znaleziony.</response>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult Delete(int id)
    {
        var success = _repository.Delete(id);
        if (!success) return NotFound();

        return NoContent();
    }
}
