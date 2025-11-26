namespace Frontend.Models
{
    // DTO para representar el detalle de una venta
    public class DetalleDto
    {
        public int ProductoId { get; set; }
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
    }
}
