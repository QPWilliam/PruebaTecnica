namespace Backend.Models
{
    // Crea el DTO para los detalles de la orden
    public class DetalleDto
    {
        public int ProductoId { get; set; }
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
    }
}
