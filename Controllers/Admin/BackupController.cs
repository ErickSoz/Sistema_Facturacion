using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using MySqlConnector;

namespace Sistema_Facturacion.Controllers.Admin
{
    [Authorize(Policy = "AdminOnly")]
    public class BackupController : Controller
    {
        private readonly IConfiguration _config;
        public BackupController(IConfiguration config) => _config = config;

        [HttpGet]
        public IActionResult Index() => View();

        private static string? ResolveToolPath(string? tool)
        {
            if (string.IsNullOrWhiteSpace(tool)) return null;
            if (System.IO.Path.IsPathRooted(tool) && System.IO.File.Exists(tool)) return tool;
            var names = new List<string> { tool };
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows) && !tool.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                names.Add(tool + ".exe");

            var searchDirs = new List<string>();
            var path = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
            searchDirs.AddRange(path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries).Select(d => d.Trim()));
            void AddIfExists(string? dir) { if (!string.IsNullOrWhiteSpace(dir) && Directory.Exists(dir)) searchDirs.Add(dir); }

            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                var pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
                var pfx86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
                AddIfExists(Path.Combine(pf, "MySQL", "MySQL Server 8.0", "bin"));
                AddIfExists(Path.Combine(pfx86, "MySQL", "MySQL Server 8.0", "bin"));
                AddIfExists(Path.Combine(pf, "MariaDB", "bin"));
                AddIfExists(Path.Combine("C:\\xampp", "mysql", "bin"));
                AddIfExists(Path.Combine("C:\\Program Files", "MariaDB 10.6", "bin"));
                AddIfExists(Path.Combine("C:\\wamp64", "bin", "mysql"));
                AddIfExists(Path.Combine("C:\\laragon", "bin", "mysql"));
            }

            foreach (var dir in searchDirs.Distinct())
            {
                foreach (var name in names)
                {
                    try
                    {
                        var candidate = System.IO.Path.Combine(dir, name);
                        if (System.IO.File.Exists(candidate)) return candidate;
                        if (Directory.Exists(dir))
                        {
                            var matches = Directory.EnumerateFiles(dir, name, SearchOption.AllDirectories).FirstOrDefault();
                            if (matches != null) return matches;
                        }
                    }
                    catch { }
                }
            }
            return null;
        }

        private static string CreateDefaultsFile(MySqlConnectionStringBuilder csb)
        {
            var tmp = Path.GetTempFileName();
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("[client]");
            if (!string.IsNullOrEmpty(csb.UserID)) sb.AppendLine($"user=\"{csb.UserID}\"");
            if (!string.IsNullOrEmpty(csb.Password)) sb.AppendLine($"password=\"{csb.Password}\"");
            if (!string.IsNullOrEmpty(csb.Server)) sb.AppendLine($"host=\"{csb.Server}\"");
            if (csb.Port > 0) sb.AppendLine($"port={csb.Port}");
            System.IO.File.WriteAllText(tmp, sb.ToString());
            return tmp;
        }

        [HttpGet]
        public async Task<IActionResult> Download(bool schemaOnly = false)
        {
            var cs = _config.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(cs)) return BadRequest("Connection string not configured");

            var csb = new MySqlConnectionStringBuilder(cs);
            var toolConfigured = _config["BackupTools:MySqlDumpPath"] ?? "mysqldump";
            var tool = ResolveToolPath(toolConfigured) ?? ResolveToolPath("mariadb-dump");
            if (tool is null)
            {
                return Problem(detail: $"No se encontró mysqldump/mariadb-dump. Configure 'BackupTools:MySqlDumpPath' con la ruta completa o agregue la herramienta al PATH. Valor actual: '{toolConfigured}'.", statusCode: 500, title: "Herramienta de dump no disponible");
            }

            var defaultsFile = CreateDefaultsFile(csb);
            try
            {
                var extra = schemaOnly ? "--no-data --add-drop-table" : string.Empty;
                var args = $"--defaults-extra-file=\"{defaultsFile}\" --routines --events --single-transaction --quick {extra} --databases {csb.Database}";
                var psi = new ProcessStartInfo(tool, args)
                {
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using var proc = new Process { StartInfo = psi };
                proc.Start();
                var output = await proc.StandardOutput.ReadToEndAsync();
                var error = await proc.StandardError.ReadToEndAsync();
                await proc.WaitForExitAsync();

                if (proc.ExitCode != 0)
                {
                    return Problem($"mysqldump error: {error}");
                }

                var suffix = schemaOnly ? "schema" : "full";
                var file = $"backup_{suffix}_{DateTime.UtcNow:yyyyMMdd_HHmmss}.sql";
                return File(System.Text.Encoding.UTF8.GetBytes(output), "application/sql", file);
            }
            finally
            {
                try { System.IO.File.Delete(defaultsFile); } catch { }
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Restore(IFormFile file, string confirm)
        {
            if (file == null || file.Length == 0) { ModelState.AddModelError(string.Empty, "Seleccione un archivo .sql"); return View("Index"); }
            if (!file.FileName.EndsWith(".sql", StringComparison.OrdinalIgnoreCase)) { ModelState.AddModelError(string.Empty, "El archivo debe ser .sql"); return View("Index"); }
            if (!string.Equals(confirm, "RESTAURAR", StringComparison.Ordinal)) { ModelState.AddModelError(string.Empty, "Debe escribir RESTAURAR para confirmar."); return View("Index"); }

            var cs = _config.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(cs)) { ModelState.AddModelError(string.Empty, "Connection string no configurada"); return View("Index"); }
            var csb = new MySqlConnectionStringBuilder(cs);

            var toolConfigured = _config["BackupTools:MySqlClientPath"] ?? "mysql";
            var tool = ResolveToolPath(toolConfigured) ?? ResolveToolPath("mariadb");
            if (tool is null)
            {
                TempData["StatusMessage"] = $"No se encontró mysql/mariadb. Configure 'BackupTools:MySqlClientPath' con la ruta completa o agregue la herramienta al PATH. Valor actual: '{toolConfigured}'.";

                return RedirectToAction(nameof(Index));
            }

            string sql;
            using (var sr = new StreamReader(file.OpenReadStream()))
            {
                sql = await sr.ReadToEndAsync();
            }

            var defaultsFile = CreateDefaultsFile(csb);
            try
            {
                var args = $"--defaults-extra-file=\"{defaultsFile}\" {csb.Database}";
                var psi = new ProcessStartInfo(tool, args)
                {
                    RedirectStandardInput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using var proc = new Process { StartInfo = psi };
                proc.Start();
                await proc.StandardInput.WriteAsync(sql);
                proc.StandardInput.Close();
                var error = await proc.StandardError.ReadToEndAsync();
                await proc.WaitForExitAsync();

                if (proc.ExitCode != 0)
                {
                    TempData["StatusMessage"] = $"Error al restaurar: {error}";
                }
                else
                {
                    TempData["StatusMessage"] = "Restauración completada";
                }
            }
            finally
            {
                try { System.IO.File.Delete(defaultsFile); } catch { }
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
