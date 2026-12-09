namespace Sicodely.Models
{
    public class PedidoRequest
    {
        public int MesaId { get; set; }
        public string? NombreMesero { get; set; }
        public string? Observacion { get; set; } // <-- ESTO ES VITAL
        public List<ItemPedidoRequest> Items { get; set; } = new List<ItemPedidoRequest>();
    }

    public class ItemPedidoRequest
    {
        public int ProductoId { get; set; }
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public string? Notas { get; set; }
    }
}