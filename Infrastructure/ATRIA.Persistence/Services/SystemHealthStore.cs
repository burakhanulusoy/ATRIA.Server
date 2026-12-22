using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Domain.Entities;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ATRIA.Persistence.Services;

// Sistem durumu (Y1). İki tabloda da şirket ve soft delete filtresi yok.
public class SystemHealthStore(AppDbContext context) : ISystemHealthStore
{
    public async Task PingAsync(CancellationToken cancellationToken = default)
    {
        await context.Database.ExecuteSqlRawAsync("SELECT 1", cancellationToken);
    }

    public async Task SaveAsync(IReadOnlyCollection<ServiceHealthSample> samples, IReadOnlyCollection<ServiceIncident> incidents, CancellationToken cancellationToken = default)
    {
        context.ServiceHealthSamples.AddRange(samples);

        if (incidents.Count > 0)
        {
            // Kesintiler bellekte yaşar (SystemHealthMonitor): daha önce yazılmışsa günceller, yoksa ekler
            List<Guid> ids = incidents.Select(i => i.Id).ToList();
            List<Guid> existingIds = await context.ServiceIncidents
                .Where(i => ids.Contains(i.Id))
                .Select(i => i.Id)
                .ToListAsync(cancellationToken);

            foreach (ServiceIncident incident in incidents)
            {
                if (existingIds.Contains(incident.Id))
                {
                    context.ServiceIncidents.Update(incident);
                }
                else
                {
                    context.ServiceIncidents.Add(incident);
                }
            }
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<HealthSampleRow>> GetSamplesSinceAsync(DateTime sinceUtc, CancellationToken cancellationToken = default)
    {
        return await context.ServiceHealthSamples
            .Where(s => s.CheckedAt >= sinceUtc)
            .OrderBy(s => s.CheckedAt)
            .Select(s => new HealthSampleRow(s.Service, s.CheckedAt, s.Status, s.ResponseMs))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ServiceIncident>> GetOpenIncidentsAsync(CancellationToken cancellationToken = default)
    {
        return await context.ServiceIncidents
            .AsNoTracking()
            .Where(i => i.EndedAt == null)
            .OrderBy(i => i.StartedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ServiceIncident>> GetIncidentsSinceAsync(DateTime sinceUtc, CancellationToken cancellationToken = default)
    {
        return await context.ServiceIncidents
            .AsNoTracking()
            .Where(i => i.EndedAt == null || i.EndedAt >= sinceUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task DeleteOldAsync(DateTime samplesBeforeUtc, DateTime incidentsBeforeUtc, CancellationToken cancellationToken = default)
    {
        await context.ServiceHealthSamples
            .Where(s => s.CheckedAt < samplesBeforeUtc)
            .ExecuteDeleteAsync(cancellationToken);

        await context.ServiceIncidents
            .Where(i => i.EndedAt != null && i.EndedAt < incidentsBeforeUtc)
            .ExecuteDeleteAsync(cancellationToken);
    }
}