using Aldebaran.Application.Services.Models.Proformas;
using Aldebaran.Application.Services.Proformas;
using Aldebaran.DataAccess.Infraestructure.Repository;
using Aldebaran.DataAccess.Infraestructure.Repository.SystemParameters;
using Xunit;
using Entities = Aldebaran.DataAccess.Entities;

namespace Aldebaran.Application.Services.Tests.Proformas
{
    /// <summary>Parámetros de proformas con repositorios en memoria (sin BD).</summary>
    public class ProformaSettingsServiceTests
    {
        private sealed class FakeParameterRepository : ISystemParameterRepository
        {
            public Dictionary<string, string?> Data { get; } = new();
            public Task<Entities.SystemParameter?> FindAsync(string parameterKey, CancellationToken ct = default) =>
                Task.FromResult(Data.TryGetValue(parameterKey, out var v) ? new Entities.SystemParameter { ParameterKey = parameterKey, ParameterValue = v } : null);
            public Task UpdateValueAsync(string parameterKey, string parameterValue, CancellationToken ct = default)
            {
                if (!Data.ContainsKey(parameterKey)) throw new KeyNotFoundException();
                Data[parameterKey] = parameterValue; return Task.CompletedTask;
            }
        }

        private sealed class FakeWarehouseRepository : IWarehouseRepository
        {
            private readonly List<Entities.Warehouse> _data = new() { new() { WarehouseId = 1, WarehouseName = "Bodega Local" }, new() { WarehouseId = 2, WarehouseName = "Zona Franca" } };
            public Task<List<Entities.Warehouse>> GetAsync(CancellationToken ct = default) => Task.FromResult(_data);
            public Task<List<Entities.Warehouse>> GetAsync(string searchKey, CancellationToken ct = default) => Task.FromResult(_data);
            public Task<Entities.Warehouse?> FindAsync(short warehouseId, CancellationToken ct = default) => Task.FromResult(_data.FirstOrDefault(w => w.WarehouseId == warehouseId));
            public Task<Entities.Warehouse?> FindByCodeAsync(short warehouseId, CancellationToken ct = default) => FindAsync(warehouseId, ct);
        }

        private static (ProformaSettingsService service, FakeParameterRepository parameters) Create(string? value = "2")
        {
            var parameters = new FakeParameterRepository();
            if (value != null) parameters.Data[ProformaSettingsRules.DefaultWarehouseKey] = value;
            return (new ProformaSettingsService(parameters, new FakeWarehouseRepository()), parameters);
        }

        [Fact]
        public async Task Consultar_DevuelveLaBodegaParametrizada()
        {
            var (service, _) = Create("2");
            Assert.Equal((short)2, (await service.GetAsync()).DefaultWarehouseId);
        }

        [Theory]
        [InlineData("")]
        [InlineData("abc")]
        [InlineData("0")]
        public async Task Consultar_ValorInvalido_Falla(string value)
        {
            var (service, _) = Create(value);
            await Assert.ThrowsAsync<InvalidOperationException>(() => service.GetAsync());
        }

        [Fact]
        public async Task Consultar_SinParametro_Falla()
        {
            var (service, _) = Create(null);
            await Assert.ThrowsAsync<InvalidOperationException>(() => service.GetAsync());
        }

        [Fact]
        public async Task Modificar_GuardaLaBodega()
        {
            var (service, parameters) = Create("2");
            await service.UpdateAsync(new ProformaSettings { DefaultWarehouseId = 1 });
            Assert.Equal("1", parameters.Data[ProformaSettingsRules.DefaultWarehouseKey]);
        }

        [Fact]
        public async Task Modificar_BodegaInexistente_Falla()
        {
            var (service, parameters) = Create("2");
            await Assert.ThrowsAsync<ArgumentException>(() => service.UpdateAsync(new ProformaSettings { DefaultWarehouseId = 9 }));
            Assert.Equal("2", parameters.Data[ProformaSettingsRules.DefaultWarehouseKey]);
        }
    }
}
