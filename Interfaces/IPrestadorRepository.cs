// CONTRATO del repositorio de Prestadores.
// Un Prestador es el profesional de salud (médico, odontólogo, etc.) que realiza las prestaciones.
// Tiene CUIT, matrícula y especialidad principal. Puede vincularse a múltiples instituciones y prestaciones.
// Los usuarios con rol "Prestador" tienen su cuenta vinculada a un IdPrestador.
// Implementado por: PrestadorRepository (carpeta Repositories/).
// Registrado en Program.cs con: AddScoped<IPrestadorRepository, PrestadorRepository>()
using SSI.API.Models;

namespace SSI.API.Interfaces
{
    public interface IPrestadorRepository
    {
        // Lista prestadores paginados con búsqueda por nombre, código o CUIT.
        Task<(List<Prestador> Items, int TotalRegistros)>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                bool incluirInactivos);

        // Busca un prestador por su clave primaria. Devuelve null si no existe.
        Task<Prestador?> ObtenerPorIdAsync(int id);

        // Verifica que el código del prestador no esté duplicado.
        // excluirId: al editar, ignora el propio registro.
        Task<bool> ExisteCodigoAsync(
            string codigo,
            int? excluirId = null);

        // Inserta un nuevo prestador en la BD y devuelve la entidad con su Id generado.
        Task<Prestador> CrearAsync(Prestador prestador);

        // Persiste los cambios de un prestador existente (nombre, contacto, especialidad, etc).
        Task ActualizarAsync(Prestador prestador);

        // Baja lógica: desactiva el prestador sin eliminarlo (conserva el historial de autorizaciones).
        Task BajaLogicaAsync(Prestador prestador);
    }
}