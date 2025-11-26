using System.Collections.Generic;

namespace Frontend.Models
{
    // DTO para crear una venta con detalles
    public class VentaCreateDto
    {
        public int ClienteId { get; set; }
        public List<DetalleDto> Detalles { get; set; } = new();
    }
}
