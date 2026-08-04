using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SSI.API.Models;

namespace SSI.API.Data
{
    public static class DataSeeder
    {
        public static async Task SeedAsync(
            IServiceProvider services)
        {
            using var scope =
                services.CreateScope();

            var context =
                scope.ServiceProvider
                    .GetRequiredService<SsiContext>();

            var userManager =
                scope.ServiceProvider
                    .GetRequiredService<
                        UserManager<ApplicationUser>>();

            var roleManager =
                scope.ServiceProvider
                    .GetRequiredService<
                        RoleManager<IdentityRole>>();

            // ========================================================
            // 1. Verificar roles
            // ========================================================

            string[] roles =
            {
                "Administrador",
                "Empleado",
                "Auditor",
                "Afiliado",
                "Prestador"
            };

            foreach (var roleName in roles)
            {
                if (!await roleManager
                        .RoleExistsAsync(roleName))
                {
                    var resultadoRol =
                        await roleManager.CreateAsync(
                            new IdentityRole(roleName));

                    if (!resultadoRol.Succeeded)
                    {
                        var errores =
                            string.Join(
                                " | ",
                                resultadoRol.Errors
                                    .Select(
                                        e => e.Description));

                        throw new InvalidOperationException(
                            $"No se pudo crear el rol " +
                            $"{roleName}: {errores}");
                    }
                }
            }

            // ========================================================
            // 2. Verificar afiliado de prueba
            // ========================================================

            var afiliado =
                await context.Afiliados
                    .FirstOrDefaultAsync(
                        a => a.IdAfiliado == 1);

            if (afiliado is null)
            {
                afiliado = new Afiliado
                {
                    NumeroAfiliado =
                        "0001-01",

                    TipoDocumento =
                        "DNI",

                    NroDocumento =
                        "26731244",

                    Apellido =
                        "Milanese",

                    Nombre =
                        "Jonatan",

                    FechaNacimiento =
                        new DateTime(1986, 1, 1),

                    Sexo =
                        "M",

                    Localidad =
                        "Toay",

                    FechaAlta =
                        DateTime.Today,

                    EsActivo =
                        true
                };

                context.Afiliados.Add(afiliado);

                await context.SaveChangesAsync();
            }

            // ========================================================
            // 3. Crear prestador de prueba
            // ========================================================

            var prestador =
                await context.Prestadores
                    .FirstOrDefaultAsync(
                        p => p.Codigo == "PRE001");

            if (prestador is null)
            {
                prestador = new Prestador
                {
                    Codigo =
                        "PRE001",

                    Nombre =
                        "Prestador de Prueba",

                    Cuit =
                        "20-12345678-9",

                    Matricula =
                        "MP-1001",

                    EspecialidadPrincipal =
                        "Clínica Médica",

                    Email =
                        "prestador@ssi.com",

                    Telefono =
                        "2954-000001",

                    Domicilio =
                        "Domicilio de prueba",

                    Localidad =
                        "Santa Rosa",

                    EsActivo =
                        true,

                    FechaAlta =
                        DateTime.Today
                };

                context.Prestadores.Add(prestador);

                await context.SaveChangesAsync();
            }

            // ========================================================
            // 4. Crear o actualizar usuarios iniciales
            // ========================================================

            await CrearUsuarioAsync(
                userManager,
                userName: "admin",
                email: "admin@ssi.com",
                password: "***",
                nombre: "Administrador",
                apellido: "SSI",
                role: "Administrador");

            await CrearUsuarioAsync(
                userManager,
                userName: "auditor",
                email: "auditor@ssi.com",
                password: "***",
                nombre: "Auditor",
                apellido: "Médico",
                role: "Auditor");

            await CrearUsuarioAsync(
                userManager,
                userName: "empleado",
                email: "empleado@ssi.com",
                password: "***",
                nombre: "Empleado",
                apellido: "Operativo",
                role: "Empleado");

            await CrearUsuarioAsync(
                userManager,
                userName: "afiliado",
                email: "afiliado@ssi.com",
                password: "***",
                nombre: afiliado.Nombre,
                apellido: afiliado.Apellido,
                role: "Afiliado",
                idAfiliado: afiliado.IdAfiliado);

            await CrearUsuarioAsync(
                userManager,
                userName: "prestador",
                email: "prestador@ssi.com",
                password: "***",
                nombre: "Prestador",
                apellido: "de Prueba",
                role: "Prestador",
                idPrestador: prestador.IdPrestador);
        }

