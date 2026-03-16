using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sistema_Facturacion.Data;
using Sistema_Facturacion.Models;
using Sistema_Facturacion.Services;

namespace Sistema_Facturacion.Controllers
{
    [Authorize(Policy = "AdminOnly")]
    public class MarcasController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IMasterDataCache _cache;
        public MarcasController(ApplicationDbContext context, IMasterDataCache cache) => (_context, _cache) = (context, cache);

        // GET: Marcas
        public async Task<IActionResult> Index()
        {
            return View(await _context.Marcas.AsNoTracking().OrderBy(m => m.Nombre).ToListAsync());
        }

        // GET: Marcas/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var marca = await _context.Marcas.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
            if (marca == null) return NotFound();
            return View(marca);
        }

        // GET: Marcas/Create
        public IActionResult Create() => View();

        // POST: Marcas/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Marca model)
        {
            if (!ModelState.IsValid) return View(model);
            _context.Marcas.Add(model);
            await _context.SaveChangesAsync();

            // Invalidar cache
            _cache.InvalidateMarcas();

            return RedirectToAction(nameof(Index));
        }

        // GET: Marcas/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var marca = await _context.Marcas.FindAsync(id);
            if (marca == null) return NotFound();
            return View(marca);
        }

        // POST: Marcas/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Marca model)
        {
            if (id != model.Id) return BadRequest();
            if (!ModelState.IsValid) return View(model);

            _context.Entry(model).State = EntityState.Modified;
            try
            {
                await _context.SaveChangesAsync();

                // Invalidar cache
                _cache.InvalidateMarcas();

                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await _context.Marcas.AnyAsync(e => e.Id == id)) return NotFound();
                throw;
            }
        }

        // GET: Marcas/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var marca = await _context.Marcas.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
            if (marca == null) return NotFound();
            return View(marca);
        }

        // POST: Marcas/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var marca = await _context.Marcas.FindAsync(id);
            if (marca == null) return NotFound();
            var inUseCount = await _context.Productos.CountAsync(p => p.MarcaId == id);
            if (inUseCount > 0)
            {
                TempData["StatusMessage"] = "No se puede eliminar la marca porque está en uso por productos.";
                return RedirectToAction(nameof(Details), new { id });
            }
            _context.Marcas.Remove(marca);
            await _context.SaveChangesAsync();
            _cache.InvalidateMarcas();
            TempData["StatusMessage"] = "Marca eliminada.";
            return RedirectToAction(nameof(Index));
        }
    }
}
