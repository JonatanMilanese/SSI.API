using System.ComponentModel.DataAnnotations;

namespace SSI.API.Models
{
    // ─────────────────────────────────────────────────────────────────────────
    // MODELO: Cie10
    // Representa un diagnóstico médico según la Clasificación Internacional
    // de Enfermedades, décima revisión (CIE-10 / ICD-10), publicada por la
    // Organización Mundial de la Salud (OMS).
    //
    // El sistema usa esta tabla en el flujo de ampliación de historia clínica:
    // cuando un Auditor solicita más información sobre una autorización, el
    // Prestador (médico) debe responder incluyendo el diagnóstico del paciente
    // seleccionando un código CIE-10. Este dato queda registrado en
    // AutorizacionRequerimiento.IdCie10, lo que permite al auditor evaluar
    // si la prestación solicitada es clínicamente apropiada para ese diagnóstico.
    // ─────────────────────────────────────────────────────────────────────────
    public class Cie10
    {
        // Clave primaria autogenerada por la base de datos.
        [Key]
        public int IdCie10 { get; set; }

        // Código alfanumérico oficial de la CIE-10.
        // Formato: una letra seguida de dos dígitos y, opcionalmente, un
        // punto y un dígito adicional. Ejemplos:
        //   · H10  → Conjuntivitis
        //   · Z00  → Examen general de persona sana
        //   · J06.9 → Infección aguda de vías respiratorias superiores, no especificada
        //   · I10  → Hipertensión esencial (primaria)
        // El campo es Required porque sin código no hay diagnóstico válido.
        [Required]
        [StringLength(10)]
        [Display(Name = "Código CIE10")]
        public string Codigo { get; set; } = string.Empty;

        // Nombre completo y oficial de la enfermedad o condición clínica
        // que corresponde al código (p. ej., "Conjuntivitis aguda").
        // Se muestra al usuario en los formularios de búsqueda y respuesta.
        [Required]
        [StringLength(250)]
        [Display(Name = "Descripción")]
        public string Descripcion { get; set; } = string.Empty;

        // Capítulo o grupo temático al que pertenece el código dentro de la
        // clasificación CIE-10. La CIE-10 organiza los diagnósticos en 22
        // capítulos (p. ej., Capítulo VII → Enfermedades del ojo,
        // Capítulo X → Enfermedades del sistema respiratorio).
        // Es nullable porque puede omitirse en cargas masivas o importaciones.
        [StringLength(100)]
        [Display(Name = "Capítulo / Grupo")]
        public string? Capitulo { get; set; }

        // ── BAJA LÓGICA ───────────────────────────────────────────────────
        // Marca lógica de alta/baja del cie10
        // Permite desactivar un código CIE-10 obsoleto o reemplazado por una
        // versión más específica sin eliminar los registros históricos que ya
        // lo referenciaron. EsActivo = false oculta el código en los
        // selectores del sistema pero mantiene la integridad referencial.
        public bool EsActivo { get; set; } = true;
    }
}
