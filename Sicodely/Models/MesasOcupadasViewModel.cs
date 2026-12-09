using System.Collections.Generic;

namespace Sicodely.Models
{
    public class MesasOcupadasViewModel
    {
        public List<Mesa> Mesas { get; set; } = new List<Mesa>();
        public List<Pedido> Pedidos { get; set; } = new List<Pedido>();
    }
}