using System;
using System.Collections.Generic;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using OfficeOpenXml;

namespace Benchmarks.Runner
{
    [MemoryDiagnoser]
    public class ReportesExportBenchmarks
    {
        private List<(DateTime Fecha, string Cliente, decimal Total)> ventasSmall = new();
        private List<(DateTime Fecha, string Cliente, decimal Total)> ventasLarge = new();

        private List<(string Categoria, int Cantidad, decimal Importe)> ventasCatSmall = new();
        private List<(string Categoria, int Cantidad, decimal Importe)> ventasCatLarge = new();

        private List<(string Codigo, string Descripcion, int Cantidad, decimal Importe)> topSmall = new();
        private List<(string Codigo, string Descripcion, int Cantidad, decimal Importe)> topLarge = new();

        private List<(string Codigo, string Descripcion, int Cantidad, decimal Ventas, decimal Costo)> utilidadSmall = new();
        private List<(string Codigo, string Descripcion, int Cantidad, decimal Ventas, decimal Costo)> utilidadLarge = new();

        [GlobalSetup]
        public void Setup()
        {
            var rnd = new Random(42);
            for (int i = 0; i < 100; i++)
            {
                ventasSmall.Add((DateTime.UtcNow.AddDays(-i), "Cliente " + i, (decimal)rnd.NextDouble() * 1000));
                ventasCatSmall.Add(("Cat " + (i % 10), rnd.Next(1, 100), (decimal)rnd.NextDouble() * 10000));
                topSmall.Add(("C" + i, "P" + i, rnd.Next(1, 1000), (decimal)rnd.NextDouble() * 1000));
                utilidadSmall.Add(("C" + i, "P" + i, rnd.Next(1, 1000), (decimal)rnd.NextDouble() * 1000, (decimal)rnd.NextDouble() * 800));
            }
            for (int i = 0; i < 20000; i++)
            {
                ventasLarge.Add((DateTime.UtcNow.AddDays(-i), "Cliente " + (i % 500), (decimal)rnd.NextDouble() * 1000));
                ventasCatLarge.Add(("Cat " + (i % 50), rnd.Next(1, 1000), (decimal)rnd.NextDouble() * 10000));
                topLarge.Add(("C" + (i % 500), "P" + (i % 500), rnd.Next(1, 5000), (decimal)rnd.NextDouble() * 1000));
                utilidadLarge.Add(("C" + (i % 500), "P" + (i % 500), rnd.Next(1, 5000), (decimal)rnd.NextDouble() * 1000, (decimal)rnd.NextDouble() * 800));
            }
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
        }

        [Benchmark]
        public byte[] ExportVentasSmall()
        {
            using var p = new ExcelPackage();
            var ws = p.Workbook.Worksheets.Add("Ventas");
            ws.Cells[1, 1].LoadFromCollection(ventasSmall, true);
            return p.GetAsByteArray();
        }

        [Benchmark]
        public byte[] ExportVentasLarge()
        {
            using var p = new ExcelPackage();
            var ws = p.Workbook.Worksheets.Add("Ventas");
            ws.Cells[1, 1].LoadFromCollection(ventasLarge, true);
            return p.GetAsByteArray();
        }

        [Benchmark]
        public byte[] ExportVentasCatLarge()
        {
            using var p = new ExcelPackage();
            var ws = p.Workbook.Worksheets.Add("VentasCat");
            ws.Cells[1, 1].LoadFromCollection(ventasCatLarge, true);
            return p.GetAsByteArray();
        }

        [Benchmark]
        public byte[] ExportTopLarge()
        {
            using var p = new ExcelPackage();
            var ws = p.Workbook.Worksheets.Add("Top");
            ws.Cells[1, 1].LoadFromCollection(topLarge, true);
            return p.GetAsByteArray();
        }

        [Benchmark]
        public byte[] ExportUtilidadLarge()
        {
            using var p = new ExcelPackage();
            var ws = p.Workbook.Worksheets.Add("Utilidad");
            ws.Cells[1, 1].LoadFromCollection(utilidadLarge, true);
            return p.GetAsByteArray();
        }
    }

    public static class Program
    {
        public static void Main(string[] args)
        {
            BenchmarkRunner.Run<ReportesExportBenchmarks>();
        }
    }
}
