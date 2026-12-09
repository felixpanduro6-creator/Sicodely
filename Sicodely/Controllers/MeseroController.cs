using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Sicodely.Data;
using Sicodely.Models;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Sicodely.Controllers
{
    [Authorize(Roles = "Mesero")]
    public class MeseroController : Controller
    {
        private readonly AppDbContext _context;

        public MeseroController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Comanda()
        {
            var categorias = await _context.Categorias.ToListAsync();
            var productos = await _context.Productos.Where(p => p.Activo).ToListAsync();

            var menuAgrupado = categorias.Select(cat => new CategoriaConProductos
            {
                CategoriaId = cat.Id,
                CategoriaNombre = cat.Nombre,
                Productos = productos.Where(p => p.CategoriaId == cat.Id).ToList()
            }).Where(c => c.Productos.Any()).ToList();

            var viewModel = new ComandaViewModel
            {
                Mesas = await _context.Mesas.ToListAsync(),
                MenuAgrupado = menuAgrupado
            };

            return View(viewModel);
        }

        [HttpPost]
        public async Task<IActionResult> CrearPedido([FromBody] PedidoRequest request)
        {
            if (request == null || request.Items == null || !request.Items.Any())
                return BadRequest(new { mensaje = "El pedido está vacío." });

            try
            {
                var mesa = await _context.Mesas.FindAsync(request.MesaId);
                if (mesa == null) return BadRequest(new { mensaje = "Mesa no encontrada." });

                var mesero = await _context.Usuarios
                    .FirstOrDefaultAsync(u => (u.NombreCompleto == request.NombreMesero || u.NombreUsuario == request.NombreMesero)
                                              && u.Rol == "Mesero" && u.Activo);

                if (mesero == null)
                {
                    var meseroCorreo = User.Identity?.Name;
                    mesero = await _context.Usuarios.FirstOrDefaultAsync(u => u.NombreUsuario == meseroCorreo);
                }

                if (mesero == null) return Unauthorized(new { mensaje = "No se pudo identificar al mesero." });

                // ✅ Guardamos con la fecha local (SIN conversión UTC)
                var nuevoPedido = new Pedido
                {
                    MesaId = request.MesaId,
                    MeseroId = mesero.Id,
                    Estado = "Pendiente",
                    FechaCreacion = DateTime.Now,
                    Total = 0,
                    Observacion = request.Observacion
                };

                _context.Pedidos.Add(nuevoPedido);
                await _context.SaveChangesAsync();

                decimal total = 0;

                foreach (var item in request.Items)
                {
                    var producto = await _context.Productos.FindAsync(item.ProductoId);
                    if (producto != null)
                    {
                        decimal precioUnitario = producto.Precio ?? 0;

                        if (!string.IsNullOrEmpty(item.Notas))
                        {
                            if (item.Notas.Contains("Jarra Leche") && producto.PrecioJarraLeche.HasValue)
                                precioUnitario = producto.PrecioJarraLeche.Value;
                            else if (item.Notas.Contains("Leche") && producto.PrecioLeche.HasValue)
                                precioUnitario = producto.PrecioLeche.Value;
                            else if (item.Notas.Contains("Jarra") && producto.PrecioJarra.HasValue)
                                precioUnitario = producto.PrecioJarra.Value;

                            if (item.Notas.Contains("Frappeado"))
                            {
                                if (item.Notas.Contains("Vaso")) precioUnitario += 2;
                                if (item.Notas.Contains("Jarra")) precioUnitario += 5;
                            }
                        }

                        var nuevoDetalle = new PedidoDetalle
                        {
                            PedidoId = nuevoPedido.Id,
                            ProductoId = producto.Id,
                            Cantidad = item.Cantidad,
                            PrecioUnitario = precioUnitario,
                            Notas = item.Notas
                        };

                        _context.PedidoDetalles.Add(nuevoDetalle);
                        total += (precioUnitario * item.Cantidad);
                    }
                }

                nuevoPedido.Total = total;
                _context.Pedidos.Update(nuevoPedido);
                mesa.Estado = "Ocupada";
                _context.Mesas.Update(mesa);

                await _context.SaveChangesAsync();

                return Ok(new { mensaje = "Pedido enviado a cocina con éxito.", pedidoId = nuevoPedido.Id });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { mensaje = $"ERROR REAL: {ex.Message}" });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GenerarComandaPdf(int pedidoId)
        {
            var pedido = await _context.Pedidos
                .Include(p => p.Detalles).ThenInclude(d => d.Producto)
                .Include(p => p.Mesa)
                .Include(p => p.Mesero)
                .FirstOrDefaultAsync(p => p.Id == pedidoId);

            if (pedido == null) return NotFound();

            QuestPDF.Settings.License = LicenseType.Community;

            var logoPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "logo.jpg");
            var secondaryColor = "#8B5E3C";
            var textColor = "#1A1211";
            var lightGrey = "#F2F2F2";

            var detallesAgrupados = pedido.Detalles
                .GroupBy(d => new { d.ProductoId, d.PrecioUnitario, d.Notas })
                .Select(g => new
                {
                    ProductoNombre = g.First().Producto?.Nombre ?? "Desconocido",
                    Cantidad = g.Sum(x => x.Cantidad),
                    PrecioUnitario = g.First().PrecioUnitario,
                    Notas = g.First().Notas
                }).ToList();

            int cantidadItems = detallesAgrupados.Count;
            float dynamicHeight = 150 + (cantidadItems * 12);

            var pdf = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(80, dynamicHeight, Unit.Millimetre);
                    page.Margin(5);
                    page.DefaultTextStyle(x => x.FontSize(9).FontFamily("Lato").FontColor(textColor));

                    page.Header().Column(col =>
                    {
                        if (System.IO.File.Exists(logoPath))
                            col.Item().AlignCenter().PaddingTop(2).Height(45).Image(logoPath).FitArea();
                        else
                            col.Item().AlignCenter().PaddingTop(10).Text("SICODELY").FontSize(18).Bold();

                        col.Item().PaddingTop(5).AlignCenter()
                            .Text("COMANDA").FontSize(14).Bold().LetterSpacing(0.1f);

                        col.Item().PaddingTop(2).AlignCenter()
                            .Text("Café · Comida · Coctel").FontSize(7).FontColor(secondaryColor);

                        col.Item().PaddingVertical(5).LineHorizontal(1).LineColor(secondaryColor);
                    });

                    page.Content().PaddingVertical(5).Column(col =>
                    {
                        col.Item().Row(row =>
                        {
                            row.RelativeItem().Text($"PEDIDO: #{pedido.Id:D4}").Bold();
                            row.RelativeItem().AlignRight().Text($"MESA: {pedido.Mesa?.NumeroMesa:D2}").Bold();
                        });
                        col.Item().Text($"FECHA: {pedido.FechaCreacion:dd/MM/yyyy HH:mm}");
                        col.Item().Text($"MESERO: {pedido.Mesero?.NombreCompleto ?? pedido.Mesero?.NombreUsuario}");

                        col.Item().PaddingVertical(5).LineHorizontal(0.5f).LineColor(Colors.Grey.Medium);

                        col.Item().Background(lightGrey).Padding(3).Row(row =>
                        {
                            row.ConstantItem(25).Text("CANT.").Bold().FontSize(8);
                            row.RelativeItem().Text("PRODUCTO").Bold().FontSize(8);
                            row.ConstantItem(45).AlignRight().Text("PRECIO").Bold().FontSize(8);
                        });

                        if (detallesAgrupados.Any())
                        {
                            foreach (var detalle in detallesAgrupados)
                            {
                                col.Item().PaddingVertical(4).Row(row =>
                                {
                                    row.ConstantItem(25).Text(detalle.Cantidad.ToString()).FontSize(9);
                                    string nombreProducto = detalle.ProductoNombre;
                                    if (!string.IsNullOrEmpty(detalle.Notas))
                                        nombreProducto += $"\n({detalle.Notas})";
                                    row.RelativeItem().Text(nombreProducto).FontSize(9).LineHeight(1.2f);
                                    row.ConstantItem(45).AlignRight().Text($"Bs. {(detalle.Cantidad * detalle.PrecioUnitario):0.00}").FontSize(9);
                                });

                                if (detalle != detallesAgrupados.Last())
                                {
                                    col.Item().PaddingVertical(2).LineHorizontal(0.5f)
                                        .LineColor(Colors.Grey.Lighten2)
                                        .LineDashPattern(new float[] { 2, 2 });
                                }
                            }
                        }
                        else
                        {
                            col.Item().PaddingVertical(10).AlignCenter().Text("No hay productos registrados en este pedido.").FontSize(8).Italic();
                        }

                        col.Item().PaddingVertical(5).LineHorizontal(1).LineColor(secondaryColor);

                        col.Item().AlignRight().Row(row =>
                        {
                            row.ConstantItem(60).Text("TOTAL:").Bold().FontSize(11);
                            row.ConstantItem(60).AlignRight().Text($"Bs. {pedido.Total:0.00}").Bold().FontSize(13);
                        });

                        col.Item().PaddingTop(10).Text("OBSERVACIÓN:").Bold().FontSize(9).FontColor(secondaryColor);
                        col.Item().PaddingTop(2).Text(string.IsNullOrEmpty(pedido.Observacion) ? "________________________________________________" : pedido.Observacion)
                            .FontSize(9).Italic().LineHeight(1.5f);
                        col.Item().PaddingTop(5).LineHorizontal(0.5f).LineColor(Colors.Grey.Medium);

                        col.Item().PaddingTop(15).AlignCenter().Text("DATOS FACTURA").Bold().FontSize(10).FontColor(secondaryColor);

                        col.Item().PaddingTop(10).Text("NIT / CI:").Bold().FontSize(9);
                        col.Item().PaddingTop(2).LineHorizontal(1).LineColor(Colors.Grey.Darken2);

                        col.Item().PaddingTop(10).Text("NOMBRE:").Bold().FontSize(9);
                        col.Item().PaddingTop(2).LineHorizontal(1).LineColor(Colors.Grey.Darken2);

                        col.Item().PaddingTop(10).Text("CORREO:").Bold().FontSize(9);
                        col.Item().PaddingTop(2).LineHorizontal(1).LineColor(Colors.Grey.Darken2);
                    });

                    page.Footer().Column(col =>
                    {
                        col.Item().LineHorizontal(1).LineColor(secondaryColor);
                        col.Item().PaddingTop(5).AlignCenter().Text("SICODELY").Bold().FontSize(10).FontColor(secondaryColor);
                        col.Item().AlignCenter().Text("¡Gracias por preferirnos!").FontSize(7).FontColor(Colors.Grey.Medium);
                    });
                });
            });

            var pdfBytes = pdf.GeneratePdf();
            return File(pdfBytes, "application/pdf");
        }

        [HttpGet]
        public async Task<IActionResult> MesasOcupadas()
        {
            var pedidosActivos = await _context.Pedidos
                .Include(p => p.Mesa)
                .Include(p => p.Mesero)
                .Include(p => p.Detalles).ThenInclude(d => d.Producto)
                .Where(p => p.Estado != "Pagado")
                .OrderByDescending(p => p.FechaCreacion)
                .ToListAsync();

            var pedidosUnicos = pedidosActivos
                .GroupBy(p => p.MesaId)
                .Select(g => g.OrderByDescending(p => p.FechaCreacion).First())
                .ToList();

            var mesasOcupadas = await _context.Mesas
                .Where(m => m.Estado != "Libre")
                .ToListAsync();

            var viewModel = new MesasOcupadasViewModel
            {
                Mesas = mesasOcupadas,
                Pedidos = pedidosUnicos
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CobrarPedido([FromBody] CobrarRequest request)
        {
            if (request == null) return BadRequest(new { mensaje = "Datos inválidos." });

            var pedido = await _context.Pedidos.Include(p => p.Mesa).FirstOrDefaultAsync(p => p.Id == request.PedidoId);
            if (pedido == null) return BadRequest(new { mensaje = "Pedido no encontrado." });

            pedido.Estado = "Pagado";
            pedido.MetodoPago = request.MetodoPago;

            if (pedido.Mesa != null)
            {
                pedido.Mesa.Estado = "Libre";
                _context.Mesas.Update(pedido.Mesa);
            }

            _context.Pedidos.Update(pedido);
            await _context.SaveChangesAsync();

            return Ok(new { mensaje = $"Mesa cobrada con {request.MetodoPago}. ¡Mesa liberada!" });
        }

        [HttpGet]
        public async Task<IActionResult> Reportes(DateTime? fechaInicio, DateTime? fechaFin)
        {
            var correoMesero = User.Identity?.Name;
            var mesero = await _context.Usuarios.FirstOrDefaultAsync(u => u.NombreUsuario == correoMesero);
            int meseroId = mesero?.Id ?? -1;

            var hoy = DateTime.Now;
            var inicioLocal = fechaInicio ?? hoy.Date;
            var finLocal = fechaFin ?? hoy;

            // ✅ Usamos las fechas locales puras
            var inicioDelDia = inicioLocal.Date;
            var finDelDia = finLocal.Date.AddDays(1).AddTicks(-1);

            var todosLosPedidos = await _context.Pedidos
                .Include(p => p.Detalles).ThenInclude(d => d.Producto)
                .Where(p => p.FechaCreacion >= inicioDelDia && p.FechaCreacion <= finDelDia)
                .ToListAsync();

            var pedidosPendientes = todosLosPedidos.Where(p => p.Estado == "Pendiente").ToList();

            // En el método Reportes (Web)
            var pedidosPagados = todosLosPedidos
                .Where(p => p.Estado == "Pagado") // <-- Quitar el filtro de MeseroId
                .ToList();

            var detallesParaTop = pedidosPendientes.SelectMany(p => p.Detalles)
                .Concat(pedidosPagados.SelectMany(p => p.Detalles))
                .ToList();

            var viewModel = new ReporteViewModel
            {
                FechaInicio = inicioLocal,
                FechaFin = finLocal,

                TotalEfectivo = pedidosPagados.Where(p => p.MetodoPago == "Efectivo").Sum(p => p.Total),
                TotalQR = pedidosPagados.Where(p => p.MetodoPago == "QR").Sum(p => p.Total),
                TotalTarjeta = pedidosPagados.Where(p => p.MetodoPago == "Tarjeta").Sum(p => p.Total),

                TotalPendiente = pedidosPendientes.Sum(p => p.Total),
                CantidadPendientes = pedidosPendientes.Count,

                TotalVentas = pedidosPagados.Sum(p => p.Total) + pedidosPendientes.Sum(p => p.Total),
                CantidadPedidos = pedidosPagados.Count + pedidosPendientes.Count
            };

            viewModel.TopProductos = detallesParaTop
                .GroupBy(d => d.Producto?.Nombre ?? "Desconocido")
                .Select(g => new ReporteProductoDto
                {
                    NombreProducto = g.Key,
                    CantidadVendida = g.Sum(d => d.Cantidad),
                    TotalRecaudado = g.Sum(d => d.Cantidad * d.PrecioUnitario)
                }).OrderByDescending(p => p.CantidadVendida).Take(10).ToList();

            ViewBag.NombreMesero = mesero?.NombreCompleto ?? correoMesero;
            return View(viewModel);
        }

        [HttpGet]
        public async Task<IActionResult> GenerarReportePdf(DateTime? fechaInicio, DateTime? fechaFin, string nombreMesero)
        {
            var nombreCompleto = nombreMesero;
            var meseroId = -1;

            if (string.IsNullOrEmpty(nombreCompleto))
            {
                var correoMesero = User.Identity?.Name;
                var mesero = await _context.Usuarios.FirstOrDefaultAsync(u => u.NombreUsuario == correoMesero);
                meseroId = mesero?.Id ?? -1;
                nombreCompleto = mesero?.NombreCompleto ?? correoMesero ?? "Desconocido";
            }
            else
            {
                var mesero = await _context.Usuarios.FirstOrDefaultAsync(u => u.NombreCompleto == nombreCompleto);
                meseroId = mesero?.Id ?? -1;
            }

            var hoy = DateTime.Now;
            var inicioLocal = fechaInicio ?? hoy.Date;
            var finLocal = fechaFin ?? hoy;

            // ✅ Mismas fechas locales puras
            var inicioDelDia = inicioLocal.Date;
            var finDelDia = finLocal.Date.AddDays(1).AddTicks(-1);

            var todosLosPedidos = await _context.Pedidos
                .Include(p => p.Detalles).ThenInclude(d => d.Producto)
                .Include(p => p.Mesa)
                .Where(p => p.FechaCreacion >= inicioDelDia && p.FechaCreacion <= finDelDia)
                .ToListAsync();

            var pedidosPendientes = todosLosPedidos.Where(p => p.Estado == "Pendiente").ToList();
            var totalPendiente = pedidosPendientes.Sum(p => p.Total);
            var cantidadPendientes = pedidosPendientes.Count;

            var pedidosPagados = todosLosPedidos
                .Where(p => p.Estado == "Pagado" && p.MeseroId == meseroId)
                .ToList();

            var totalVentas = pedidosPagados.Sum(p => p.Total);
            var totalEfectivo = pedidosPagados.Where(p => p.MetodoPago == "Efectivo").Sum(p => p.Total);
            var totalQR = pedidosPagados.Where(p => p.MetodoPago == "QR").Sum(p => p.Total);
            var totalTarjeta = pedidosPagados.Where(p => p.MetodoPago == "Tarjeta").Sum(p => p.Total);
            var cantidadPedidos = pedidosPagados.Count;

            var todosLosDetalles = todosLosPedidos.SelectMany(p => p.Detalles).ToList();
            var topProductos = todosLosDetalles
                .GroupBy(d => d.Producto?.Nombre ?? "Desconocido")
                .Select(g => new
                {
                    Nombre = g.Key,
                    Cantidad = g.Sum(d => d.Cantidad),
                    Total = g.Sum(d => d.Cantidad * d.PrecioUnitario)
                }).OrderByDescending(p => p.Cantidad).Take(10).ToList();

            var comandasDetalle = pedidosPagados
                .OrderBy(p => p.FechaCreacion)
                .Select(p => new
                {
                    p.Id,
                    Fecha = p.FechaCreacion,
                    Total = p.Total,
                    MetodoPago = p.MetodoPago ?? "Efectivo",
                    Mesa = p.Mesa?.NumeroMesa ?? 0
                }).ToList();

            QuestPDF.Settings.License = LicenseType.Community;
            var primaryColor = "#E89C9A";
            var darkBg = "#1A1211";
            var textLight = "#F5EFE6";
            var textMuted = "#9EAAA9";
            var logoPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "logo.jpg");

            var pdf = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(0);
                    page.DefaultTextStyle(x => x.FontSize(10).FontColor("#333333"));

                    page.Header().Background(darkBg).Padding(1.5f, Unit.Centimetre).Column(col =>
                    {
                        col.Item().Row(row =>
                        {
                            row.RelativeItem().Row(headerRow =>
                            {
                                if (System.IO.File.Exists(logoPath))
                                    headerRow.ConstantItem(65).Height(55).Image(logoPath).FitArea();

                                headerRow.RelativeItem().PaddingLeft(15).Column(c =>
                                {
                                    c.Item().Text("SICODELY").FontSize(28).Bold().FontColor(primaryColor).LetterSpacing(0.05f);
                                    c.Item().Text("CAFÉ · COMIDA · COCTEL").FontSize(10).FontColor(textMuted).LetterSpacing(0.1f);
                                });
                            });

                            row.ConstantItem(220).AlignRight().Column(c =>
                            {
                                c.Item().Text("REPORTE DE TURNO").FontSize(16).Bold().FontColor(textLight).LetterSpacing(0.05f);
                                c.Item().PaddingTop(5).Text(nombreCompleto).FontSize(12).Bold().FontColor(primaryColor);
                                c.Item().Text($"Fecha: {inicioLocal:dd/MM/yyyy}").FontSize(10).FontColor(textMuted);
                            });
                        });
                    });

                    page.Content().Padding(2, Unit.Centimetre).Column(col =>
                    {
                        col.Item().Row(row =>
                        {
                            row.RelativeItem().Background("#F9F9F9").Padding(15).Column(c =>
                            {
                                c.Item().Text("VENTAS TOTALES").FontSize(9).Bold().FontColor("#666666");
                                c.Item().PaddingTop(5).Text($"Bs. {totalVentas:0.00}").FontSize(22).Bold().FontColor(darkBg);
                            });
                            row.ConstantItem(15);
                            row.RelativeItem().Background("#F9F9F9").Padding(15).Column(c =>
                            {
                                c.Item().Text("PEDIDOS ATENDIDOS").FontSize(9).Bold().FontColor("#666666");
                                c.Item().PaddingTop(5).Text($"{cantidadPedidos}").FontSize(22).Bold().FontColor(darkBg);
                            });
                        });

                        col.Item().PaddingTop(10);
                        col.Item().Row(row =>
                        {
                            row.RelativeItem().Background("#FFF9E6").Padding(15).Column(c =>
                            {
                                c.Item().Text("PENDIENTE DE COBRO").FontSize(9).Bold().FontColor("#B8860B");
                                c.Item().PaddingTop(5).Text($"Bs. {totalPendiente:0.00}").FontSize(18).Bold().FontColor("#B8860B");
                                c.Item().Text($"{cantidadPendientes} mesas ocupadas").FontSize(8).FontColor("#666666");
                            });
                        });

                        col.Item().PaddingTop(15);
                        col.Item().Row(row =>
                        {
                            row.RelativeItem().Background("#E8F5E9").Padding(15).Column(c =>
                            {
                                c.Item().Text("EFECTIVO").FontSize(9).Bold().FontColor("#2E7D32");
                                c.Item().PaddingTop(5).Text($"Bs. {totalEfectivo:0.00}").FontSize(16).Bold().FontColor("#1B5E20");
                            });
                            row.ConstantItem(15);
                            row.RelativeItem().Background("#E0F7FA").Padding(15).Column(c =>
                            {
                                c.Item().Text("QR").FontSize(9).Bold().FontColor("#00838F");
                                c.Item().PaddingTop(5).Text($"Bs. {totalQR:0.00}").FontSize(16).Bold().FontColor("#006064");
                            });
                            row.ConstantItem(15);
                            row.RelativeItem().Background("#FCE4EC").Padding(15).Column(c =>
                            {
                                c.Item().Text("TARJETA").FontSize(9).Bold().FontColor("#C2185B");
                                c.Item().PaddingTop(5).Text($"Bs. {totalTarjeta:0.00}").FontSize(16).Bold().FontColor("#880E4F");
                            });
                        });

                        col.Item().PaddingTop(30);
                        col.Item().Text("DETALLE DE COMANDAS Y MÉTODOS DE PAGO").FontSize(12).Bold().FontColor(darkBg);
                        col.Item().PaddingTop(10).Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(1);
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(3);
                                columns.RelativeColumn(3);
                                columns.RelativeColumn(3);
                            });

                            table.Header(header =>
                            {
                                header.Cell().Background(darkBg).Padding(8).Text("#").Bold().FontColor(textLight);
                                header.Cell().Background(darkBg).Padding(8).Text("Mesa").Bold().FontColor(textLight);
                                header.Cell().Background(darkBg).Padding(8).Text("Hora").Bold().FontColor(textLight);
                                header.Cell().Background(darkBg).Padding(8).AlignRight().Text("Total").Bold().FontColor(textLight);
                                header.Cell().Background(darkBg).Padding(8).AlignRight().Text("Método").Bold().FontColor(textLight);
                            });

                            int index = 1;
                            foreach (var detalle in comandasDetalle)
                            {
                                table.Cell().BorderBottom(1).BorderColor("#EEEEEE").Padding(8).Text(index.ToString());
                                table.Cell().BorderBottom(1).BorderColor("#EEEEEE").Padding(8).Text($"Mesa {detalle.Mesa}");
                                table.Cell().BorderBottom(1).BorderColor("#EEEEEE").Padding(8).Text(detalle.Fecha.ToString("HH:mm"));
                                table.Cell().BorderBottom(1).BorderColor("#EEEEEE").Padding(8).AlignRight().Text($"Bs. {detalle.Total:0.00}");
                                table.Cell().BorderBottom(1).BorderColor("#EEEEEE").Padding(8).AlignRight().Text(detalle.MetodoPago).Bold();
                                index++;
                            }

                            if (!comandasDetalle.Any())
                                table.Cell().ColumnSpan(5).Padding(20).AlignCenter().Text("No hay comandas cobradas en este turno.").Italic().FontColor("#999999");
                        });

                        col.Item().PaddingTop(30);
                        col.Item().Text("TOP PRODUCTOS DEL TURNO").FontSize(12).Bold().FontColor(darkBg);
                        col.Item().PaddingTop(10).Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(4);
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(2);
                            });

                            table.Header(header =>
                            {
                                header.Cell().Background(darkBg).Padding(8).Text("PRODUCTO").Bold().FontColor(textLight);
                                header.Cell().Background(darkBg).Padding(8).AlignCenter().Text("CANTIDAD").Bold().FontColor(textLight);
                                header.Cell().Background(darkBg).Padding(8).AlignRight().Text("TOTAL").Bold().FontColor(textLight);
                            });

                            foreach (var p in topProductos)
                            {
                                table.Cell().BorderBottom(1).BorderColor("#EEEEEE").Padding(10).Text(p.Nombre);
                                table.Cell().BorderBottom(1).BorderColor("#EEEEEE").Padding(10).AlignCenter().Text(p.Cantidad.ToString());
                                table.Cell().BorderBottom(1).BorderColor("#EEEEEE").Padding(10).AlignRight().Text($"Bs. {p.Total:0.00}").Bold();
                            }

                            if (!topProductos.Any())
                                table.Cell().ColumnSpan(3).Padding(20).AlignCenter().Text("No hay productos vendidos en este turno.").Italic().FontColor("#999999");
                        });
                    });

                    page.Footer().PaddingBottom(1, Unit.Centimetre).Column(col =>
                    {
                        col.Item().PaddingHorizontal(2, Unit.Centimetre).LineHorizontal(2).LineColor(primaryColor);
                        col.Item().PaddingTop(10).AlignCenter().Text(x =>
                        {
                            x.Span("SICODELY").FontSize(12).Bold().FontColor(primaryColor).LetterSpacing(0.1f);
                            x.Span("  |  ").FontSize(12).FontColor(textMuted);
                            x.Span("CAFÉ · COMIDA · COCTEL").FontSize(10).FontColor(textMuted);
                            x.Span("  |  ").FontSize(12).FontColor(textMuted);
                            x.Span($"Generado el {DateTime.Now:dd/MM/yyyy HH:mm}").FontSize(9).FontColor(textMuted);
                        });
                    });
                });
            });

            var pdfBytes = pdf.GeneratePdf();
            return File(pdfBytes, "application/pdf", $"Turno_{nombreCompleto.Replace(" ", "")}_{inicioLocal:ddMMyyyy}.pdf");
        }
    }

    public class CobrarRequest
    {
        public int PedidoId { get; set; }
        public string MetodoPago { get; set; } = "Efectivo";
    }
}