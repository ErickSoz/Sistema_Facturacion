using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sistema_Facturacion.Data;
using Sistema_Facturacion.Models;
using Sistema_Facturacion.ViewModels.Compras;

namespace Sistema_Facturacion.Controllers
{
    [Authorize(Roles = "Administrador,Bodeguero")]
    public class ComprasController : Controller
    {
        private readonly ApplicationDbContext _context;
        public ComprasController(ApplicationDbContext context) => _context = context;

        public async Task<IActionResult> Index()
        {
            var list = await _context.Compras
                .Include(c => c.Proveedor)
                .Include(c => c.Detalles).ThenInclude(d => d.Producto)
                .AsNoTracking()
                .OrderByDescending(c => c.Fecha)
                .ToListAsync();
            return View(list);
        }

        public async Task<IActionResult> Create()
        {
            var vm = new CompraCreateViewModel
            {
                Proveedores = new SelectList(await _context.Proveedores.AsNoTracking().OrderBy(p => p.Nombre).ToListAsync(), "Id", "Nombre"),
                Productos = new SelectList(await _context.Productos.AsNoTracking().OrderBy(p => p.Descripcion).ToListAsync(), "Id", "Descripcion")
            };
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CompraCreateViewModel vm)
        {
            if (vm.Items == null || !vm.Items.Any(i => i.ProductoId > 0 && i.Cantidad > 0))
                ModelState.AddModelError(string.Empty, "Agregue al menos un producto válido.");

            if (!ModelState.IsValid)
            {
                vm.Proveedores = new SelectList(await _context.Proveedores.AsNoTracking().OrderBy(p => p.Nombre).ToListAsync(), "Id", "Nombre", vm.ProveedorId);
                vm.Productos = new SelectList(await _context.Productos.AsNoTracking().OrderBy(p => p.Descripcion).ToListAsync(), "Id", "Descripcion");
                return View(vm);
            }

            var compra = new Compra { ProveedorId = vm.ProveedorId, Fecha = DateTime.UtcNow };
            decimal total = 0m;
            foreach (var it in vm.Items.Where(i => i.ProductoId > 0 && i.Cantidad > 0))
            {
                var p = await _context.Productos.FirstOrDefaultAsync(x => x.Id == it.ProductoId);
                if (p == null) continue;
                p.Stock += it.Cantidad; // sumamos stock
                // opcional: actualizar precio de compra promedio
                if (it.PrecioUnitario > 0) p.PrecioCompra = it.PrecioUnitario;

                compra.Detalles.Add(new CompraDetalle { ProductoId = p.Id, Cantidad = it.Cantidad, PrecioUnitario = it.PrecioUnitario });
                total += it.PrecioUnitario * it.Cantidad;
                _context.MovimientosInventario.Add(new MovimientoInventario
                {
                    ProductoId = p.Id,
                    Cantidad = it.Cantidad,
                    Tipo = "Entrada",
                    Fecha = DateTime.UtcNow,
                    Observacion = "Compra"
                });
            }
            compra.Total = total;
            _context.Compras.Add(compra);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Details(int id)
        {
            var compra = await _context.Compras
                .Include(c => c.Proveedor)
                .Include(c => c.Detalles).ThenInclude(d => d.Producto)
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == id);
            if (compra == null) return NotFound();
            return View(compra);
        }

        public async Task<IActionResult> Print(int id)
        {
            var compra = await _context.Compras
                .Include(c => c.Proveedor)
                .Include(c => c.Detalles).ThenInclude(d => d.Producto)
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == id);
            if (compra == null) return NotFound();
            return View(compra);
        }

        public async Task<IActionResult> Export(int id)
        {
            var compra = await _context.Compras
                .Include(c => c.Proveedor)
                .Include(c => c.Detalles).ThenInclude(d => d.Producto)
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == id);
            if (compra == null) return NotFound();

            OfficeOpenXml.ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
            using var package = new OfficeOpenXml.ExcelPackage();
            var ws = package.Workbook.Worksheets.Add($"Compra_{compra.Id}");

