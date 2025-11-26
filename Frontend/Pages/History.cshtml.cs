using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Frontend.Models;

namespace Frontend.Pages
{
    public class HistoryModel : PageModel
    {
        private readonly IHttpClientFactory _httpFactory;

        public HistoryModel(IHttpClientFactory httpFactory)
        {
            _httpFactory = httpFactory;
        }

        public List<ClientDto> Clients { get; set; } = new();
        public List<SaleLineDto> Sales { get; set; } = new();

        [BindProperty(SupportsGet = true)]
        public int SelectedClienteId { get; set; }

        // Cargar clientes y ventas al cargar la página
        public async Task OnGetAsync()
        {
            var client = _httpFactory.CreateClient("api");

            // Obtener la lista de clientes
            var respClients = await client.GetAsync("/api/ventas/clientes");
            if (respClients.IsSuccessStatusCode)
                Clients = await respClients.Content.ReadFromJsonAsync<List<ClientDto>>() ?? new();

            if (SelectedClienteId != 0)
            {
                // Obtener el historial de ventas para el cliente seleccionado
                var resp = await client.GetAsync($"/api/ventas/cliente/{SelectedClienteId}");
                if (resp.IsSuccessStatusCode)
                {
                    Sales = await resp.Content.ReadFromJsonAsync<List<SaleLineDto>>() ?? new();
                }
            }
        }
    }
}