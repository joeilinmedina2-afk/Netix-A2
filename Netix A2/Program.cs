
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Netix.Data;
using Netix.Services;
using System;
using System.IO;

namespace Netix
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // 1. SERVICIOS MVC
            builder.Services.AddControllersWithViews();

            // 2. CONEXIÓN CON SQL SERVER
            builder.Services.AddDbContext<NetixDbContext>(options =>
                options.UseSqlServer(
                    builder.Configuration.GetConnectionString(
                        "NetixConnection")));

            // 3. SERVICIO DE MIKROTIK
            builder.Services.AddScoped<MikroTikApiService>();

            // 4. FACTURACIÓN AUTOMÁTICA
            builder.Services.AddScoped<FacturacionService>();
            builder.Services.AddHostedService<FacturacionAutomaticaService>();

            // 5. AUTENTICACIÓN Y VALIDACIÓN DE SESIONES
            builder.Services
                .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
                .AddCookie(options =>
                {
                    options.LoginPath = "/Cuenta/Ingresar";
                    options.AccessDeniedPath = "/Cuenta/AccesoDenegado";
                    options.Cookie.Name = "Netix.Auth";
                    options.Cookie.HttpOnly = true;
                    options.Cookie.SecurePolicy = Microsoft.AspNetCore.Http.CookieSecurePolicy.Always;
                    options.Cookie.SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Lax;
                    options.ExpireTimeSpan = TimeSpan.FromHours(8);
                    options.SlidingExpiration = true;

                    options.Events.OnValidatePrincipal = async contexto =>
                    {
                        var principal = contexto.Principal;

                        var db = contexto.HttpContext.RequestServices
                            .GetRequiredService<NetixDbContext>();

                        var idValido = int.TryParse(
                            principal?.FindFirstValue(
                                ClaimTypes.NameIdentifier),
                            out var id);

                        var usuario = idValido
                            ? await db.UsuariosSistema.AsNoTracking()
                                .FirstOrDefaultAsync(u => u.Id == id)
                            : null;

                        if (usuario == null || !usuario.Activo ||
                            principal?.Identity?.Name != usuario.NombreUsuario ||
                            principal?.FindFirstValue(ClaimTypes.Role) != usuario.Rol ||
                            principal?.FindFirstValue("Netix.VersionSesion") !=
                            Convert.ToHexString(
                                SHA256.HashData(
                                    Encoding.UTF8.GetBytes(
                                        usuario.PasswordHash))))
                        {
                            contexto.RejectPrincipal();

                            await contexto.HttpContext.SignOutAsync(
                                CookieAuthenticationDefaults.AuthenticationScheme);
                        }
                    };
                });

            // 6. PERMISOS DE USUARIOS
            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy("AdministradorPrincipal", policy => policy
                    .RequireRole("Administrador")
                    .RequireClaim(ClaimTypes.Name, "Admin"));

                options.FallbackPolicy =
                    new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
                        .RequireAuthenticatedUser()
                        .Build();
            });

            // 7. PROTECCIÓN DE CLAVES
            var carpetaClaves = Path.Combine(
                builder.Environment.ContentRootPath,
                "DataProtectionKeys");

            Directory.CreateDirectory(carpetaClaves);

            var proteccionDatos = builder.Services
                .AddDataProtection()
                .SetApplicationName("Netix")
                .PersistKeysToFileSystem(
                    new DirectoryInfo(carpetaClaves));

            if (OperatingSystem.IsWindows())
            {
                proteccionDatos.ProtectKeysWithDpapi(
                    protectToLocalMachine: false);
            }
            else
            {
                throw new PlatformNotSupportedException(
                    "Netix requiere Windows para proteger " +
                    "sus claves mediante DPAPI.");
            }

            var app = builder.Build();

            // 8. CONFIGURACIÓN DE LA APLICACIÓN
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();

            app.UseRouting();
            app.UseAuthentication();
            app.UseAuthorization();

            // 9. RUTAS DE NETIX
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Inicio}/{action=Index}/{id?}");

            app.Run();
        }
    }
}
