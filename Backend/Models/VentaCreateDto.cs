namespace Backend.Models
{
    // Crea el DTO para la creación de una venta
    public class VentaCreateDto
    {
        public int ClienteId { get; set; }
        public List<DetalleDto> Detalles { get; set; }
    }
}
