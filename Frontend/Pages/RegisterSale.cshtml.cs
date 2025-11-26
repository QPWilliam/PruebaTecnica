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

    // Nueva propiedad para asp-items
    public IEnumerable<SelectListItem> ClientSelectList { get; set; } = Enumerable.Empty<SelectListItem>();

    [BindProperty]
    public int SelectedClienteId { get; set; }

    [BindProperty]
    public string CartJson { get; set; } = "";

    public async Task OnGetAsync()
    {
        var client = _httpFactory.CreateClient("api");

        var respClients = await client.GetAsync("/api/ventas/clientes");
        if (respClients.IsSuccessStatusCode)
        {
            Clients = await respClients.Content.ReadFromJsonAsync<List<ClientDto>>() ?? new();
            ClientSelectList = Clients
                .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = $"{c.Nombre} ({c.Email})" })
                .ToList();
        }

        var respProducts = await client.GetAsync("/api/ventas/productos");
        if (respProducts.IsSuccessStatusCode)
            Products = await respProducts.Content.ReadFromJsonAsync<List<ProductDto>>() ?? new();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (SelectedClienteId == 0)
        {
            ModelState.AddModelError(string.Empty, "Debe seleccionar un cliente.");
            await OnGetAsync();
            return Page();
        }

        string jsonString = string.IsNullOrEmpty(this.CartJson) ? "[]" : this.CartJson;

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

        var client = _httpFactory.CreateClient("api");
        var resp = await client.PostAsJsonAsync("/api/ventas", payload);

        if (resp.IsSuccessStatusCode)
        {
            // redirigir a historial del cliente
            return RedirectToPage("/History", new { clienteId = SelectedClienteId });
        }

        // mostrar error
        ModelState.AddModelError("", $"Error al registrar: {(int)resp.StatusCode} {resp.ReasonPhrase}");
        await OnGetAsync();
        return Page();
    }
}