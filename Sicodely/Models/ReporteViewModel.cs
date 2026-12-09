using System;
using System.Collections.Generic;

namespace Sicodely.Models
{
    public class ReporteViewModel
    {
        public DateTime FechaInicio { get; set; }
        public DateTime FechaFin { get; set; }

        public decimal TotalVentas { get; set; }
        public int CantidadPedidos { get; set; }

        public decimal TotalPendiente { get; set; }
        public int CantidadPendientes { get; set; }

        public decimal TotalEfectivo { get; set; }
        public decimal TotalQR { get; set; }
        public decimal TotalTarjeta { get; set; }

        public List<ReporteProductoDto> TopProductos { get; set; } = new List<ReporteProductoDto>();
    }

    public class ReporteProductoDto
    {
        public string NombreProducto { get; set; } = string.Empty;
        public int CantidadVendida { get; set; }
        public decimal TotalRecaudado { get; set; }
    }
}