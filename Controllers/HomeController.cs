using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sistema_Facturacion.Data;
using Sistema_Facturacion.Models;
using Sistema_Facturacion.ViewModels;

namespace Sistema_Facturacion.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ApplicationDbContext _context;

        public HomeController(ILogger<HomeController> logger, ApplicationDbContext context)
        {
            _logger = logger;
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // Bordes de día según hora local, convertidos a UTC para consultar
            var tz = TimeZoneInfo.Local;
            var todayLocal = DateTime.Now.Date; // inicio del día local
            var todayStart = TimeZoneInfo.ConvertTimeToUtc(todayLocal, tz);
            var todayEnd = TimeZoneInfo.ConvertTimeToUtc(todayLocal.AddDays(1), tz);

            var ayerStart = TimeZoneInfo.ConvertTimeToUtc(todayLocal.AddDays(-1), tz);
            var ayerEnd = todayStart;

            var nowUtc = DateTime.UtcNow;
            var firstOfMonth = new DateTime(nowUtc.Year, nowUtc.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var nextMonth = firstOfMonth.AddMonths(1);
            var prevMonthStart = firstOfMonth.AddMonths(-1);
            var prevMonthEnd = firstOfMonth;

            var vm = new DashboardViewModel
            {
                TotalProductos = await _context.Productos.CountAsync(),
                StockTotal = await _context.Productos.SumAsync(p => (int?)p.Stock) ?? 0,
                TotalClientes = await _context.Clientes.CountAsync(),
                FacturasEsteMes = await _context.Facturas.CountAsync(f => f.Fecha >= firstOfMonth && f.Fecha < nextMonth),
                VentasEsteMes = await _context.Facturas
                    .Where(f => f.Fecha >= firstOfMonth && f.Fecha < nextMonth)
                    .SumAsync(f => (decimal?)f.Total) ?? 0m,
                ProductosBajoStock = await _context.Productos.CountAsync(p => p.Stock <= 5),

                // KPIs del día (en UTC pero bordes de día local)
                FacturasHoy = await _context.Facturas.CountAsync(f => f.Fecha >= todayStart && f.Fecha < todayEnd),
                VentasHoy = await _context.Facturas
                    .Where(f => f.Fecha >= todayStart && f.Fecha < todayEnd)
                    .SumAsync(f => (decimal?)f.Total) ?? 0m,

                // Mes anterior
                FacturasMesAnterior = await _context.Facturas.CountAsync(f => f.Fecha >= prevMonthStart && f.Fecha < prevMonthEnd),
                VentasMesAnterior = await _context.Facturas
                    .Where(f => f.Fecha >= prevMonthStart && f.Fecha < prevMonthEnd)
                    .SumAsync(f => (decimal?)f.Total) ?? 0m,

                // Ayer (bordes de día local)
                FacturasAyer = await _context.Facturas.CountAsync(f => f.Fecha >= ayerStart && f.Fecha < ayerEnd),
                VentasAyer = await _context.Facturas
                    .Where(f => f.Fecha >= ayerStart && f.Fecha < ayerEnd)
                    .SumAsync(f => (decimal?)f.Total) ?? 0m,
            };

            vm.TicketPromedioHoy = vm.FacturasHoy > 0 ? Math.Round(vm.VentasHoy / vm.FacturasHoy, 2) : 0m;
            vm.VarVentasMesPct = vm.VentasMesAnterior == 0 ? (vm.VentasEsteMes > 0 ? 100m : 0m) : Math.Round(((vm.VentasEsteMes - vm.VentasMesAnterior) / vm.VentasMesAnterior) * 100m, 2);
            vm.VarFacturasMesPct = vm.FacturasMesAnterior == 0 ? (vm.FacturasEsteMes > 0 ? 100m : 0m) : Math.Round(((vm.FacturasEsteMes - vm.FacturasMesAnterior) / (decimal)vm.FacturasMesAnterior) * 100m, 2);
            vm.VarVentasHoyPct = vm.VentasAyer == 0 ? (vm.VentasHoy > 0 ? 100m : 0m) : Math.Round(((vm.VentasHoy - vm.VentasAyer) / vm.VentasAyer) * 100m, 2);

            // Ventas por mes (últimos 6 meses)
            var sixMonthsAgo = firstOfMonth.AddMonths(-5);
            var ventasPorMes = await _context.Facturas
                .Where(f => f.Fecha >= sixMonthsAgo && f.Fecha < nextMonth)
                .GroupBy(f => new { f.Fecha.Year, f.Fecha.Month })
                .Select(g => new { g.Key.Year, g.Key.Month, Total = g.Sum(x => x.Total) })
                .ToListAsync();

            var labelsVentas = new List<string>();
            var dataVentas = new List<decimal>();
            for (var d = sixMonthsAgo; d < nextMonth; d = d.AddMonths(1))
            {
                var match = ventasPorMes.FirstOrDefault(x => x.Year == d.Year && x.Month == d.Month);
                labelsVentas.Add($"{d:MMM yyyy}");
                dataVentas.Add(match?.Total ?? 0m);
            }
            vm.VentasMesLabels = labelsVentas;
            vm.VentasMesData = dataVentas;

            // Stock por categoría
            var stockCat = await _context.Productos
                .Include(p => p.Categoria)
                .GroupBy(p => p.Categoria != null ? p.Categoria.Nombre : "Sin categoría")
                .Select(g => new { Categoria = g.Key, Stock = g.Sum(x => x.Stock) })
                .OrderByDescending(x => x.Stock)
                .ToListAsync();

            vm.StockCatLabels = stockCat.Select(x => x.Categoria).ToList();
            vm.StockCatData = stockCat.Select(x => x.Stock).ToList();

            // Top productos del mes (por cantidad)
            var top = await _context.FacturaDetalles
                .Include(d => d.Factura)
                .Include(d => d.Producto)
                .Where(d => d.Factura!.Fecha >= firstOfMonth && d.Factura!.Fecha < nextMonth)
                .GroupBy(d => new { d.ProductoId, d.Producto!.Descripcion })
                .Select(g => new { g.Key.Descripcion, Cant = g.Sum(x => x.Cantidad) })
                .OrderByDescending(x => x.Cant)
                .Take(5)
                .ToListAsync();

            vm.TopProdLabels = top.Select(x => x.Descripcion).ToList();
            vm.TopProdData = top.Select(x => x.Cant).ToList();

            // Facturas recientes
            vm.FacturasRecientes = await _context.Facturas
                .Include(f => f.Cliente)
                .OrderByDescending(f => f.Fecha)
                .Take(8)
                .Select(f => new RecentFacturaVM
                {
                    Id = f.Id,
                    Codigo = f.Codigo,
                    Fecha = f.Fecha,
                    Cliente = f.Cliente != null ? f.Cliente.Nombre : string.Empty,
                    Total = f.Total
                })
                .ToListAsync();

            // Bajo stock detalle (top 8)
            vm.BajoStockLista = await _context.Productos
                .OrderBy(p => p.Stock)
                .Take(8)
                .Select(p => new LowStockVM { Codigo = p.Codigo, Descripcion = p.Descripcion, Stock = p.Stock })
                .ToListAsync();

            return View(vm);
        }

        [AllowAnonymous]
        public IActionResult Privacy()
        {
            return View();
        }

        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
