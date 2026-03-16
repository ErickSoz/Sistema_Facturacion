using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using OfficeOpenXml;
using OfficeOpenXml.Drawing;
using OfficeOpenXml.Drawing.Chart;
using OfficeOpenXml.Style;
using OfficeOpenXml.Table;
using Sistema_Facturacion.Data;
using Sistema_Facturacion.Services;
using Sistema_Facturacion.ViewModels.Reportes;
using System.Text;

namespace Sistema_Facturacion.Controllers
{
    [Authorize(Policy = "SalesOrAdmin")]
    public class ReportesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IMasterDataCache _cache;
        private const int CsvThreshold = 5000;
        public ReportesController(ApplicationDbContext context, IMasterDataCache cache)
        {
            _context = context;
            _cache = cache;
        }

        private static string EscapeCsv(string? value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            if (value.Contains('"') || value.Contains(',') || value.Contains('\n') || value.Contains('\r'))
                return '"' + value.Replace("\"", "\"\"") + '"';
            return value;
        }

        private static void StyleTableEP(ExcelWorksheet ws, int headerRow, int lastRow, int lastCol, string[]? currencyCols = null, string[]? intCols = null, string[]? dateCols = null)
        {
            var table = ws.Tables.Add(ws.Cells[headerRow, 1, lastRow, lastCol], "Tbl_" + Guid.NewGuid().ToString("N"));
            table.TableStyle = OfficeOpenXml.Table.TableStyles.Medium9;
            ws.View.FreezePanes(headerRow + 1, 1);
            if (currencyCols != null)
            {
                foreach (var addr in currencyCols)
                    ws.Cells[addr].Style.Numberformat.Format = "$ #,##0.00";
            }
            if (intCols != null)
            {
                foreach (var addr in intCols)
                    ws.Cells[addr].Style.Numberformat.Format = "0";
            }
            if (dateCols != null)
            {
                foreach (var addr in dateCols)
                    ws.Cells[addr].Style.Numberformat.Format = "dd/MM/yyyy HH:mm";
            }
            ws.Cells.AutoFitColumns();
        }

