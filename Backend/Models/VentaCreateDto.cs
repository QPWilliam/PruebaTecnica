namespace Backend.Models
{
    public class VentaCreateDto
    {
        public int ClienteId { get; set; }
        public List<DetalleDto> Detalles { get; set; }
    }
}
