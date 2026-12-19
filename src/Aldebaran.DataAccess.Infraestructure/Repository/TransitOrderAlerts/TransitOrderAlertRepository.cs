using Aldebaran.DataAccess.Core.Triggers.Orders;
using Aldebaran.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace Aldebaran.DataAccess.Infraestructure.Repository.TransitOrderAlerts
{
    public class TransitOrderAlertRepository : RepositoryBase<AldebaranDbContext>, ITransitOrderAlertRepository
    {
        public TransitOrderAlertRepository(IServiceProvider serviceProvider) : base(serviceProvider)
        {
        }

        public async Task<IReadOnlyList<TransitOrderAlert>> GetPendingForEmployeeAsync(int employeeId, bool isAdministrator, CancellationToken ct = default)
        {
            return await ExecuteQueryAsync(async dbContext =>
            {
                var assigned = isAdministrator || await dbContext.UsersAlarmTypes.AsNoTracking()
                    .AnyAsync(u => u.EmployeeId == employeeId && u.Visualize && u.AlarmType.Name == TransitOrderAlertRules.AlarmTypeName, ct);
                if (!assigned)
                    return (IReadOnlyList<TransitOrderAlert>)Array.Empty<TransitOrderAlert>();
                return await dbContext.TransitOrderAlerts.AsNoTracking().AsSplitQuery()
                    .Include(a => a.CustomerOrder.Customer)
                    .Include(a => a.Details).ThenInclude(d => d.ItemReference.Item)
                    .Include(a => a.Details).ThenInclude(d => d.PurchaseOrders).ThenInclude(p => p.PurchaseOrder.Provider)
                    .Where(a => !a.Visualizations.Any(v => v.EmployeeId == employeeId))
                    .OrderByDescending(a => a.AlertDate)
                    .ToListAsync(ct);
            }, ct);
        }

        public async Task<IReadOnlyList<TransitOrderAlert>> GetPendingEmailAsync(int take, CancellationToken ct = default)
        {
            return await ExecuteQueryAsync(async dbContext =>
                await dbContext.TransitOrderAlerts.AsNoTracking().AsSplitQuery()
                    .Include(a => a.CustomerOrder.Customer)
                    .Include(a => a.Details).ThenInclude(d => d.ItemReference.Item)
                    .Include(a => a.Details).ThenInclude(d => d.PurchaseOrders).ThenInclude(p => p.PurchaseOrder.Provider)
                    .Where(a => a.EmailSentDate == null)
                    .OrderBy(a => a.TransitOrderAlertId)
                    .Take(take)
                    .ToListAsync(ct), ct);
        }

        public async Task<IReadOnlyList<string>> GetAssignedEmailsAsync(CancellationToken ct = default)
        {
            return await ExecuteQueryAsync(async dbContext =>
                await dbContext.Database.SqlQuery<string>($@"
                    SELECT DISTINCT u.Email AS Value
                      FROM dbo.users_alarm_type ua
                      JOIN dbo.alarm_types t ON t.ALARM_TYPE_ID = ua.ALARM_TYPE_ID AND t.NAME = {TransitOrderAlertRules.AlarmTypeName}
                      JOIN dbo.employees e ON e.EMPLOYEE_ID = ua.EMPLOYEE_ID
                      JOIN dbo.AspNetUsers u ON u.Id = e.LOGIN_USER_ID
                     WHERE ua.VISUALIZE = 1 AND u.Email IS NOT NULL AND u.Email <> ''").ToListAsync(ct), ct);
        }

        public async Task MarkEmailSentAsync(IReadOnlyCollection<int> transitOrderAlertIds, DateTime sentDate, CancellationToken ct = default)
        {
            await ExecuteCommandAsync(async dbContext =>
            {
                var alerts = await dbContext.TransitOrderAlerts.Where(a => transitOrderAlertIds.Contains(a.TransitOrderAlertId)).ToListAsync(ct);
                foreach (var alert in alerts)
                    alert.EmailSentDate = sentDate;
                await dbContext.SaveChangesAsync(ct);
            }, ct);
        }

        public async Task VisualizeAsync(IReadOnlyCollection<int> transitOrderAlertIds, int employeeId, CancellationToken ct = default)
        {
            await ExecuteCommandAsync(async dbContext =>
            {
                var already = await dbContext.VisualizedTransitOrderAlerts.AsNoTracking()
                    .Where(v => v.EmployeeId == employeeId && transitOrderAlertIds.Contains(v.TransitOrderAlertId))
                    .Select(v => v.TransitOrderAlertId).ToListAsync(ct);
                foreach (var id in transitOrderAlertIds.Except(already).Distinct())
                    dbContext.VisualizedTransitOrderAlerts.Add(new VisualizedTransitOrderAlert { TransitOrderAlertId = id, EmployeeId = employeeId, VisualizedDate = DateTime.Now });
                await dbContext.SaveChangesAsync(ct);
            }, ct);
        }
    }
}