        private void AddHeaderEP(ExcelWorksheet ws, int lastCol, string title, string? subtitle = null)
        {
            var primary = System.Drawing.ColorTranslator.FromHtml("#4f46e5");
            ws.Cells[1, 1, 1, lastCol].Merge = true;
            ws.Cells[1, 1].Value = title;
            ws.Cells[1, 1].Style.Font.Bold = true;
            ws.Cells[1, 1].Style.Font.Size = 16;
            ws.Cells[1, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            ws.Cells[1, 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
            ws.Cells[1, 1].Style.Fill.BackgroundColor.SetColor(primary);
            ws.Cells[1, 1].Style.Font.Color.SetColor(System.Drawing.Color.White);

            var sub = subtitle ?? $"Generado: {DateTime.Now:dd/MM/yyyy HH:mm}";
            ws.Cells[2, 1, 2, lastCol].Merge = true;
            ws.Cells[2, 1].Value = sub;
            ws.Cells[2, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            ws.Cells[2, 1].Style.Font.Color.SetColor(System.Drawing.ColorTranslator.FromHtml("#6b7280"));
        }

        // Vista concentradora de reportes: accesos rápidos
        public IActionResult Index()
        {
            return View();
        }

        public async Task<IActionResult> Ventas(DateTime? desde, DateTime? hasta, int? clienteId)
        {
            var vm = new VentasViewModel { Desde = desde, Hasta = hasta, ClienteId = clienteId };
            vm.Clientes = new SelectList(await _cache.GetClientesAsync(), "Id", "Nombre", clienteId);

            var q = _context.Facturas
                .Include(f => f.Cliente)
                .AsNoTracking()
                .AsQueryable();

            if (desde.HasValue) q = q.Where(f => f.Fecha >= desde.Value);
            if (hasta.HasValue) q = q.Where(f => f.Fecha <= hasta.Value);
            if (clienteId.HasValue && clienteId > 0) q = q.Where(f => f.ClienteId == clienteId);

            var rows = await q
                .OrderByDescending(f => f.Fecha)
                .Select(f => new VentasRow { Id = f.Id, Fecha = f.Fecha, Cliente = f.Cliente != null ? f.Cliente.Nombre : "", Total = f.Total })
                .ToListAsync();

            vm.Rows = rows;
            vm.TotalVentas = rows.Sum(r => r.Total);
            vm.CantFacturas = rows.Count;

            // Serie para gráfico por día
            var agrupado = rows
                .GroupBy(r => r.Fecha.Date)
                .OrderBy(g => g.Key)
                .Select(g => new { Dia = g.Key, Total = g.Sum(x => x.Total) })
                .ToList();
            vm.Labels = agrupado.Select(x => x.Dia.ToString("dd/MM")).ToList();
            vm.Data = agrupado.Select(x => x.Total).ToList();

            return View(vm);
        }

        // NUEVO: Vista Utilidad por producto
        public async Task<IActionResult> UtilidadProductos(DateTime? desde, DateTime? hasta)
        {
            var vm = new UtilidadProductosViewModel { Desde = desde, Hasta = hasta };

            var detalles = _context.FacturaDetalles
                .Include(d => d.Factura)
                .Include(d => d.Producto)
                .AsNoTracking()
                .AsQueryable();

            if (desde.HasValue) detalles = detalles.Where(d => d.Factura!.Fecha >= desde.Value);
            if (hasta.HasValue) detalles = detalles.Where(d => d.Factura!.Fecha <= hasta.Value);

            var aggregated = await detalles
                .GroupBy(d => new { d.ProductoId, d.Producto!.Codigo, d.Producto.Descripcion, d.Producto.PrecioCompra })
                .Select(g => new
                {
                    g.Key.ProductoId,
                    g.Key.Codigo,
                    g.Key.Descripcion,
                    Cantidad = g.Sum(x => x.Cantidad),
                    Ventas = g.Sum(x => x.Cantidad * x.PrecioUnitario),
                    Costo = g.Sum(x => x.Cantidad * g.Key.PrecioCompra)
                })
                .ToListAsync();

            vm.Rows = aggregated
                .Select(a => new UtilidadProductoRow
                {
                    ProductoId = a.ProductoId,
                    Codigo = a.Codigo,
                    Descripcion = a.Descripcion,
                    Cantidad = a.Cantidad,
                    Ventas = a.Ventas,
                    Costo = a.Costo
                })
                .OrderByDescending(r => r.Utilidad)
                .ToList();

            vm.Labels = vm.Rows.Select(r => r.Descripcion).ToList();
            vm.Utilidades = vm.Rows.Select(r => r.Utilidad).ToList();

            return View(vm);
        }

        // NUEVO: Vista Ventas por categoría
        public async Task<IActionResult> VentasCategoria(DateTime? desde, DateTime? hasta)
        {
            var vm = new VentasCategoriaViewModel { Desde = desde, Hasta = hasta };

            var detalles = _context.FacturaDetalles
                .Include(d => d.Factura)
                .Include(d => d.Producto)!.ThenInclude(p => p.Categoria)
                .AsNoTracking()
                .AsQueryable();

            if (desde.HasValue) detalles = detalles.Where(d => d.Factura!.Fecha >= desde.Value);
            if (hasta.HasValue) detalles = detalles.Where(d => d.Factura!.Fecha <= hasta.Value);

            var list = await detalles
                .GroupBy(d => new { d.Producto!.CategoriaId, Categoria = d.Producto!.Categoria!.Nombre })
                .Select(g => new VentasCategoriaRow
                {
                    CategoriaId = g.Key.CategoriaId,
                    Categoria = g.Key.Categoria,
                    Cantidad = g.Sum(x => x.Cantidad),
                    Importe = g.Sum(x => x.Cantidad * x.PrecioUnitario)
                })
                .OrderByDescending(x => x.Importe)
                .ToListAsync();

            vm.Rows = list;
            vm.Labels = list.Select(x => x.Categoria).ToList();
            vm.Data = list.Select(x => x.Importe).ToList();

            return View(vm);
        }

        // Export Ventas con gráfico
        public async Task<IActionResult> ExportVentas(DateTime? desde, DateTime? hasta, int? clienteId, CancellationToken ct = default)
        {
            var q = _context.Facturas
                .AsNoTracking()
                .AsQueryable();

            if (desde.HasValue)
            {
                var desdeDate = desde.Value.Date;
                q = q.Where(f => f.Fecha >= desdeDate);
            }
            if (hasta.HasValue)
            {
                var hastaDate = hasta.Value.Date.AddDays(1).AddTicks(-1); // inclusivo fin de día
                q = q.Where(f => f.Fecha <= hastaDate);
            }
            if (clienteId.HasValue && clienteId > 0) q = q.Where(f => f.ClienteId == clienteId);

            var total = await q.CountAsync(ct);

            if (total > CsvThreshold)
            {
                Response.ContentType = "text/csv; charset=utf-8";
                var fileNameCsv = $"Ventas_{DateTime.UtcNow:yyyyMMddHHmmss}.csv";
                Response.Headers["Content-Disposition"] = $"attachment; filename=\"{fileNameCsv}\"";

                await using var writer = new StreamWriter(Response.Body, Encoding.UTF8, 8192, leaveOpen: true);
                await writer.WriteLineAsync("Fecha,Cliente,Total");

                await foreach (var f in q.OrderBy(f => f.Fecha)
                                          .Select(f => new { f.Fecha, Cliente = f.Cliente != null ? f.Cliente.Nombre : null, f.Total })
                                          .AsAsyncEnumerable()
                                          .WithCancellation(ct))
                {
                    var fecha = f.Fecha.ToLocalTime().ToString("dd/MM/yyyy HH:mm");
                    var cli = EscapeCsv(f.Cliente);
                    await writer.WriteLineAsync($"{fecha},{cli},{f.Total}");
                    if (ct.IsCancellationRequested) break;
                }
                await writer.FlushAsync();
                return new EmptyResult();
            }

            var list = await q.AsNoTracking().OrderBy(f => f.Fecha)
                .Select(f => new { f.Fecha, Cliente = f.Cliente != null ? f.Cliente.Nombre : null, f.Total })
                .ToListAsync(ct);

            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using var package = new ExcelPackage();
            var ws = package.Workbook.Worksheets.Add("Ventas");
            var lastCol = 3;
            var subtitle = (desde.HasValue || hasta.HasValue || (clienteId.HasValue && clienteId > 0))
                ? $"Generado: {DateTime.Now:dd/MM/yyyy HH:mm} | Rango: {desde:dd/MM/yyyy} - {hasta:dd/MM/yyyy}"
                : null;
            AddHeaderEP(ws, lastCol, "Ventas", subtitle);

            int startRow = 5;
            ws.Cells[startRow, 1].Value = "Fecha";
            ws.Cells[startRow, 2].Value = "Cliente";
            ws.Cells[startRow, 3].Value = "Total";

            for (int i = 0; i < list.Count; i++)
            {
                var f = list[i];
                ws.Cells[startRow + 1 + i, 1].Value = f.Fecha.ToLocalTime();
                ws.Cells[startRow + 1 + i, 2].Value = f.Cliente;
                ws.Cells[startRow + 1 + i, 3].Value = f.Total;
            }
            int lastRow = startRow + Math.Max(list.Count, 1);
            StyleTableEP(ws, startRow, lastRow, lastCol,
                currencyCols: new[] { ws.Cells[startRow + 1, 3, lastRow, 3].Address },
                dateCols: new[] { ws.Cells[startRow + 1, 1, lastRow, 1].Address });

            // Data for chart in hidden sheet
            var data = package.Workbook.Worksheets.Add("Data_Ventas");
            var grouped = list.GroupBy(x => x.Fecha.ToLocalTime().Date)
                              .Select(g => new { Fecha = g.Key, Total = g.Sum(t => t.Total) })
                              .OrderBy(x => x.Fecha)
                              .ToList();
            data.Hidden = eWorkSheetHidden.VeryHidden;
            for (int i = 0; i < grouped.Count; i++)
            {
                data.Cells[i + 1, 1].Value = grouped[i].Fecha;
                data.Cells[i + 1, 2].Value = grouped[i].Total;
            }

            var chart = ws.Drawings.AddChart("VentasPorDia", eChartType.Line) as ExcelLineChart;
            chart.Title.Text = "Ventas por día";
            chart.SetPosition(4, 0, 5, 0);
            chart.SetSize(720, 360);
            if (grouped.Count > 0)
            {
                var lab = data.Cells[1, 1, grouped.Count, 1];
                var val = data.Cells[1, 2, grouped.Count, 2];
                chart.Series.Add(val, lab).Header = "Total";
                chart.YAxis.Format = "$ #,##0";
                chart.XAxis.Format = "dd/MM";
            }

            var bytes = package.GetAsByteArray();
            var fileName = $"Ventas_{DateTime.UtcNow:yyyyMMddHHmmss}.xlsx";
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }

        // Bajo stock
        public async Task<IActionResult> BajoStock(int umbral = 5, int? categoriaId = null, int? marcaId = null)
        {
            var vm = new BajoStockViewModel { Umbral = umbral, CategoriaId = categoriaId, MarcaId = marcaId };
            vm.Categorias = new SelectList(await _cache.GetCategoriasAsync(), "Id", "Nombre", categoriaId);
            vm.Marcas = new SelectList(await _cache.GetMarcasAsync(), "Id", "Nombre", marcaId);

            var q = _context.Productos
                .Include(p => p.Categoria)
                .Include(p => p.Marca)
                .AsNoTracking()
                .Where(p => p.Stock <= umbral && p.Activo);

            if (categoriaId.HasValue) q = q.Where(p => p.CategoriaId == categoriaId);
            if (marcaId.HasValue) q = q.Where(p => p.MarcaId == marcaId);

            vm.Rows = await q
                .OrderBy(p => p.Descripcion)
                .Select(p => new BajoStockRow
                {
                    Id = p.Id,
                    Codigo = p.Codigo,
                    Descripcion = p.Descripcion,
                    Categoria = p.Categoria != null ? p.Categoria.Nombre : string.Empty,
                    Marca = p.Marca != null ? p.Marca.Nombre : string.Empty,
                    Stock = p.Stock,
                    PrecioVenta = p.PrecioVenta
                })
                .ToListAsync();

            return View(vm);
        }

        // Export BajoStock con gráfico
        public async Task<IActionResult> ExportBajoStock(int umbral = 5, int? categoriaId = null, int? marcaId = null)
        {
            var q = _context.Productos
                .Include(p => p.Categoria)
                .Include(p => p.Marca)
                .AsNoTracking()
                .Where(p => p.Stock <= umbral && p.Activo);

            if (categoriaId.HasValue) q = q.Where(p => p.CategoriaId == categoriaId);
            if (marcaId.HasValue) q = q.Where(p => p.MarcaId == marcaId);

            var list = await q.OrderBy(p => p.Descripcion).ToListAsync();

            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using var package = new ExcelPackage();
            var ws = package.Workbook.Worksheets.Add("BajoStock");
            AddHeaderEP(ws, 6, "Productos bajo stock", $"Umbral: {umbral}");
            int startRow = 5;
            ws.Cells[startRow, 1].Value = "Código";
            ws.Cells[startRow, 2].Value = "Descripción";
            ws.Cells[startRow, 3].Value = "Categoría";
            ws.Cells[startRow, 4].Value = "Marca";
            ws.Cells[startRow, 5].Value = "Stock";
            ws.Cells[startRow, 6].Value = "Precio Venta";

            for (int i = 0; i < list.Count; i++)
            {
                var p = list[i];
                ws.Cells[startRow + 1 + i, 1].Value = p.Codigo;
                ws.Cells[startRow + 1 + i, 2].Value = p.Descripcion;
                ws.Cells[startRow + 1 + i, 3].Value = p.Categoria?.Nombre;
                ws.Cells[startRow + 1 + i, 4].Value = p.Marca?.Nombre;
                ws.Cells[startRow + 1 + i, 5].Value = p.Stock;
                ws.Cells[startRow + 1 + i, 6].Value = p.PrecioVenta;
            }
            int lastRow = startRow + Math.Max(list.Count, 1);
            StyleTableEP(ws, startRow, lastRow, 6,
                currencyCols: new[] { ws.Cells[startRow + 1, 6, lastRow, 6].Address },
                intCols: new[] { ws.Cells[startRow + 1, 5, lastRow, 5].Address });

            // Column chart placed next to the table
            var data = package.Workbook.Worksheets.Add("Data_BajoStock");
            data.Hidden = eWorkSheetHidden.VeryHidden;
            var top = list.OrderBy(p => p.Stock).Take(15).ToList();
            for (int i = 0; i < top.Count; i++)
            {
                data.Cells[i + 1, 1].Value = top[i].Descripcion;
                data.Cells[i + 1, 2].Value = top[i].Stock;
            }
            var chart = ws.Drawings.AddChart("StockProductos", eChartType.ColumnClustered) as ExcelBarChart;
            chart.Title.Text = "Stock por producto (<= umbral)";
            chart.SetPosition(4, 0, 7, 0); // row 5, col H
            chart.SetSize(720, 360);
            if (top.Count > 0)
                chart.Series.Add(data.Cells[1, 2, top.Count, 2], data.Cells[1, 1, top.Count, 1]).Header = "Stock";

            var bytes = package.GetAsByteArray();
            var fileName = $"BajoStock_{DateTime.UtcNow:yyyyMMddHHmmss}.xlsx";
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }

        // Top productos vendidos
        public async Task<IActionResult> TopProductos(DateTime? desde, DateTime?hasta, int topN = 10)
        {
            var vm = new TopProductosViewModel { Desde = desde, Hasta = hasta, TopN = topN };

            var detalles = _context.FacturaDetalles
                .Include(d => d.Factura)
                .Include(d => d.Producto)
                .AsNoTracking()
                .AsQueryable();

            if (desde.HasValue) detalles = detalles.Where(d => d.Factura!.Fecha >= desde.Value);
            if (hasta.HasValue) detalles = detalles.Where(d => d.Factura!.Fecha <= hasta.Value);

            var agrupado = await detalles
                .GroupBy(d => new { d.ProductoId, d.Producto!.Codigo, d.Producto.Descripcion })
                .Select(g => new TopProductoRow
                {
                    ProductoId = g.Key.ProductoId,
                    Codigo = g.Key.Codigo,
                    Descripcion = g.Key.Descripcion,
                    Cantidad = g.Sum(x => x.Cantidad),
                    Importe = g.Sum(x => x.Cantidad * x.PrecioUnitario)
                })
                .OrderByDescending(x => x.Cantidad)
                .Take(topN)
                .ToListAsync();

            vm.Rows = agrupado;
            vm.Labels = agrupado.Select(x => x.Descripcion).ToList();
            vm.Cantidades = agrupado.Select(x => x.Cantidad).ToList();

            return View(vm);
        }

        // Export TopProductos con gráfico
        public async Task<IActionResult> ExportTopProductos(DateTime? desde, DateTime? hasta, int topN = 10, CancellationToken ct = default)
        {
            var detalles = _context.FacturaDetalles
                .AsNoTracking()
                .AsQueryable();

            if (desde.HasValue)
            {
                var desdeDate = desde.Value.Date;
                detalles = detalles.Where(d => d.Factura!.Fecha >= desdeDate);
            }
            if (hasta.HasValue)
            {
                var hastaDate = hasta.Value.Date.AddDays(1).AddTicks(-1);
                detalles = detalles.Where(d => d.Factura!.Fecha <= hastaDate);
            }

            var total = await detalles.CountAsync(ct);

            if (total > CsvThreshold)
            {
                Response.ContentType = "text/csv; charset=utf-8";
                var fileNameCsv = $"TopProductos_{DateTime.UtcNow:yyyyMMddHHmmss}.csv";
                Response.Headers["Content-Disposition"] = $"attachment; filename=\"{fileNameCsv}\"";

                await using var writer = new StreamWriter(Response.Body, Encoding.UTF8, 8192, leaveOpen: true);
                await writer.WriteLineAsync("Codigo,Descripcion,Cantidad,Importe");

                await foreach (var d in detalles
                    .OrderBy(d => d.ProductoId)
                    .Select(d => new { d.Producto!.Codigo, Descripcion = d.Producto.Descripcion, d.Cantidad, Importe = d.Cantidad * d.PrecioUnitario })
                    .AsAsyncEnumerable()
                    .WithCancellation(ct))
                {
                    var cod = EscapeCsv(d.Codigo);
                    var desc = EscapeCsv(d.Descripcion);
                    await writer.WriteLineAsync($"{cod},{desc},{d.Cantidad},{d.Importe}");
                    if (ct.IsCancellationRequested) break;
                }
                await writer.FlushAsync();
                return new EmptyResult();
            }

            var list = await detalles
                .GroupBy(d => new { d.ProductoId, d.Producto!.Codigo, d.Producto.Descripcion })
                .Select(g => new TopProductoRow
                {
                    ProductoId = g.Key.ProductoId,
                    Codigo = g.Key.Codigo,
                    Descripcion = g.Key.Descripcion,
                    Cantidad = g.Sum(x => x.Cantidad),
                    Importe = g.Sum(x => x.Cantidad * x.PrecioUnitario)
                })
                .OrderByDescending(x => x.Cantidad)
                .Take(topN)
                .ToListAsync(ct);

            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using var package = new ExcelPackage();
            var ws = package.Workbook.Worksheets.Add("TopProductos");
            AddHeaderEP(ws, 4, "Top productos vendidos",
                (desde.HasValue || hasta.HasValue) ? $"Rango: {desde:dd/MM/yyyy} - {hasta:dd/MM/yyyy}" : null);

            int startRow = 5;
            ws.Cells[startRow, 1].Value = "Código";
            ws.Cells[startRow, 2].Value = "Descripción";
            ws.Cells[startRow, 3].Value = "Cantidad";
            ws.Cells[startRow, 4].Value = "Importe";
            for (int i = 0; i < list.Count; i++)
            {
                var x = list[i];
                ws.Cells[startRow + 1 + i, 1].Value = x.Codigo;
                ws.Cells[startRow + 1 + i, 2].Value = x.Descripcion;
                ws.Cells[startRow + 1 + i, 3].Value = x.Cantidad;
                ws.Cells[startRow + 1 + i, 4].Value = x.Importe;
            }
            int lastRow = startRow + Math.Max(list.Count, 1);
            StyleTableEP(ws, startRow, lastRow, 4,
                currencyCols: new[] { ws.Cells[startRow + 1, 4, lastRow, 4].Address },
                intCols: new[] { ws.Cells[startRow + 1, 3, lastRow, 3].Address });

            var data = package.Workbook.Worksheets.Add("Data_Top");
            data.Hidden = eWorkSheetHidden.VeryHidden;
            for (int i = 0; i < list.Count; i++)
            {
                data.Cells[i + 1, 1].Value = list[i].Descripcion;
                data.Cells[i + 1, 2].Value = list[i].Cantidad;
            }
            var chart = ws.Drawings.AddChart("TopBar", eChartType.BarClustered) as ExcelBarChart;
            chart.Title.Text = "Unidades por producto";
            chart.SetPosition(4, 0, 6, 0); // row 5, col G
            chart.SetSize(720, 360);
            if (list.Count > 0)
                chart.Series.Add(data.Cells[1, 2, list.Count, 2], data.Cells[1, 1, list.Count, 1]).Header = "Unidades";

            var bytes = package.GetAsByteArray();
            var fileName = $"TopProductos_{DateTime.UtcNow:yyyyMMddHHmmss}.xlsx";
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }

        // Export VentasCategoria con gráfico pie
        public async Task<IActionResult> ExportVentasCategoria(DateTime? desde, DateTime? hasta, CancellationToken ct = default)
        {
            var detalles = _context.FacturaDetalles
                .AsNoTracking()
                .AsQueryable();

            if (desde.HasValue)
            {
                var desdeDate = desde.Value.Date;
                detalles = detalles.Where(d => d.Factura!.Fecha >= desdeDate);
            }
            if (hasta.HasValue)
            {
                var hastaDate = hasta.Value.Date.AddDays(1).AddTicks(-1);
                detalles = detalles.Where(d => d.Factura!.Fecha <= hastaDate);
            }

            var total = await detalles.CountAsync(ct);
            if (total > CsvThreshold)
            {
                Response.ContentType = "text/csv; charset=utf-8";
                var fileNameCsv = $"VentasCategoria_{DateTime.UtcNow:yyyyMMddHHmmss}.csv";
                Response.Headers["Content-Disposition"] = $"attachment; filename=\"{fileNameCsv}\"";

                await using var writer = new StreamWriter(Response.Body, Encoding.UTF8, 8192, leaveOpen: true);
                await writer.WriteLineAsync("Categoria,Cantidad,Importe");

                await foreach (var d in detalles
                    .GroupBy(d => new { d.Producto!.CategoriaId, Categoria = d.Producto.Categoria!.Nombre })
                    .Select(g => new { Categoria = g.Key.Categoria, Cantidad = g.Sum(x => x.Cantidad), Importe = g.Sum(x => x.Cantidad * x.PrecioUnitario) })
                    .AsAsyncEnumerable()
                    .WithCancellation(ct))
                {
                    var cat = EscapeCsv(d.Categoria);
                    await writer.WriteLineAsync($"{cat},{d.Cantidad},{d.Importe}");
                    if (ct.IsCancellationRequested) break;
                }
                await writer.FlushAsync();
                return new EmptyResult();
            }

            var list = await detalles
                .GroupBy(d => new { d.Producto!.CategoriaId, Categoria = d.Producto.Categoria!.Nombre })
                .Select(g => new VentasCategoriaRow
                {
                    CategoriaId = g.Key.CategoriaId,
                    Categoria = g.Key.Categoria,
                    Cantidad = g.Sum(x => x.Cantidad),
                    Importe = g.Sum(x => x.Cantidad * x.PrecioUnitario)
                })
                .OrderByDescending(x => x.Importe)
                .ToListAsync(ct);

            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using var package = new ExcelPackage();
            var ws = package.Workbook.Worksheets.Add("VentasCategoria");
            AddHeaderEP(ws, 3, "Ventas por categoría",
                (desde.HasValue || hasta.HasValue) ? $"Rango: {desde:dd/MM/yyyy} - {hasta:dd/MM/yyyy}" : null);

            int startRow = 5;
            ws.Cells[startRow, 1].Value = "Categoría";
            ws.Cells[startRow, 2].Value = "Cantidad";
            ws.Cells[startRow, 3].Value = "Importe";
            for (int i = 0; i < list.Count; i++)
            {
                var r = list[i];
                ws.Cells[startRow + 1 + i, 1].Value = r.Categoria;
                ws.Cells[startRow + 1 + i, 2].Value = r.Cantidad;
                ws.Cells[startRow + 1 + i, 3].Value = r.Importe;
            }
            int lastRow = startRow + Math.Max(list.Count, 1);
            StyleTableEP(ws, startRow, lastRow, 3,
                currencyCols: new[] { ws.Cells[startRow + 1, 3, lastRow, 3].Address },
                intCols: new[] { ws.Cells[startRow + 1, 2, lastRow, 2].Address });

            var data = package.Workbook.Worksheets.Add("Data_Categoria");
            data.Hidden = eWorkSheetHidden.VeryHidden;
            for (int i = 0; i < list.Count; i++)
            {
                data.Cells[i + 1, 1].Value = list[i].Categoria;
                data.Cells[i + 1, 2].Value = list[i].Importe;
            }
            var pie = ws.Drawings.AddChart("CatPie", eChartType.DoughnutExploded) as ExcelPieChart;
            pie.Title.Text = "Distribución por categoría";
            pie.SetPosition(4, 0, 5, 0); // row 5, col F
            pie.SetSize(720, 360);
            if (list.Count > 0)
                pie.Series.Add(data.Cells[1, 2, list.Count, 2], data.Cells[1, 1, list.Count, 1]);

            var bytes = package.GetAsByteArray();
            var fileName = $"VentasCategoria_{DateTime.UtcNow:yyyyMMddHHmmss}.xlsx";
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }

        // Export UtilidadProductos con KPI y gráfico
        public async Task<IActionResult> ExportUtilidadProductos(DateTime? desde, DateTime? hasta, CancellationToken ct = default)
        {
            var detalles = _context.FacturaDetalles
                .AsNoTracking()
                .AsQueryable();

            if (desde.HasValue)
            {
                var desdeDate = desde.Value.Date;
                detalles = detalles.Where(d => d.Factura!.Fecha >= desdeDate);
            }
            if (hasta.HasValue)
            {
                var hastaDate = hasta.Value.Date.AddDays(1).AddTicks(-1);
                detalles = detalles.Where(d => d.Factura!.Fecha <= hastaDate);
            }

            var total = await detalles.CountAsync(ct);
            if (total > CsvThreshold)
            {
                Response.ContentType = "text/csv; charset=utf-8";
                var fileNameCsv = $"UtilidadProductos_{DateTime.UtcNow:yyyyMMddHHmmss}.csv";
                Response.Headers["Content-Disposition"] = $"attachment; filename=\"{fileNameCsv}\"";

                await using var writer = new StreamWriter(Response.Body, Encoding.UTF8, 8192, leaveOpen: true);
                await writer.WriteLineAsync("Codigo,Descripcion,Cantidad,Ventas,Costo");

                await foreach (var g in detalles
                    .GroupBy(d => new { d.ProductoId, d.Producto!.Codigo, d.Producto.Descripcion, d.Producto.PrecioCompra })
                    .Select(g => new { g.Key.Codigo, g.Key.Descripcion, Cantidad = g.Sum(x => x.Cantidad), Ventas = g.Sum(x => x.Cantidad * x.PrecioUnitario), Costo = g.Sum(x => x.Cantidad * g.Key.PrecioCompra) })
                    .AsAsyncEnumerable()
                    .WithCancellation(ct))
                {
                    var cod = EscapeCsv(g.Codigo);
                    var desc = EscapeCsv(g.Descripcion);
                    await writer.WriteLineAsync($"{cod},{desc},{g.Cantidad},{g.Ventas},{g.Costo}");
                    if (ct.IsCancellationRequested) break;
                }
                await writer.FlushAsync();
                return new EmptyResult();
            }

            var aggregated = await detalles
                .GroupBy(d => new { d.ProductoId, d.Producto!.Codigo, d.Producto.Descripcion, d.Producto.PrecioCompra })
                .Select(g => new
                {
                    g.Key.ProductoId,
                    g.Key.Codigo,
                    g.Key.Descripcion,
                    Cantidad = g.Sum(x => x.Cantidad),
                    Ventas = g.Sum(x => x.Cantidad * x.PrecioUnitario),
                    Costo = g.Sum(x => x.Cantidad * g.Key.PrecioCompra)
                })
                .ToListAsync(ct);

            var list = aggregated
                .Select(a => new UtilidadProductoRow
                {
                    ProductoId = a.ProductoId,
                    Codigo = a.Codigo,
                    Descripcion = a.Descripcion,
                    Cantidad = a.Cantidad,
                    Ventas = a.Ventas,
                    Costo = a.Costo
                })
                .OrderByDescending(r => r.Utilidad)
                .ToList();

            var totalVentas = list.Sum(x => x.Ventas);
            var totalCosto = list.Sum(x => x.Costo);
            var totalUtilidad = totalVentas - totalCosto;
            var margen = totalVentas > 0 ? Math.Round(totalUtilidad / totalVentas * 100m, 2) : 0m;

            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using var package = new ExcelPackage();
            var ws = package.Workbook.Worksheets.Add("Utilidad");
            AddHeaderEP(ws, 7, "Utilidad por producto",
                (desde.HasValue || hasta.HasValue) ? $"Rango: {desde:dd/MM/yyyy} - {hasta:dd/MM/yyyy}" : null);

            // KPI row
            void Card(int row, int col, int colSpan, string title, string value)
            {
                var r = ws.Cells[row, col, row + 2, col + colSpan - 1];
                r.Merge = true;
                r.Style.Fill.PatternType = ExcelFillStyle.Solid;
                r.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.White);
                r.Style.Border.BorderAround(ExcelBorderStyle.Thin, System.Drawing.Color.FromArgb(229, 231, 235));
                ws.Cells[row, col].Value = title;
                ws.Cells[row + 1, col].Value = value;
                ws.Cells[row + 1, col].Style.Font.Bold = true;
                ws.Cells[row + 1, col].Style.Font.Size = 14;
            }
            Card(3, 1, 2, "Total Ventas", totalVentas.ToString("C2"));
            Card(3, 3, 2, "Total Costo", totalCosto.ToString("C2"));
            Card(3, 5, 3, "Utilidad / Margen", $"{totalUtilidad.ToString("C2")}  ({margen:0.##}%)");

            int startRow = 7;
            ws.Cells[startRow, 1].Value = "Código";
            ws.Cells[startRow, 2].Value = "Descripción";
            ws.Cells[startRow, 3].Value = "Cant.";
            ws.Cells[startRow, 4].Value = "Ventas";
            ws.Cells[startRow, 5].Value = "Costo";
            ws.Cells[startRow, 6].Value = "Utilidad";
            ws.Cells[startRow, 7].Value = "Margen %";

            for (int i = 0; i < list.Count; i++)
            {
                var r = list[i];
                ws.Cells[startRow + 1 + i, 1].Value = r.Codigo;
                ws.Cells[startRow + 1 + i, 2].Value = r.Descripcion;
                ws.Cells[startRow + 1 + i, 3].Value = r.Cantidad;
                ws.Cells[startRow + 1 + i, 4].Value = r.Ventas;
                ws.Cells[startRow + 1 + i, 5].Value = r.Costo;
                ws.Cells[startRow + 1 + i, 6].Value = r.Utilidad;
                ws.Cells[startRow + 1 + i, 7].Value = r.Margen;
            }
            int lastRow = startRow + Math.Max(list.Count, 1);
            StyleTableEP(ws, startRow, lastRow, 7,
                currencyCols: new[] { ws.Cells[startRow + 1, 4, lastRow, 6].Address },
                intCols: new[] { ws.Cells[startRow + 1, 3, lastRow, 3].Address });

            // Chart placed to the right of the table
            var data = package.Workbook.Worksheets.Add("Data_Utilidad");
            data.Hidden = eWorkSheetHidden.VeryHidden;
            var top = list.Take(10).ToList();
            for (int i = 0; i < top.Count; i++)
            {
                data.Cells[i + 1, 1].Value = top[i].Descripcion;
                data.Cells[i + 1, 2].Value = top[i].Utilidad;
            }
            var chart = ws.Drawings.AddChart("UtilidadBar", eChartType.BarClustered) as ExcelBarChart;
            chart.Title.Text = "Top utilidad";
            chart.SetPosition(7, 0, 8, 0); // row 8, col I
            chart.SetSize(720, 360);
            if (top.Count > 0)
                chart.Series.Add(data.Cells[1, 2, top.Count, 2], data.Cells[1, 1, top.Count, 1]).Header = "Utilidad";

            var bytes = package.GetAsByteArray();
            var fileName = $"UtilidadProductos_{DateTime.UtcNow:yyyyMMddHHmmss}.xlsx";
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }

        // Export Dashboard remains unchanged
    }
}
