using Aldebaran.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace Aldebaran.DataAccess.Infraestructure.Repository.SystemParameters
{
    public class SystemParameterRepository : RepositoryBase<AldebaranDbContext>, ISystemParameterRepository
    {
        public SystemParameterRepository(IServiceProvider serviceProvider) : base(serviceProvider)
        {
        }

        public async Task<SystemParameter?> FindAsync(string parameterKey, CancellationToken ct = default)
        {
            return await ExecuteQueryAsync(async dbContext =>
                await dbContext.SystemParameters.AsNoTracking().FirstOrDefaultAsync(p => p.ParameterKey == parameterKey, ct), ct);
        }

        public async Task UpdateValueAsync(string parameterKey, string parameterValue, CancellationToken ct = default)
        {
            await ExecuteCommandAsync(async dbContext =>
            {
                var entity = await dbContext.SystemParameters.FirstOrDefaultAsync(p => p.ParameterKey == parameterKey, ct)
                             ?? throw new KeyNotFoundException($"El parámetro {parameterKey} no existe.");
                entity.ParameterValue = parameterValue;
                entity.UpdateDate = DateTime.Now;
                await dbContext.SaveChangesAsync(ct);
            }, ct);
        }
    }
}
