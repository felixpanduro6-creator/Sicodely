namespace Sicodely.Models
{
    public class ComandaViewModel
    {
        public List<Mesa> Mesas { get; set; } = new List<Mesa>();
        public List<CategoriaConProductos> MenuAgrupado { get; set; } = new List<CategoriaConProductos>();
    }

    public class CategoriaConProductos
    {
        public int CategoriaId { get; set; }
        public string CategoriaNombre { get; set; } = string.Empty;
        public List<Producto> Productos { get; set; } = new List<Producto>();
    }
}