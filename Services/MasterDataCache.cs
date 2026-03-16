using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Sistema_Facturacion.Data;
using Sistema_Facturacion.Models;

namespace Sistema_Facturacion.Services
{
    public interface IMasterDataCache
    {
        Task<List<Producto>> GetProductosAsync(CancellationToken ct = default);
        void InvalidateProductos();

        Task<List<Cliente>> GetClientesAsync(CancellationToken ct = default);
        void InvalidateClientes();

        Task<List<Categoria>> GetCategoriasAsync(CancellationToken ct = default);
        void InvalidateCategorias();

        Task<List<Marca>> GetMarcasAsync(CancellationToken ct = default);
        void InvalidateMarcas();
    }

    public class MasterDataCache : IMasterDataCache
    {
        private readonly IMemoryCache _cache;
        private readonly ApplicationDbContext _db;
        private readonly MemoryCacheEntryOptions _opts;

        private const string KeyProductos = "ProductosCache";
        private const string KeyClientes = "ClientesCache";
        private const string KeyCategorias = "CategoriasCache";
        private const string KeyMarcas = "MarcasCache";

        public MasterDataCache(IMemoryCache cache, ApplicationDbContext db)
        {
            _cache = cache;
            _db = db;
            _opts = new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10) };
        }

        public async Task<List<Producto>> GetProductosAsync(CancellationToken ct = default)
        {
            return await _cache.GetOrCreateAsync(KeyProductos, async entry =>
            {
                entry.SetOptions(_opts);
                return await _db.Productos.AsNoTracking().OrderBy(p => p.Descripcion).ToListAsync(ct);
            });
        }

        public void InvalidateProductos() => _cache.Remove(KeyProductos);

        public async Task<List<Cliente>> GetClientesAsync(CancellationToken ct = default)
        {
            return await _cache.GetOrCreateAsync(KeyClientes, async entry =>
            {
                entry.SetOptions(_opts);
                return await _db.Clientes.AsNoTracking().OrderBy(c => c.Nombre).ToListAsync(ct);
            });
        }

        public void InvalidateClientes() => _cache.Remove(KeyClientes);

        public async Task<List<Categoria>> GetCategoriasAsync(CancellationToken ct = default)
        {
            return await _cache.GetOrCreateAsync(KeyCategorias, async entry =>
            {
                entry.SetOptions(_opts);
                return await _db.Categorias.AsNoTracking().OrderBy(c => c.Nombre).ToListAsync(ct);
            });
        }

        public void InvalidateCategorias() => _cache.Remove(KeyCategorias);

        public async Task<List<Marca>> GetMarcasAsync(CancellationToken ct = default)
        {
            return await _cache.GetOrCreateAsync(KeyMarcas, async entry =>
            {
                entry.SetOptions(_opts);
                return await _db.Marcas.AsNoTracking().OrderBy(m => m.Nombre).ToListAsync(ct);
            });
        }

        public void InvalidateMarcas() => _cache.Remove(KeyMarcas);
    }
}