            ws.Cells[1,1].Value = "Compra";
            ws.Cells[1,2].Value = compra.Id;
            ws.Cells[2,1].Value = "Fecha";
            ws.Cells[2,2].Value = compra.Fecha.ToLocalTime();
            ws.Cells[2,2].Style.Numberformat.Format = "dd/MM/yyyy HH:mm";
            ws.Cells[3,1].Value = "Proveedor";
            ws.Cells[3,2].Value = compra.Proveedor?.Nombre;
            ws.Cells[4,1].Value = "Total";
            ws.Cells[4,2].Value = compra.Total;
            ws.Cells[4,2].Style.Numberformat.Format = "$ #,##0.00";

            int start = 6;
            ws.Cells[start,1].Value = "Producto";
            ws.Cells[start,2].Value = "Cantidad";
            ws.Cells[start,3].Value = "Precio Unitario";
            ws.Cells[start,4].Value = "Subtotal";
            int row = start + 1;
            foreach (var d in compra.Detalles)
            {
                ws.Cells[row,1].Value = d.Producto?.Descripcion;
                ws.Cells[row,2].Value = d.Cantidad;
                ws.Cells[row,3].Value = d.PrecioUnitario;
                ws.Cells[row,4].Value = d.Cantidad * d.PrecioUnitario;
                ws.Cells[row,3].Style.Numberformat.Format = "$ #,##0.00";
                ws.Cells[row,4].Style.Numberformat.Format = "$ #,##0.00";
                row++;
            }
            ws.Cells[start,1,start,4].Style.Font.Bold = true;
            ws.Cells[start,1,row-1,4].AutoFitColumns();

            var bytes = package.GetAsByteArray();
            var fileName = $"Compra_{compra.Id}_{DateTime.UtcNow:yyyyMMddHHmmss}.xlsx";
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }

        public async Task<IActionResult> ExportWord(int id)
        {
            var compra = await _context.Compras
                .Include(c => c.Proveedor)
                .Include(c => c.Detalles).ThenInclude(d => d.Producto)
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == id);
            if (compra == null) return NotFound();

            var sb = new System.Text.StringBuilder();
            sb.Append("<html><head><meta charset='utf-8'><style>");
            sb.Append("table{border-collapse:collapse;width:100%} th,td{border:1px solid #ddd;padding:6px} th{background:#f1f5f9;text-align:left} .text-end{text-align:right}");
            sb.Append("</style></head><body>");
            sb.Append($"<h2>Compra #{compra.Id}</h2>");
            sb.Append($"<p><strong>Fecha:</strong> {compra.Fecha.ToLocalTime():dd/MM/yyyy HH:mm}</p>");
            sb.Append($"<p><strong>Proveedor:</strong> {compra.Proveedor?.Nombre}</p>");
            sb.Append($"<p><strong>Total:</strong> {compra.Total:C2}</p>");
            sb.Append("<h3>Items</h3>");
            sb.Append("<table><thead><tr><th>Producto</th><th class='text-end'>Cantidad</th><th class='text-end'>Precio Unitario</th><th class='text-end'>Subtotal</th></tr></thead><tbody>");
            foreach (var d in compra.Detalles)
            {
                var subtotal = d.Cantidad * d.PrecioUnitario;
                sb.Append($"<tr><td>{System.Net.WebUtility.HtmlEncode(d.Producto?.Descripcion)}</td><td class='text-end'>{d.Cantidad}</td><td class='text-end'>{d.PrecioUnitario:C2}</td><td class='text-end'>{subtotal:C2}</td></tr>");
            }
            sb.Append("</tbody><tfoot><tr><th colspan='3' class='text-end'>Total</th><th class='text-end'>" + compra.Total.ToString("C2") + "</th></tr></tfoot></table>");
            sb.Append("</body></html>");

            var bytes = System.Text.Encoding.UTF8.GetBytes(sb.ToString());
            var fileName = $"Compra_{compra.Id}_{DateTime.UtcNow:yyyyMMddHHmmss}.doc";
            return File(bytes, "application/msword", fileName);
        }
    }
}
