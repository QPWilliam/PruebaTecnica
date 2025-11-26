using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Frontend.Models;

public class RegisterSaleModel : PageModel
{
    private readonly IHttpClientFactory _httpFactory;

    public RegisterSaleModel(IHttpClientFactory httpFactory)
    {
        _httpFactory = httpFactory;
    }

    public List<ClientDto> Clients { get; set; } = new();
    public List<ProductDto> Products { get; set; } = new();

    // SelectList para el dropdown de clientes
    public IEnumerable<SelectListItem> ClientSelectList { get; set; } = Enumerable.Empty<SelectListItem>();

    [BindProperty]
    public int SelectedClienteId { get; set; }

    [BindProperty]
    public string CartJson { get; set; } = "";

    // Cargar clientes y productos al cargar la página
    public async Task OnGetAsync()
    {
        var client = _httpFactory.CreateClient("api");

        // Obtener la lista de clientes
        var respClients = await client.GetAsync("/api/ventas/clientes");
        if (respClients.IsSuccessStatusCode)
        {
            Clients = await respClients.Content.ReadFromJsonAsync<List<ClientDto>>() ?? new();
            ClientSelectList = Clients
                .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = $"{c.Nombre} ({c.Email})" })
                .ToList();
        }

        // Obtener la lista de productos
        var respProducts = await client.GetAsync("/api/ventas/productos");
        if (respProducts.IsSuccessStatusCode)
            Products = await respProducts.Content.ReadFromJsonAsync<List<ProductDto>>() ?? new();
    }

    // Manejar el envío del formulario para registrar la venta
    public async Task<IActionResult> OnPostAsync()
    {
        if (SelectedClienteId == 0)
        {
            ModelState.AddModelError(string.Empty, "Debe seleccionar un cliente.");
            await OnGetAsync();
            return Page();
        }

        string jsonString = string.IsNullOrEmpty(this.CartJson) ? "[]" : this.CartJson;

        // Deserializar el carrito desde JSON
        var cart = JsonSerializer.Deserialize<List<DetalleDto>>(
            jsonString,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
        ) ?? new List<DetalleDto>();

        if (cart.Count == 0)
        {
            ModelState.AddModelError(string.Empty, "No se puede registrar una venta con el carrito vacío.");
            await OnGetAsync();
            return Page();
        }

        var payload = new VentaCreateDto
        {
            ClienteId = SelectedClienteId,
            Detalles = cart
        };

        // Enviar la solicitud POST para registrar la venta
        var client = _httpFactory.CreateClient("api");
        var resp = await client.PostAsJsonAsync("/api/ventas", payload);

        if (resp.IsSuccessStatusCode)
        {
            // Redirigir a historial del cliente
            return RedirectToPage("/History", new { clienteId = SelectedClienteId });
        }

        // Mostrar error
        ModelState.AddModelError("", $"Error al registrar: {(int)resp.StatusCode} {resp.ReasonPhrase}");
        await OnGetAsync();
        return Page();
    }
}