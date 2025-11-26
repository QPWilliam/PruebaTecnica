using System;
using Frontend.Models;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.RazorPages;

public class ProductsModel : PageModel
{
    private readonly IHttpClientFactory _httpFactory;

    public ProductsModel(IHttpClientFactory httpFactory)
    {
        _httpFactory = httpFactory;
    }

    public List<ProductDto> Products { get; set; } = new();

    // Cargar la lista de productos al cargar la página
    public async Task OnGetAsync()
    {
        var client = _httpFactory.CreateClient("api");
        // Realizar una solicitud GET a la API para obtener los productos
        var resp = await client.GetAsync("/api/ventas/productos");
        if (resp.IsSuccessStatusCode)
        {
            var stream = await resp.Content.ReadAsStreamAsync();
            Products = await JsonSerializer.DeserializeAsync<List<ProductDto>>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                       ?? new List<ProductDto>();
        }
    }
}