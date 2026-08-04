// ============================================================
//  AfiliadoPlan.cs
//  Entidad de la tabla intermedia que implementa la relación
//  N a N entre Afiliado y Plan.
//
//  Un afiliado puede tener varios planes a lo largo del tiempo
//  (historial), y un plan puede tener muchos afiliados.
//
//  Estructura:
//  - IdAfiliado + IdPlan: las dos FKs de la relación N a N
//  - FechaAlta / FechaBaja: vigencia temporal del plan para ese afiliado
//  - EsActivo: flag de baja lógica sin eliminar el historial
//
//  Restricciones configuradas en SsiContext.OnModelCreating:
//  - Índice único sobre (IdAfiliado, IdPlan) → no puede repetirse
//    la misma combinación activa.
//  - OnDelete(Restrict) en ambas FKs → no se puede borrar un
//    Afiliado o un Plan si tiene registros en esta tabla.
// ============================================================

using System;
using System.ComponentModel.DataAnnotations;

namespace SSI.API.Models
{
    // Tabla intermedia para la relación N a N entre Afiliado y Plan.
    // Permite saber qué planes tiene cada afiliado, desde cuándo
    // y hasta cuándo (historial de cobertura).
    public class AfiliadoPlan
    {
        // Clave primaria autonumérica
        [Key]
        public int IdAfiliadoPlan { get; set; }

        // FK al afiliado (obligatoria)
        // Restrict: no se puede borrar un Afiliado si tiene planes asignados
        public int IdAfiliado { get; set; }

        // Propiedad de navegación hacia el Afiliado
        public Afiliado Afiliado { get; set; }

        // FK al plan (obligatoria)
        // Restrict: no se puede borrar un Plan si tiene afiliados asignados
        public int IdPlan { get; set; }

        // Propiedad de navegación hacia el Plan
        public Plan Plan { get; set; }

        // Fecha en la que el afiliado comienza a tener este plan.
        // Por defecto toma la fecha actual al crear el registro.
        [Display(Name = "Fecha de Alta")]
        [DataType(DataType.Date)]
        public DateTime FechaAlta { get; set; } = DateTime.Now;

        // Fecha en la que el afiliado deja de tener este plan.
        // null si el plan sigue vigente para este afiliado.
        [Display(Name = "Fecha de Baja")]
        [DataType(DataType.Date)]
        public DateTime? FechaBaja { get; set; }

        // Flag de vigencia: false = dado de baja, true = activo.
        // Permite mantener el historial sin eliminar registros.
        [Display(Name = "Activo")]
        public bool EsActivo { get; set; } = true;
    }
}
