// ============================================================
//  Afiliado.cs
//  Entidad que representa a una persona afiliada al sistema
//  de salud de la obra social MEDTEC.
//
//  Estructura:
//  - Datos de identificación: número de afiliado, documento
//  - Datos personales: nombre, apellido, fecha de nacimiento, sexo
//  - Datos de alta/baja lógica: fechas y flag EsActivo
//  - Relación N a N con Plan a través de AfiliadoPlan
//
//  Notas de diseño:
//  - NumeroAfiliado es el identificador externo (ej: "0001-01"),
//    único en la tabla (índice configurado en SsiContext).
//  - EsActivo permite dar de baja lógica sin eliminar el registro,
//    preservando el historial de autorizaciones.
//  - [ValidateNever] en PlanesAfiliado evita que el model binder
//    intente validar la colección de navegación en los formularios.
// ============================================================

using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace SSI.API.Models
{
    // Representa a una persona afiliada al sistema de salud
    public class Afiliado
    {
        // Clave primaria autonumérica (la genera SQL Server)
        [Key]
        public int IdAfiliado { get; set; }

        // Número de afiliado: identificador externo único (ej: "0001-01")
        // El índice único se configura en SsiContext.OnModelCreating
        [Required]
        [StringLength(30)]
        [Display(Name = "Número de Afiliado")]
        public string NumeroAfiliado { get; set; }

        // Tipo de documento de identidad (DNI, LC, LE, etc.)
        [Required]
        [StringLength(10)]
        [Display(Name = "Tipo de Documento")]
        public string TipoDocumento { get; set; }

        // Número de documento (único junto con TipoDocumento)
        [Required]
        [StringLength(20)]
        [Display(Name = "Nro. Documento")]
        public string NroDocumento { get; set; }

        // Apellido del afiliado (obligatorio)
        [Required]
        [StringLength(50)]
        [Display(Name = "Apellido")]
        public string Apellido { get; set; }

        // Nombre del afiliado (obligatorio)
        [Required]
        [StringLength(50)]
        [Display(Name = "Nombre")]
        public string Nombre { get; set; }

        // Fecha de nacimiento (opcional, pero recomendable para validaciones)
        [Display(Name = "Fecha de Nacimiento")]
        [DataType(DataType.Date)]
        public DateTime? FechaNacimiento { get; set; }

        // Sexo: "M" o "F" (se muestra como selector en la vista)
        [StringLength(10)]
        [Display(Name = "Sexo")]
        public string Sexo { get; set; }

        // Localidad de residencia del afiliado (opcional)
        [StringLength(100)]
        [Display(Name = "Localidad")]
        public string? Localidad { get; set; }

        // Fecha en que el afiliado fue dado de alta en el sistema
        // Por defecto toma la fecha actual al crear el registro
        [Display(Name = "Fecha de Alta")]
        [DataType(DataType.Date)]
        public DateTime FechaAlta { get; set; } = DateTime.Now;

        // Fecha de baja lógica (null si el afiliado sigue activo)
        [Display(Name = "Fecha de Baja")]
        [DataType(DataType.Date)]
        public DateTime? FechaBaja { get; set; }

        // Flag de alta/baja lógica del afiliado.
        // false = dado de baja, true = activo en el sistema.
        // Usamos baja lógica para preservar el historial de autorizaciones.
        [Display(Name = "Activo")]
        public bool EsActivo { get; set; } = true;

        // Colección de planes asignados al afiliado (relación N a N con Plan).
        // [ValidateNever] evita que el model binder intente validar esta
        // colección de navegación cuando se procesa el formulario de Create/Edit.
        [ValidateNever]
        public ICollection<AfiliadoPlan>? PlanesAfiliado { get; set; } = new List<AfiliadoPlan>();
    }
}
