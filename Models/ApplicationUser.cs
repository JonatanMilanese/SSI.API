using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SSI.API.Models
{
    // ApplicationUser hereda de IdentityUser:
    // IdentityUser ya trae:
    //  - Id
    //  - UserName
    //  - NormalizedUserName
    //  - Email
    //  - PasswordHash
    //  - PhoneNumber
    //  - etc.
    // Agregamos campos adicionales para el TP:
    //  - Nombre, Apellido (obligatorios)
    //  - IdAfiliado / IdPrestador (opcionales, para vincular al negocio)
    public class ApplicationUser : IdentityUser
    {
        // Nombre real de la persona (no el username)
        [Required]
        [StringLength(50)]
        public string Nombre { get; set; } =
            string.Empty;


        // Apellido de la persona
        [Required]
        [StringLength(50)]
        public string Apellido { get; set; } =
            string.Empty;


        // Vinculación opcional con Afiliado de negocio
        public int? IdAfiliado { get; set; }

        [ForeignKey(nameof(IdAfiliado))]
        public Afiliado? Afiliado { get; set; }

        // Vinculación opcional con Prestador de negocio
        public int? IdPrestador { get; set; }

        [ForeignKey(nameof(IdPrestador))]
        public Prestador? Prestador { get; set; }
        
        // Baja lógica del usuario.
        // Un usuario inactivo permanece en Identity,
        // conserva su historial y no puede iniciar sesión.
        public bool EsActivo { get; set; } = true;

         // Se utiliza UTC porque corresponde a un dato
         // técnico del sistema.
        public DateTime FechaAlta { get; set; } =
            DateTime.UtcNow;

        public DateTime? FechaBaja { get; set; }

    }
}
