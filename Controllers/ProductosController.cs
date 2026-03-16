using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Sistema_Facturacion.Data;
using Sistema_Facturacion.Models;

namespace Sistema_Facturacion.Controllers
{
    [Authorize(Policy = "AdminOnly")]
    public class ProductosController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IMemoryCache _memoryCache;
        private const string ProductosCacheKey = "ProductosCache";
        public ProductosController(ApplicationDbContext context, IMemoryCache memoryCache) => (_context, _memoryCache) = (context, memoryCache);

        // GET: Productos
        public async Task<IActionResult> Index(string? q, int page = 1, int pageSize = 12)
        {
            q = (q ?? string.Empty).Trim();

            var query = _context.Productos
                .Include(p => p.Categoria)
                .Include(p => p.Marca)
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(q))
            {
                query = query.Where(p => EF.Functions.Like(p.Descripcion, $"%{q}%") || EF.Functions.Like(p.Codigo, $"%{q}%"));
            }

            var totalCount = await query.CountAsync();
            var items = await query
                .OrderBy(p => p.Descripcion)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.Q = q;
            ViewBag.TotalCount = totalCount;
            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;

            return View(items);
        }

        // GET: Productos/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var prod = await _context.Productos
                .Include(p => p.Categoria)
                .Include(p => p.Marca)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == id);
            if (prod == null) return NotFound();
            return View(prod);
        }

        private static string GenCodigo()
        {
            var now = DateTime.UtcNow;
            Span<byte> buf = stackalloc byte[2];
            RandomNumberGenerator.Fill(buf);
            var rand = BitConverter.ToUInt16(buf);
            return $"P-{now:yyMMdd}-{rand % 10000:0000}";
        }

        // GET: Productos/Create
        public IActionResult Create()
        {
            ViewBag.Categorias = _context.Categorias.AsNoTracking().Where(c => c.Activo).OrderBy(c => c.Nombre).ToList();
            ViewBag.Marcas = _context.Marcas.AsNoTracking().Where(m => m.Activo).OrderBy(m => m.Nombre).ToList();
            ViewBag.Codigo = GenCodigo();
            return View();
        }

        // POST: Productos/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Producto model)
        {
            if (string.IsNullOrWhiteSpace(model.Codigo))
            {
                // generar y evitar colisiones
                model.Codigo = GenCodigo();
                for (int i = 0; i < 3 && await _context.Productos.AnyAsync(p => p.Codigo == model.Codigo); i++)
                {
                    model.Codigo = GenCodigo();
                }
                // quitar validación Required de Codigo si aplica
                ModelState.Remove(nameof(Producto.Codigo));
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Categorias = await _context.Categorias.AsNoTracking().Where(c => c.Activo).OrderBy(c => c.Nombre).ToListAsync();
                ViewBag.Marcas = await _context.Marcas.AsNoTracking().Where(m => m.Activo).OrderBy(m => m.Nombre).ToListAsync();
                ViewBag.Codigo = model.Codigo;
                return View(model);
            }

            // Validación de Código único
            if (await _context.Productos.AnyAsync(p => p.Codigo == model.Codigo))
            {
                ModelState.AddModelError("Codigo", "El código ya existe. Ingrese uno diferente.");
                ViewBag.Categorias = await _context.Categorias.AsNoTracking().Where(c => c.Activo).OrderBy(c => c.Nombre).ToListAsync();
                ViewBag.Marcas = await _context.Marcas.AsNoTracking().Where(m => m.Activo).OrderBy(m => m.Nombre).ToListAsync();
                ViewBag.Codigo = model.Codigo;
                return View(model);
            }

            try
            {
                _context.Productos.Add(model);
                await _context.SaveChangesAsync();

                // Invalidar caché de productos
                _memoryCache.Remove(ProductosCacheKey);

                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError("Codigo", "El código ya existe. Ingrese uno diferente.");
                ViewBag.Categorias = await _context.Categorias.AsNoTracking().Where(c => c.Activo).OrderBy(c => c.Nombre).ToListAsync();
                ViewBag.Marcas = await _context.Marcas.AsNoTracking().Where(m => m.Activo).OrderBy(m => m.Nombre).ToListAsync();
                ViewBag.Codigo = model.Codigo;
                return View(model);
            }
        }

        // GET: Productos/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var prod = await _context.Productos.FindAsync(id);
            if (prod == null) return NotFound();
            ViewBag.Categorias = await _context.Categorias.AsNoTracking().Where(c => c.Activo).OrderBy(c => c.Nombre).ToListAsync();
            ViewBag.Marcas = await _context.Marcas.AsNoTracking().Where(m => m.Activo).OrderBy(m => m.Nombre).ToListAsync();
            return View(prod);
        }

        // POST: Productos/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Producto model)
        {
            if (id != model.Id) return BadRequest();
            if (!ModelState.IsValid)
            {
                ViewBag.Categorias = await _context.Categorias.AsNoTracking().Where(c => c.Activo).OrderBy(c => c.Nombre).ToListAsync();
                ViewBag.Marcas = await _context.Marcas.AsNoTracking().Where(m => m.Activo).OrderBy(m => m.Nombre).ToListAsync();
                return View(model);
            }

            var prodDb = await _context.Productos.FirstOrDefaultAsync(p => p.Id == id);
            if (prodDb == null) return NotFound();

            // Copiar campos editables
            prodDb.Codigo = model.Codigo;
            prodDb.Descripcion = model.Descripcion;
            prodDb.CategoriaId = model.CategoriaId;
            prodDb.MarcaId = model.MarcaId;
            prodDb.PrecioVenta = model.PrecioVenta;
            prodDb.PrecioCompra = model.PrecioCompra;
            prodDb.Stock = model.Stock;
            prodDb.Activo = model.Activo;
            // Asignar token de concurrencia enviado
            prodDb.RowVersion = model.RowVersion;

            try
            {
                await _context.SaveChangesAsync();
                _memoryCache.Remove(ProductosCacheKey);
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateConcurrencyException)
            {
                ModelState.AddModelError(string.Empty, "Otro usuario modificó o eliminó este producto. Vuelva a intentarlo.");
                // Recargar listas y mostrar valores actuales
                ViewBag.Categorias = await _context.Categorias.AsNoTracking().Where(c => c.Activo).OrderBy(c => c.Nombre).ToListAsync();
                ViewBag.Marcas = await _context.Marcas.AsNoTracking().Where(m => m.Activo).OrderBy(m => m.Nombre).ToListAsync();
                // Actualizar RowVersion actual para que el próximo intento funcione
                model.RowVersion = prodDb.RowVersion;
                return View(model);
            }
        }

        // GET: Productos/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var prod = await _context.Productos.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
            if (prod == null) return NotFound();
            return View(prod);
        }

        // POST: Productos/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var prod = await _context.Productos.FindAsync(id);
            if (prod == null) return NotFound();
            if (prod.Activo)
            {
                TempData["StatusMessage"] = "No se puede eliminar: el producto está activo.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var facturaDetalles = await _context.FacturaDetalles.Where(d => d.ProductoId == id).ToListAsync();
            var compraDetalles = await _context.CompraDetalles.Where(d => d.ProductoId == id).ToListAsync();
            var movimientos = await _context.MovimientosInventario.Where(m => m.ProductoId == id).ToListAsync();
            _context.FacturaDetalles.RemoveRange(facturaDetalles);
            _context.CompraDetalles.RemoveRange(compraDetalles);
            _context.MovimientosInventario.RemoveRange(movimientos);

            _context.Productos.Remove(prod);
            await _context.SaveChangesAsync();
            _memoryCache.Remove(ProductosCacheKey);
            TempData["StatusMessage"] = "Producto y todas sus referencias eliminados.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Productos/Search?q=term
        [HttpGet]
        public async Task<IActionResult> Search(string? q)
        {
            q = (q ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(q)) return Json(Array.Empty<object>());
            var results = await _context.Productos.AsNoTracking()
                .Where(p => EF.Functions.Like(p.Descripcion, $"%{q}%") || EF.Functions.Like(p.Codigo, $"%{q}%"))
                .OrderBy(p => p.Descripcion)
                .Take(20)
                .Select(p => new { id = p.Id, descripcion = p.Descripcion, codigo = p.Codigo, precio = p.PrecioVenta, stock = p.Stock })
                .ToListAsync();
            return Json(results);
        }

        // Acción administrativa para normalizar stock
        [Authorize(Policy = "AdminOnly")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> NormalizarStock()
        {
            var afectados = await _context.Productos.Where(p => p.Stock <= 0).ToListAsync();
            foreach (var p in afectados)
            {
                p.Stock = 1;
            }
            if (afectados.Count > 0)
            {
                await _context.SaveChangesAsync();
            }
            TempData["StatusMessage"] = afectados.Count > 0 ? $"Stock normalizado para {afectados.Count} producto(s)." : "Todos los productos ya tenían stock positivo.";
            return RedirectToAction(nameof(Index));
        }
    }
}
