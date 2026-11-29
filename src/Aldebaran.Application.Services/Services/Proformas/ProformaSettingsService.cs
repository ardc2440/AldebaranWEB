using Aldebaran.Application.Services.Models.Proformas;
using Aldebaran.DataAccess.Infraestructure.Repository;
using Aldebaran.DataAccess.Infraestructure.Repository.SystemParameters;

namespace Aldebaran.Application.Services.Proformas
{
    /// <summary>Consulta y modifica los parámetros de la carga de proformas guardados en SYSTEM_PARAMETERS.</summary>
    public class ProformaSettingsService : IProformaSettingsService
    {
        private readonly ISystemParameterRepository _parameterRepository;
        private readonly IWarehouseRepository _warehouseRepository;

        public ProformaSettingsService(ISystemParameterRepository parameterRepository, IWarehouseRepository warehouseRepository)
        {
            _parameterRepository = parameterRepository ?? throw new ArgumentNullException(nameof(parameterRepository));
            _warehouseRepository = warehouseRepository ?? throw new ArgumentNullException(nameof(warehouseRepository));
        }

        public async Task<ProformaSettings> GetAsync(CancellationToken ct = default)
        {
            var parameter = await _parameterRepository.FindAsync(ProformaSettingsRules.DefaultWarehouseKey, ct)
                            ?? throw new InvalidOperationException($"Falta el parámetro {ProformaSettingsRules.DefaultWarehouseKey} en SYSTEM_PARAMETERS.");
            var warehouseId = ProformaSettingsRules.ParseWarehouseId(parameter.ParameterValue)
                              ?? throw new InvalidOperationException($"El parámetro {ProformaSettingsRules.DefaultWarehouseKey} no tiene una bodega válida.");
            return new ProformaSettings { DefaultWarehouseId = warehouseId };
        }

        public async Task UpdateAsync(ProformaSettings settings, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(settings);
            if (await _warehouseRepository.FindAsync(settings.DefaultWarehouseId, ct) == null)
                throw new ArgumentException("La bodega seleccionada no existe.");
            await _parameterRepository.UpdateValueAsync(ProformaSettingsRules.DefaultWarehouseKey, ProformaSettingsRules.FormatWarehouseId(settings.DefaultWarehouseId), ct);
        }
    }
}
