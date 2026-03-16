using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sistema_Facturacion.Data;
using Sistema_Facturacion.Models;
using Sistema_Facturacion.Services;

namespace Sistema_Facturacion.Controllers
{
    [Authorize(Policy = "AdminOnly")]
    public class CategoriasController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IMasterDataCache _cache;
        public CategoriasController(ApplicationDbContext context, IMasterDataCache cache) => (_context, _cache) = (context, cache);

        // GET: Categorias
        public async Task<IActionResult> Index()
        {
            return View(await _context.Categorias.AsNoTracking().OrderBy(c => c.Nombre).ToListAsync());
        }

        // GET: Categorias/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var categoria = await _context.Categorias.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
            if (categoria == null) return NotFound();
            return View(categoria);
        }

        // GET: Categorias/Create
        public IActionResult Create() => View();

        // POST: Categorias/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Categoria model)
        {
            if (!ModelState.IsValid) return View(model);
            _context.Categorias.Add(model);
            await _context.SaveChangesAsync();

            // Invalidar cache
            _cache.InvalidateCategorias();

            return RedirectToAction(nameof(Index));
        }

        // GET: Categorias/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var categoria = await _context.Categorias.FindAsync(id);
            if (categoria == null) return NotFound();
            return View(categoria);
        }

        // POST: Categorias/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Categoria model)
        {
            if (id != model.Id) return BadRequest();
            if (!ModelState.IsValid) return View(model);

            _context.Entry(model).State = EntityState.Modified;
            try
            {
                await _context.SaveChangesAsync();

                // Invalidar cache
                _cache.InvalidateCategorias();

                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await _context.Categorias.AnyAsync(e => e.Id == id)) return NotFound();
                throw;
            }
        }

        // GET: Categorias/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var categoria = await _context.Categorias.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
            if (categoria == null) return NotFound();
            return View(categoria);
        }

        // POST: Categorias/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var categoria = await _context.Categorias.FindAsync(id);
            if (categoria == null) return NotFound();
            var inUseCount = await _context.Productos.CountAsync(p => p.CategoriaId == id);
            if (inUseCount > 0)
            {
                TempData["StatusMessage"] = "No se puede eliminar la categoría porque está en uso por productos.";
                return RedirectToAction(nameof(Details), new { id });
            }
            _context.Categorias.Remove(categoria);
            await _context.SaveChangesAsync();
            _cache.InvalidateCategorias();
            TempData["StatusMessage"] = "Categoría eliminada.";
            return RedirectToAction(nameof(Index));
        }
    }
}
