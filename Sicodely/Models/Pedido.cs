using Sicodely.Models;

public class Pedido
{
    public int Id { get; set; }
    public int MesaId { get; set; }
    public int MeseroId { get; set; }
    public string Estado { get; set; } = "Pendiente";
    public string? MetodoPago { get; set; }
    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
    public decimal Total { get; set; }

    // --- NUEVA PROPIEDAD ---
    public string? Observacion { get; set; }

    // Propiedades de navegación
    public Mesa? Mesa { get; set; }
    public Usuario? Mesero { get; set; }
    public List<PedidoDetalle> Detalles { get; set; } = new List<PedidoDetalle>();
}