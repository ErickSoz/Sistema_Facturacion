using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using Sistema_Facturacion.Data;
using Sistema_Facturacion.Models;
using Sistema_Facturacion.Services;
using System.Text;

namespace Sistema_Facturacion.Controllers
{
    [Authorize(Policy = "WarehouseOrAdmin")]
    public class MovimientosController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IMasterDataCache _cache;
        private const int CsvThreshold = 5000;

        public MovimientosController(ApplicationDbContext context, IMasterDataCache cache) => (_context, _cache) = (context, cache);

        private static string EscapeCsv(string? value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            if (value.Contains('"') || value.Contains(',') || value.Contains('\n') || value.Contains('\r'))
                return '"' + value.Replace("\"", "\"\"") + '"';
            return value;
        }

        private record MovRow(DateTime Fecha, string? Producto, string Tipo, int Cantidad, string? Observacion);

        public async Task<IActionResult> Index(DateTime? desde, DateTime? hasta, int? productoId, string? tipo, int page = 1, int pageSize = 20, CancellationToken ct = default)
        {
            var query = _context.MovimientosInventario
                .Include(m => m.Producto)
                .AsNoTracking()
                .AsQueryable();

            if (desde.HasValue) query = query.Where(m => m.Fecha >= desde.Value);
            if (hasta.HasValue) query = query.Where(m => m.Fecha <= hasta.Value);
            if (productoId.HasValue && productoId > 0) query = query.Where(m => m.ProductoId == productoId);
            if (!string.IsNullOrWhiteSpace(tipo)) query = query.Where(m => m.Tipo == tipo);

            var totalCount = await query.CountAsync(ct);
            var data = await query
                .OrderByDescending(m => m.Fecha)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(ct);

            var productos = await _cache.GetProductosAsync(ct);

            ViewBag.Productos = new SelectList(productos, "Id", "Descripcion", productoId);
            ViewBag.Desde = desde?.ToString("yyyy-MM-dd");
            ViewBag.Hasta = hasta?.ToString("yyyy-MM-dd");
            ViewBag.Tipo = tipo;
            ViewBag.TotalCount = totalCount;
            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;

            return View(data);
        }

        public async Task<IActionResult> Export(DateTime? desde, DateTime? hasta, int? productoId, string? tipo, CancellationToken ct = default)
        {
            var query = _context.MovimientosInventario
                .AsNoTracking()
                .AsQueryable();

            if (desde.HasValue) query = query.Where(m => m.Fecha >= desde.Value);
            if (hasta.HasValue) query = query.Where(m => m.Fecha <= hasta.Value);
            if (productoId.HasValue && productoId > 0) query = query.Where(m => m.ProductoId == productoId);
            if (!string.IsNullOrWhiteSpace(tipo)) query = query.Where(m => m.Tipo == tipo);

            var total = await query.CountAsync(ct);

            // Fallback a CSV en streaming si es muy grande
            if (total > CsvThreshold)
            {
                Response.ContentType = "text/csv; charset=utf-8";
                var fileNameCsv = $"Movimientos_{DateTime.UtcNow:yyyyMMddHHmmss}.csv";
                Response.Headers["Content-Disposition"] = $"attachment; filename=\"{fileNameCsv}\"";

                await using var writer = new StreamWriter(Response.Body, Encoding.UTF8, 8192, leaveOpen: true);
                await writer.WriteLineAsync("Fecha,Producto,Tipo,Cantidad,Observacion");

                // Stream de la consulta para evitar cargar todo en memoria
                await foreach (var m in query.OrderBy(m => m.Fecha)
                                            .Select(m => new { m.Fecha, Producto = m.Producto != null ? m.Producto.Descripcion : null, m.Tipo, m.Cantidad, m.Observacion })
                                            .AsAsyncEnumerable()
                                            .WithCancellation(ct))
                {
                    var fecha = m.Fecha.ToLocalTime().ToString("dd/MM/yyyy HH:mm");
                    var prod = EscapeCsv(m.Producto);
                    var tipoStr = EscapeCsv(m.Tipo);
                    var obs = EscapeCsv(m.Observacion);
                    await writer.WriteLineAsync($"{fecha},{prod},{tipoStr},{m.Cantidad},{obs}");
                    if (ct.IsCancellationRequested) break;
                }

                await writer.FlushAsync();
                return new EmptyResult();
            }

            // Para tamaños pequeños/medios usamos EPPlus con carga masiva
            var list = await query
                .OrderBy(m => m.Fecha)
                .Select(m => new MovRow(m.Fecha, m.Producto != null ? m.Producto.Descripcion : null, m.Tipo, m.Cantidad, m.Observacion))
                .ToListAsync(ct);

            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using var package = new ExcelPackage();
            var ws = package.Workbook.Worksheets.Add("Movimientos");

            // Cargar desde la colección (incluye encabezados)
            ws.Cells[1, 1].LoadFromCollection(list, true);

            var lastRow = list.Count + 1;
            if (list.Count > 0)
            {
                ws.Cells[2, 1, lastRow, 1].Style.Numberformat.Format = "dd/MM/yyyy HH:mm";
                ws.Cells[2, 4, lastRow, 4].Style.Numberformat.Format = "0";
            }
            ws.Cells[1, 1, Math.Max(2, lastRow), 5].AutoFitColumns();

            var bytes = package.GetAsByteArray();
            var fileName = $"Movimientos_{DateTime.UtcNow:yyyyMMddHHmmss}.xlsx";
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }
    }
}
