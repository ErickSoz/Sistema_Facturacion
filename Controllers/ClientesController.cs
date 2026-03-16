using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Sistema_Facturacion.Data;
using Sistema_Facturacion.Models;

namespace Sistema_Facturacion.Controllers
{
    [Authorize(Policy = "SalesOrAdmin")]
    public class ClientesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IMemoryCache _memoryCache;
        private const string ClientesCacheKey = "ClientesCache";

        public ClientesController(ApplicationDbContext context, IMemoryCache memoryCache) => (_context, _memoryCache) = (context, memoryCache);

        public async Task<IActionResult> Index(string? q, int page = 1, int pageSize = 12)
        {
            q = (q ?? string.Empty).Trim();
            var query = _context.Clientes.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(q))
            {
                query = query.Where(c => (c.Nombre != null && EF.Functions.Like(c.Nombre, $"%{q}%"))
                    || (c.Telefono != null && EF.Functions.Like(c.Telefono, $"%{q}%"))
                    || (c.Email != null && EF.Functions.Like(c.Email, $"%{q}%")));
            }
            var total = await query.CountAsync();
            var items = await query.OrderBy(c => c.Nombre)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            ViewBag.Q = q;
            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = total;
            return View(items);
        }

        public async Task<IActionResult> Details(int id)
        {
            var entity = await _context.Clientes.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
            if (entity == null) return NotFound();
            return View(entity);
        }

        public IActionResult Create() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Cliente model)
        {
            if (!ModelState.IsValid) return View(model);
            _context.Clientes.Add(model);
            await _context.SaveChangesAsync();

            // Invalidar caché de clientes
            _memoryCache.Remove(ClientesCacheKey);

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var entity = await _context.Clientes.FindAsync(id);
            if (entity == null) return NotFound();
            return View(entity);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Cliente model)
        {
            if (id != model.Id) return BadRequest();
            if (!ModelState.IsValid) return View(model);
            _context.Entry(model).State = EntityState.Modified;
            try { await _context.SaveChangesAsync(); }
            catch (DbUpdateConcurrencyException)
            {
                if (!await _context.Clientes.AnyAsync(e => e.Id == id)) return NotFound();
                throw;
            }

            // Invalidar caché de clientes
            _memoryCache.Remove(ClientesCacheKey);

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int id)
        {
            var entity = await _context.Clientes.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
            if (entity == null) return NotFound();
            return View(entity);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var cliente = await _context.Clientes.FindAsync(id);
            if (cliente == null) return NotFound();

            var facturas = await _context.Facturas
                .Include(f => f.Detalles)
                .ThenInclude(d => d.Producto)
                .Where(f => f.ClienteId == id)
                .ToListAsync();
            foreach (var f in facturas)
            {
                foreach (var d in f.Detalles)
                {
                    if (d.Producto != null)
                    {
                        d.Producto.Stock += d.Cantidad;
                        _context.MovimientosInventario.Add(new MovimientoInventario
                        {
                            ProductoId = d.Producto.Id,
                            Cantidad = d.Cantidad,
                            Tipo = "Entrada",
                            Fecha = DateTime.UtcNow,
                            Observacion = $"Eliminación cliente - Factura #{f.Id}"
                        });
                    }
                }
                _context.Facturas.Remove(f);
            }
            _context.Clientes.Remove(cliente);
            await _context.SaveChangesAsync();
            TempData["StatusMessage"] = "Cliente eliminado.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Clientes/Search?q=term
        [HttpGet]
        public async Task<IActionResult> Search(string? q)
        {
            q = (q ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(q)) return Json(Array.Empty<object>());
            var results = await _context.Clientes.AsNoTracking()
                .Where(c => (c.Nombre != null && EF.Functions.Like(c.Nombre, $"%{q}%"))
                         || (c.Telefono != null && EF.Functions.Like(c.Telefono, $"%{q}%"))
                         || (c.Email != null && EF.Functions.Like(c.Email, $"%{q}%")))
                .OrderBy(c => c.Nombre)
                .Take(10)
                .Select(c => new { id = c.Id, nombre = c.Nombre, telefono = c.Telefono, email = c.Email })
                .ToListAsync();
            return Json(results);
        }
    }
}
