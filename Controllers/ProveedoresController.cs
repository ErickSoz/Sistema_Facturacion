using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sistema_Facturacion.Data;
using Sistema_Facturacion.Models;

namespace Sistema_Facturacion.Controllers
{
    [Authorize(Policy = "AdminOnly")]
    public class ProveedoresController : Controller
    {
        private readonly ApplicationDbContext _context;
        public ProveedoresController(ApplicationDbContext context) => _context = context;

        public async Task<IActionResult> Index()
        {
            var list = await _context.Proveedores.AsNoTracking().ToListAsync();
            return View(list);
        }

        public async Task<IActionResult> Details(int id)
        {
            var entity = await _context.Proveedores.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
            if (entity == null) return NotFound();
            return View(entity);
        }

        public IActionResult Create() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Proveedor model)
        {
            if (!ModelState.IsValid) return View(model);
            _context.Proveedores.Add(model);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var entity = await _context.Proveedores.FindAsync(id);
            if (entity == null) return NotFound();
            return View(entity);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Proveedor model)
        {
            if (id != model.Id) return BadRequest();
            if (!ModelState.IsValid) return View(model);
            _context.Entry(model).State = EntityState.Modified;
            try { await _context.SaveChangesAsync(); }
            catch (DbUpdateConcurrencyException)
            {
                if (!await _context.Proveedores.AnyAsync(e => e.Id == id)) return NotFound();
                throw;
            }
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int id)
        {
            var entity = await _context.Proveedores.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
            if (entity == null) return NotFound();
            return View(entity);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var entity = await _context.Proveedores.FindAsync(id);
            if (entity == null) return NotFound();
            var compras = await _context.Compras.Include(c => c.Detalles).Where(c => c.ProveedorId == id).ToListAsync();
            foreach (var c in compras)
            {
                _context.CompraDetalles.RemoveRange(c.Detalles);
                _context.Compras.Remove(c);
            }
            _context.Proveedores.Remove(entity);
            await _context.SaveChangesAsync();
            TempData["StatusMessage"] = "Proveedor eliminado.";
            return RedirectToAction(nameof(Index));
        }
    }
}
