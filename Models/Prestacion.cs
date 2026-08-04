// ============================================================
//  Prestacion.cs
//  Entidad que representa una prestación médica del nomenclador
//  de la obra social MEDTEC.
//
//  Estructura:
//  - Codigo: identificador externo único (ej: "030102")
//  - Descripcion: nombre completo de la prestación
//  - Tipo: categoría (Ambulatoria, Internación, Diagnóstica, etc.)
//  - TopeAnual: cantidad máxima de veces que se puede autorizar por año.
//               0 = siempre requiere revisión manual del auditor.
//  - ImporteBase: valor de referencia de la prestación en pesos.
//               Si EsPorPresupuesto = true, el importe real se define
//               en cada autorización individual.
//  - EsPorPresupuesto: si true, la autorización siempre requiere
//               que el prestador informe un presupuesto previo.
//  - EsActivo: flag de baja lógica (false = no disponible para nuevas
//               autorizaciones, pero se preserva el historial).
//
//  Notas de diseño:
//  - El índice único sobre Codigo se configura en SsiContext.
//  - La columna decimal de ImporteBase usa (18,2) para soportar
//    importes grandes con 2 decimales.
//  - EsPorPresupuesto = false es el valor por defecto (la mayoría
//    de las prestaciones tienen importe fijo del nomenclador).
// ============================================================

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SSI.API.Models
{
    // Nomenclador de Prestaciones Médicas de la obra social MEDTEC.
    // Cada prestación es un procedimiento, estudio o práctica
    // que puede ser autorizada para un afiliado.
    public class Prestacion
    {
        // Clave primaria autonumérica (la genera SQL Server)
        [Key]
        public int IdPrestacion { get; set; }

        // Código único de la prestación (ej: "030102", "070150").
        // El índice único se configura en SsiContext.OnModelCreating.
        [Required]
        [StringLength(20)]
        [Display(Name = "Código")]
        public string Codigo { get; set; } =
            string.Empty;

        // Descripción completa de la prestación médica
        // (ej: "Cirugía de Córnea con Láser")
        [Required]
        [StringLength(200)]
        [Display(Name = "Descripción")]
        public string Descripcion { get; set; } =
             string.Empty;


        // Categoría de la prestación: Ambulatoria, Internación,
        // Diagnóstica, Terapéutica, Medicamento, etc.
        [Required]
        [StringLength(50)]
        [Display(Name = "Tipo")]
        public string Tipo { get; set; } = string.Empty;

        // Tope de autorizaciones anuales para esta prestación.
        // 0 = siempre requiere Auditor.
        // > 0 = permite autorización automática
        // mientras el uso anual no supere el tope.
        [Display(Name = "Tope Anual")]
        public int TopeAnual { get; set; } = 0;


        // Valor de referencia del nomenclador en pesos argentinos sin decimales.
        // Precision: 18 enteros + 0 decimales (moneda).
        // Si EsPorPresupuesto = true, este valor es orientativo;
        // el importe real se define en la autorización.
        // Los importes se almacenan en pesos enteros.
        [Column(TypeName = "decimal(18,0)")]
        [Display(Name = "Importe Base")]
        [DataType(DataType.Currency)]
        public decimal ImporteBase { get; set; }

        // Si true: la autorización de esta prestación siempre requiere
        // que el prestador informe un presupuesto detallado antes
        // de ser evaluada por el auditor.
        // Si false: se usa el ImporteBase del nomenclador directamente.
        [Display(Name = "Por presupuesto")]
        public bool EsPorPresupuesto { get; set; } =
            false;

        // Flag de baja lógica.
        // false = prestación dada de baja, no aparece en nuevas autorizaciones.
        // true = prestación activa y disponible en el sistema.
        [Display(Name = "Activo")]
        public bool EsActivo { get; set; } = true;
    }
}
