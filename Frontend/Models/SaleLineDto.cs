using System;

namespace Frontend.Models
{
    // DTO para representar una línea de venta
    public class SaleLineDto
    {
        public int VentaId { get; set; }
        public DateTime Fecha { get; set; }
        public int DetalleId { get; set; }
        public int ProductoId { get; set; }
        public string ProductoNombre { get; set; } = string.Empty;
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal TotalLinea { get; set; }
    }
}
