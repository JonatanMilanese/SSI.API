// ============================================================
//  Plan.cs
//  Representa un plan de cobertura de salud de la obra social.
//  Define cuánto cubre la OS y cuánto paga el afiliado (coseguro).
//
//  Ejemplos reales:
//   - Plan 100%: la OS cubre el 100%, coseguro afiliado = 0%
//   - Plan 80/20: la OS cubre el 80%, afiliado paga 20%
//
//  Esta entidad tiene relación N a N con Afiliado
//  (un afiliado puede tener varios planes, un plan puede tener
//  muchos afiliados). La tabla intermedia es AfiliadoPlan.
// ============================================================

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SSI.API.Models
{
    public class Plan
    {
        // Clave primaria (autonumérica)
        [Key]
        public int IdPlan { get; set; }

        // Código interno del plan (ej: "PLN100", "PLN8020")
        // Debe ser único → configurado con HasIndex().IsUnique() en SsiContext
        [Required]
        [StringLength(20)]
        [Display(Name = "Código")]
        public string Codigo { get; set; } = string.Empty;

        // Nombre visible para el usuario (ej: "Plan Básico", "Plan Premium")
        [Required]
        [StringLength(100)]
        [Display(Name = "Nombre")]
        public string Nombre { get; set; } = string.Empty;

        // Descripción del plan (obligatoria para que el operador sepa qué cubre)
        [Required]
        [StringLength(250)]
        [Display(Name = "Descripción")]
        public string Descripcion { get; set; } = string.Empty;

        // Baja lógica: si EsActivo = false, no aparece en los dropdowns
        // pero mantenemos el historial de autorizaciones vinculadas
        [Display(Name = "Activo")]
        public bool EsActivo { get; set; } = true;

        // Vigencia opcional del plan (puede tener fecha de inicio y fin)
        [DataType(DataType.Date)]
        [Display(Name = "Vigencia desde")]
        public DateTime? FechaVigenciaDesde { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Vigencia hasta")]
        public DateTime? FechaVigenciaHasta { get; set; }

        // Porcentaje que paga el afiliado en cada prestación cubierta.
        // Ejemplo: 20 → el afiliado paga el 20%, la OS paga el 80%.
        // [Range(0, 100)] valida que el valor esté entre 0 y 100 (no puede ser -5 ni 150)
        [Display(Name = "% coseguro afiliado")]
        [Range(0, 100)]
        public int PorcentajeCoseguroAfiliado { get; set; } = 0;

        // Navegación N a N hacia Afiliado (a través de AfiliadoPlan)
        // Lo usa EF Core si se hace Include(p => p.AfiliadosPlanes)
        public ICollection<AfiliadoPlan>? AfiliadosPlanes { get; set; }
    }
}
