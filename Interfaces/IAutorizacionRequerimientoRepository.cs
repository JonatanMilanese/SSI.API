// CONTRATO del repositorio de Requerimientos de Autorización.
// Un requerimiento es una solicitud de información adicional que el auditor hace al prestador
// cuando la autorización no puede aprobarse automáticamente (estado "Requerido").
// El prestador responde con información clínica y un diagnóstico CIE-10.
// Implementado por: AutorizacionRequerimientoRepository (carpeta Repositories/).
// Registrado en Program.cs con: AddScoped<IAutorizacionRequerimientoRepository, AutorizacionRequerimientoRepository>()
using SSI.API.Models;

namespace SSI.API.Interfaces
{
    public interface
        IAutorizacionRequerimientoRepository
    {
        // Obtiene todos los requerimientos asociados a una autorización específica.
        // Una autorización puede tener múltiples requerimientos (va y viene entre auditor y prestador).
        Task<List<AutorizacionRequerimiento>>
            ObtenerPorAutorizacionAsync(
                int idAutorizacion);

        // Obtiene un requerimiento puntual por su Id. Devuelve null si no existe.
        Task<AutorizacionRequerimiento?>
            ObtenerPorIdAsync(int id);

        // Obtiene la autorización madre del requerimiento (para validar estados y permisos).
        Task<Autorizacion?>
            ObtenerAutorizacionAsync(
                int idAutorizacion);

        // Obtiene el usuario que realiza la operación (auditor o prestador que responde).
        Task<ApplicationUser?>
            ObtenerUsuarioAsync(
                string idUsuario);

        // Verifica que el código CIE-10 (diagnóstico) que acompaña la respuesta sea válido y activo.
        Task<Cie10?> ObtenerCie10ActivoAsync(
            int idCie10);

        // Crea el requerimiento y actualiza el estado de la autorización a "Requerido" en una transacción.
        // Ambas operaciones se ejecutan juntas (atomicidad) para mantener consistencia.
        Task<AutorizacionRequerimiento>
            CrearRequerimientoYActualizarAutorizacionAsync(
                AutorizacionRequerimiento requerimiento,
                Autorizacion autorizacion);

        // Guarda la respuesta del prestador y actualiza el estado de la autorización (ej: vuelve a "Pendiente").
        // También en transacción para garantizar consistencia entre requerimiento y autorización.
        Task<AutorizacionRequerimiento>
            ResponderRequerimientoYActualizarAutorizacionAsync(
                AutorizacionRequerimiento requerimiento,
                Autorizacion autorizacion);
    }
}
