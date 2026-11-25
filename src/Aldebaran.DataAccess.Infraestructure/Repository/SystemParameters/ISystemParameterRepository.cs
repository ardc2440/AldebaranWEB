using Aldebaran.DataAccess.Entities;

namespace Aldebaran.DataAccess.Infraestructure.Repository.SystemParameters
{
    public interface ISystemParameterRepository
    {
        Task<SystemParameter?> FindAsync(string parameterKey, CancellationToken ct = default);
        Task UpdateValueAsync(string parameterKey, string parameterValue, CancellationToken ct = default);
    }
}
