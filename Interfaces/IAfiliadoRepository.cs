// CONTRATO del repositorio de Afiliados.
// Un repositorio es la capa que accede directamente a la base de datos.
// Esta interfaz define QUÉ operaciones de BD puede ejecutar AfiliadoRepository.
// Implementado por: AfiliadoRepository (carpeta Repositories/).
// Registrado en Program.cs con: AddScoped<IAfiliadoRepository, AfiliadoRepository>()
using SSI.API.Models;

namespace SSI.API.Interfaces
{
    public interface IAfiliadoRepository
    {
        // Obtiene una página de afiliados con filtros opcionales.
        // Devuelve tupla: lista de items + total de registros (para calcular páginas en el frontend).
        Task<(List<Afiliado> Items, int TotalRegistros)>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                bool incluirInactivos);

        // Busca un afiliado por su clave primaria. Devuelve null si no existe.
        Task<Afiliado?> ObtenerPorIdAsync(int id);

        // Verifica si ya existe otro afiliado con ese número (para evitar duplicados al crear/editar).
        // excluirId: al editar, se ignora el propio registro para que no colisione consigo mismo.
        Task<bool> ExisteNumeroAfiliadoAsync(
            string numeroAfiliado,
            int? excluirId = null);

        // Inserta un nuevo afiliado en la BD y devuelve la entidad con el Id asignado por la BD.
        Task<Afiliado> CrearAsync(Afiliado afiliado);

        // Actualiza los campos de un afiliado existente. No devuelve datos (solo persiste cambios).
        Task ActualizarAsync(Afiliado afiliado);

        // Realiza una BAJA LÓGICA: marca EsActivo=false y registra FechaBaja.
        // No se elimina el registro para preservar el historial de autorizaciones vinculadas.
        Task BajaLogicaAsync(Afiliado afiliado);
    }
}