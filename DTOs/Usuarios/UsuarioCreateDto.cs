// DTO de CREACIÓN de un Usuario del sistema.
// Se usa como body del request POST /api/usuarios (endpoint exclusivo de Administrador).
// Corresponde al método CrearAsync en IUsuarioService.
// Integra ASP.NET Core Identity: UserName, Email y Password son campos de IdentityUser.
// Nombre, Apellido, IdAfiliado e IdPrestador son campos extendidos en ApplicationUser.
// Flujo de creación:
//   1. Se valida el DTO (anotaciones + [Compare] para contraseñas).
//   2. Se crea el ApplicationUser con Identity (hashea la password automáticamente).
//   3. Se asigna el Rol con Identity.AddToRoleAsync.
//   4. Si el rol es "Afiliado" o "Prestador", se vincula el IdAfiliado o IdPrestador al usuario.
// El email se marca como confirmado por defecto (EmailConfirmado=true) dado que es el admin quien crea el usuario.
using System.ComponentModel.DataAnnotations;

namespace SSI.API.DTOs.Usuarios
{
    public class UsuarioCreateDto
    {
        // Nombre de usuario para el login. Único en el sistema. Entre 3 y 50 caracteres.
        // Almacenado en la columna UserName de la tabla AspNetUsers (tabla de Identity).
        [Required(
            ErrorMessage =
                "El nombre de usuario es obligatorio.")]
        [StringLength(
            50,
            MinimumLength = 3,
            ErrorMessage =
                "El nombre de usuario debe tener entre 3 y 50 caracteres.")]
        public string UserName { get; set; } =
            string.Empty;

        // Correo electrónico del usuario. Único en el sistema. Campo de Identity (AspNetUsers.Email).
        // También se puede usar para hacer login (el sistema acepta username O email).
        [Required(
            ErrorMessage =
                "El correo electrónico es obligatorio.")]
        [EmailAddress(
            ErrorMessage =
                "El correo electrónico no es válido.")]
        [StringLength(
            256,
            ErrorMessage =
                "El correo no puede superar los 256 caracteres.")]
        public string Email { get; set; } =
            string.Empty;

        // Teléfono de contacto. Opcional. Campo de Identity (AspNetUsers.PhoneNumber).
        [StringLength(
            30,
            ErrorMessage =
                "El teléfono no puede superar los 30 caracteres.")]
        public string? PhoneNumber { get; set; }

        // Nombre de pila del usuario. Campo extendido en ApplicationUser (no es de Identity base).
        [Required(
            ErrorMessage =
                "El nombre es obligatorio.")]
        [StringLength(
           50,
            ErrorMessage =
                "El nombre no puede superar los 50 caracteres.")]
        public string Nombre { get; set; } =
            string.Empty;

        // Apellido del usuario. Campo extendido en ApplicationUser.
        [Required(
            ErrorMessage =
                "El apellido es obligatorio.")]
        [StringLength(
            50,
            ErrorMessage =
                "El apellido no puede superar los 50 caracteres.")]
        public string Apellido { get; set; } =
            string.Empty;

        // Contraseña inicial del usuario. Identity la hashea con PasswordHasher<T> antes de guardarla.
        // Nunca se almacena en texto plano. Mínimo 6 caracteres + reglas de Identity configuradas en Program.cs.
        [Required(
            ErrorMessage =
                "La contraseña es obligatoria.")]
        [StringLength(
            100,
            MinimumLength = 6,
            ErrorMessage =
                "La contraseña debe tener al menos 6 caracteres.")]
        public string Password { get; set; } =
            string.Empty;

        // Confirmación de contraseña. Debe coincidir con Password.
        // [Compare] valida en servidor que ambos campos sean idénticos antes de llamar al servicio.
        [Required(
            ErrorMessage =
                "La confirmación de contraseña es obligatoria.")]
        [Compare(
            nameof(Password),
            ErrorMessage =
                "Las contraseñas no coinciden.")]
        public string ConfirmarPassword { get; set; } =
            string.Empty;

        // Rol que se asignará al usuario al crearlo. Valores: "Administrador", "Auditor", "Prestador", "Afiliado".
        // El servicio llama a Identity.AddToRoleAsync con este valor.
        [Required(
            ErrorMessage =
                "El rol es obligatorio.")]
        public string Rol { get; set; } =
            string.Empty;

        // FK al Afiliado. Solo requerido si Rol = "Afiliado". Almacenado en ApplicationUser.IdAfiliado.
        public int? IdAfiliado { get; set; }

        // FK al Prestador. Solo requerido si Rol = "Prestador". Almacenado en ApplicationUser.IdPrestador.
        public int? IdPrestador { get; set; }

        // Indica si el email del usuario se considera ya confirmado. Por defecto true
        // porque es el Administrador quien crea la cuenta (no requiere confirmación por correo).
        public bool EmailConfirmado { get; set; } =
            true;

        // Indica si el usuario está activo al crearlo. Por defecto true.
        // Un usuario inactivo no puede loguearse aunque tenga credenciales válidas.
        public bool EsActivo { get; set; } =
            true;
    }
}
