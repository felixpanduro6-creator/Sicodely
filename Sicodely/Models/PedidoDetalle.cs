namespace Sicodely.Models
{
    public class PedidoDetalle
    {
        public int Id { get; set; }
        public int PedidoId { get; set; }
        public int ProductoId { get; set; }
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public string? Notas { get; set; }

        // Propiedades de navegación
        public Pedido? Pedido { get; set; }
        public Producto? Producto { get; set; }
    }
}