        private static async Task CrearUsuarioAsync(
            UserManager<ApplicationUser> userManager,
            string userName,
            string email,
            string password,
            string nombre,
            string apellido,
            string role,
            int? idAfiliado = null,
            int? idPrestador = null)
        {
            var user =
                await userManager.FindByNameAsync(
                    userName);

            if (user is null)
            {
                user = new ApplicationUser
                {
                    UserName =
                        userName,

                    Email =
                        email,

                    EmailConfirmed =
                        true,

                    Nombre =
                        nombre,

                    Apellido =
                        apellido,

                    IdAfiliado =
                        idAfiliado,

                    IdPrestador =
                        idPrestador,

                    EsActivo =
                        true,

                    FechaAlta =
                        DateTime.UtcNow,

                    FechaBaja =
                        null
                };

                var resultadoUsuario =
                    await userManager.CreateAsync(
                        user,
                        password);

                if (!resultadoUsuario.Succeeded)
                {
                    var errores =
                        string.Join(
                            " | ",
                            resultadoUsuario.Errors
                                .Select(
                                    e => e.Description));

                    throw new InvalidOperationException(
                        $"No se pudo crear el usuario " +
                        $"{userName}: {errores}");
                }
            }
            else
            {
                 // Corrige usuarios seed que ya existían
                 // antes de agregar EsActivo y FechaAlta
                var usuarioModificado = false;

                if (!user.EsActivo)
                {
                    user.EsActivo = true;

                    usuarioModificado = true;
                }

                if (user.FechaAlta == default)
                {
                    user.FechaAlta =
                        DateTime.UtcNow;

                    usuarioModificado = true;
                }

                if (user.FechaBaja.HasValue)
                {
                    user.FechaBaja = null;

                    usuarioModificado = true;
                }

                if (string.IsNullOrWhiteSpace(
                        user.Email))
                {
                    user.Email = email;

                    usuarioModificado = true;
                }

                if (!user.EmailConfirmed)
                {
                    user.EmailConfirmed = true;

                    usuarioModificado = true;
                }

                if (string.IsNullOrWhiteSpace(
                        user.Nombre))
                {
                    user.Nombre = nombre;

                    usuarioModificado = true;
                }

                if (string.IsNullOrWhiteSpace(
                        user.Apellido))
                {
                    user.Apellido = apellido;

                    usuarioModificado = true;
                }

                if (user.IdAfiliado != idAfiliado)
                {
                    user.IdAfiliado = idAfiliado;

                    usuarioModificado = true;
                }

                if (user.IdPrestador != idPrestador)
                {
                    user.IdPrestador = idPrestador;

                    usuarioModificado = true;
                }

                if (usuarioModificado)
                {
                    var resultadoActualizacion =
                        await userManager.UpdateAsync(
                            user);

                    if (!resultadoActualizacion
                            .Succeeded)
                    {
                        var errores =
                            string.Join(
                                " | ",
                                resultadoActualizacion
                                    .Errors
                                    .Select(
                                        e =>
                                            e.Description));

                        throw new InvalidOperationException(
                            $"No se pudo actualizar el " +
                            $"usuario {userName}: " +
                            $"{errores}");
                    }
                }
            }

            if (!await userManager
                    .IsInRoleAsync(user, role))
            {
                var resultadoRol =
                    await userManager.AddToRoleAsync(
                        user,
                        role);

                if (!resultadoRol.Succeeded)
                {
                    var errores =
                        string.Join(
                            " | ",
                            resultadoRol.Errors
                                .Select(
                                    e => e.Description));

                    throw new InvalidOperationException(
                        $"No se pudo asignar el rol " +
                        $"{role} al usuario " +
                        $"{userName}: {errores}");
                }
            }
        }
    }
}