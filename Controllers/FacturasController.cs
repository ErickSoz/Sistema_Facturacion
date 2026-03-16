using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sistema_Facturacion.Data;
using Sistema_Facturacion.Models;
using Sistema_Facturacion.ViewModels;
using Sistema_Facturacion.ViewModels.Facturas;
using System.Security.Cryptography;
using System.Text;

namespace Sistema_Facturacion.Controllers
{
    [Authorize(Policy = "SalesOrAdmin")]
    public class FacturasController : Controller
    {
        private readonly ApplicationDbContext _context;
        public FacturasController(ApplicationDbContext context) => _context = context;

        private static string GenCodigo()
        {
            // Código compacto con fecha y aleatorio: F-YYMMDD-XXXX
            var now = DateTime.UtcNow;
            Span<byte> buf = stackalloc byte[2];
            RandomNumberGenerator.Fill(buf);
            var rand = BitConverter.ToUInt16(buf);
            return $"F-{now:yyMMdd}-{rand % 10000:0000}";
        }

        public async Task<IActionResult> Index(string? q, DateTime? desde, DateTime? hasta, int page = 1, int pageSize = 25)
        {
            q = (q ?? string.Empty).Trim();
            var baseQuery = _context.Facturas
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(q))
                baseQuery = baseQuery.Where(f => EF.Functions.Like(f.Id.ToString(), $"%{q}%") || (f.Codigo != null && EF.Functions.Like(f.Codigo, $"%{q}%")));
            if (desde.HasValue) baseQuery = baseQuery.Where(f => f.Fecha >= desde.Value);
            if (hasta.HasValue) baseQuery = baseQuery.Where(f => f.Fecha <= hasta.Value);

            var query = baseQuery
                .OrderByDescending(f => f.Fecha)
                .Select(f => new FacturaListItemViewModel
                {
                    Id = f.Id,
                    Codigo = f.Codigo,
                    Fecha = f.Fecha,
                    Cliente = f.Cliente != null ? f.Cliente.Nombre : string.Empty,
                    Total = f.Total,
                    Items = f.Detalles.Count,
                    Estado = f.Estado
                });

            var total = await query.CountAsync();
            var facturas = await query
                .OrderByDescending(f => f.Fecha)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.Q = q;
            ViewBag.Desde = desde?.ToString("yyyy-MM-dd");
            ViewBag.Hasta = hasta?.ToString("yyyy-MM-dd");
            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = total;

            return View(facturas);
        }

