namespace Sicodely.Models
{
    public class Producto
    {
        public int Id { get; set; }
        public int CategoriaId { get; set; }
        public string Nombre { get; set; } = string.Empty;

        // Precios (nullable porque no todos los productos tienen todas las presentaciones)
        public decimal? Precio { get; set; }           // Vaso Agua
        public decimal? PrecioJarra { get; set; }      // Jarra Agua
        public decimal? PrecioLeche { get; set; }      // Vaso Leche
        public decimal? PrecioJarraLeche { get; set; } // Jarra Leche

        public string? Descripcion { get; set; }
        public bool Activo { get; set; } = true;
    }
}