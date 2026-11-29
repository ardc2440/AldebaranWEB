using Aldebaran.Application.Services.Models.Proformas;

namespace Aldebaran.Application.Services.Proformas
{
    public interface IProformaSettingsService
    {
        Task<ProformaSettings> GetAsync(CancellationToken ct = default);
        Task UpdateAsync(ProformaSettings settings, CancellationToken ct = default);
    }
}