        public async Task<IActionResult> Details(int id)
        {
            var f = await _context.Facturas
                .Include(x => x.Cliente)
                .Include(x => x.Detalles).ThenInclude(d => d.Producto)
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id);
            if (f == null) return NotFound();
            return View(f);
        }

        // Vista amigable para impresión (recibo)
        [HttpGet]
        public async Task<IActionResult> Print(int id)
        {
            var f = await _context.Facturas
                .Include(x => x.Cliente)
                .Include(x => x.Detalles).ThenInclude(d => d.Producto)
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id);
            if (f == null) return NotFound();
            return View(f);
        }

        public async Task<IActionResult> Create()
        {
            var productos = await _context.Productos.AsNoTracking().OrderBy(p => p.Descripcion).ToListAsync();
            var vm = new FacturaCreateViewModel
            {
                Clientes = new SelectList(await _context.Clientes.AsNoTracking().OrderBy(c => c.Nombre).ToListAsync(), "Id", "Nombre"),
                Productos = new SelectList(productos, "Id", "Descripcion"),
                ProductosOptions = productos.Select(p => new ProductOptionVM { Id = p.Id, Descripcion = p.Descripcion, PrecioVenta = p.PrecioVenta }).ToList()
            };
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(FacturaCreateViewModel vm)
        {
            if ((vm.ClienteId == null || vm.ClienteId <= 0) && string.IsNullOrWhiteSpace(vm.NuevoClienteNombre))
            {
                ModelState.AddModelError("NuevoClienteNombre", "Ingrese el nombre del cliente o seleccione uno.");
            }

            if (!ModelState.IsValid)
            {
                var productos = await _context.Productos.AsNoTracking().OrderBy(p => p.Descripcion).ToListAsync();
                vm.Clientes = new SelectList(await _context.Clientes.AsNoTracking().OrderBy(c => c.Nombre).ToListAsync(), "Id", "Nombre", vm.ClienteId);
                vm.Productos = new SelectList(productos, "Id", "Descripcion");
                vm.ProductosOptions = productos.Select(p => new ProductOptionVM { Id = p.Id, Descripcion = p.Descripcion, PrecioVenta = p.PrecioVenta }).ToList();
                return View(vm);
            }

            int clienteId;
            if (vm.ClienteId != null && vm.ClienteId > 0)
            {
                clienteId = vm.ClienteId.Value;
            }
            else
            {
                var nuevo = new Cliente
                {
                    Nombre = vm.NuevoClienteNombre!.Trim(),
                    Telefono = vm.NuevoClienteTelefono,
                    Email = vm.NuevoClienteEmail,
                    Activo = true
                };
                _context.Clientes.Add(nuevo);
                await _context.SaveChangesAsync();
                clienteId = nuevo.Id;
            }

            var factura = new Factura { ClienteId = clienteId, Fecha = DateTime.UtcNow };
            factura.Codigo = GenCodigo();
            // Evitar colisiones (muy raro). Reintenta unas pocas veces.
            for (int i = 0; i < 3; i++)
            {
                if (!await _context.Facturas.AnyAsync(f => f.Codigo == factura.Codigo)) break;
                factura.Codigo = GenCodigo();
            }

            decimal total = 0m;

            var prodIds = vm.Items.Where(i => i.ProductoId > 0 && i.Cantidad > 0).Select(i => i.ProductoId).Distinct().ToList();
            var productosMap = await _context.Productos.Where(p => prodIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id);

            foreach (var it in vm.Items.Where(i => i.ProductoId > 0 && i.Cantidad > 0))
            {
                if (!productosMap.TryGetValue(it.ProductoId, out var p)) continue;
                if (p.Stock < it.Cantidad)
                {
                    ModelState.AddModelError(string.Empty, $"Stock insuficiente para {p.Descripcion} (disp: {p.Stock}).");
                    var productos = await _context.Productos.AsNoTracking().OrderBy(pr => pr.Descripcion).ToListAsync();
                    vm.Clientes = new SelectList(await _context.Clientes.AsNoTracking().OrderBy(c => c.Nombre).ToListAsync(), "Id", "Nombre", vm.ClienteId);
                    vm.Productos = new SelectList(productos, "Id", "Descripcion");
                    vm.ProductosOptions = productos.Select(pr => new ProductOptionVM { Id = pr.Id, Descripcion = pr.Descripcion, PrecioVenta = pr.PrecioVenta }).ToList();
                    return View(vm);
                }
                p.Stock -= it.Cantidad;
                var precio = p.PrecioVenta;
                total += precio * it.Cantidad;
                factura.Detalles.Add(new FacturaDetalle { ProductoId = p.Id, Cantidad = it.Cantidad, PrecioUnitario = precio });
                _context.MovimientosInventario.Add(new MovimientoInventario
                {
                    ProductoId = p.Id,
                    Cantidad = it.Cantidad,
                    Tipo = "Salida",
                    Fecha = DateTime.UtcNow,
                    Observacion = "Venta"
                });
            }
            factura.Total = total;

            if (factura.Detalles.Count == 0)
            {
                ModelState.AddModelError(string.Empty, "Debe agregar al menos un producto válido.");
                var productos = await _context.Productos.AsNoTracking().OrderBy(p => p.Descripcion).ToListAsync();
                vm.Clientes = new SelectList(await _context.Clientes.AsNoTracking().OrderBy(c => c.Nombre).ToListAsync(), "Id", "Nombre", vm.ClienteId);
                vm.Productos = new SelectList(productos, "Id", "Descripcion");
                vm.ProductosOptions = productos.Select(p => new ProductOptionVM { Id = p.Id, Descripcion = p.Descripcion, PrecioVenta = p.PrecioVenta }).ToList();
                return View(vm);
            }

            _context.Facturas.Add(factura);
            await _context.SaveChangesAsync();

            // Se elimina el segundo ajuste de stock para evitar duplicado y negativos.
            // El stock ya fue verificado y descontado en el bucle anterior.

            return RedirectToAction(nameof(Details), new { id = factura.Id });
        }

        public async Task<IActionResult> Delete(int id)
        {
            var f = await _context.Facturas
                .Include(x => x.Cliente)
                .Include(x => x.Detalles).ThenInclude(d => d.Producto)
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id);
            if (f == null) return NotFound();
            return View(f);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var f = await _context.Facturas
                .Include(x => x.Detalles)
                .ThenInclude(d => d.Producto)
                .FirstOrDefaultAsync(x => x.Id == id);
            if (f == null) return NotFound();

            foreach (var d in f.Detalles)
            {
                if (d.Producto == null)
                {
                    d.Producto = await _context.Productos.FindAsync(d.ProductoId);
                }
                if (d.Producto != null)
                {
                    d.Producto.Stock += d.Cantidad;
                    _context.MovimientosInventario.Add(new MovimientoInventario
                    {
                        ProductoId = d.Producto.Id,
                        Cantidad = d.Cantidad,
                        Tipo = "Entrada",
                        Fecha = DateTime.UtcNow,
                        Observacion = $"Anulación factura #{id}"
                    });
                }
            }

            _context.Facturas.Remove(f);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> Anular(int id)
        {
            var factura = await _context.Facturas
                .Include(f => f.Detalles)
                .FirstOrDefaultAsync(f => f.Id == id);

            if (factura == null)
            {
                return NotFound();
            }

            if (factura.Estado != FacturaEstado.Emitida)
            {
                TempData["StatusMessage"] = "Error: Solo se pueden anular facturas emitidas.";
                return RedirectToAction(nameof(Details), new { id = id });
            }

            factura.Estado = FacturaEstado.Anulada;

            // Revert stock and create inventory movements
            foreach (var detalle in factura.Detalles)
            {
                var producto = await _context.Productos.FindAsync(detalle.ProductoId);
                if (producto != null)
                {
                    producto.Stock += detalle.Cantidad;
                    _context.MovimientosInventario.Add(new MovimientoInventario
                    {
                        ProductoId = producto.Id,
                        Fecha = DateTime.UtcNow,
                        Cantidad = detalle.Cantidad,
                        Tipo = "Anulación",
                        Observacion = $"Anulación Factura #{factura.Codigo ?? factura.Id.ToString()}"
                    });
                }
            }

            await _context.SaveChangesAsync();

            TempData["StatusMessage"] = "Factura anulada correctamente.";
            return RedirectToAction(nameof(Details), new { id = id });
        }

        // Acción ReEmitir eliminada
    }
}
