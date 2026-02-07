using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Publimatik.Marketing.Infrastructure.Extensions;

/// <summary>
/// ? CORRECTION POSTGRESQL UTC: Extensions pour gérer la conversion UTC automatique
/// </summary>
public static class DbContextUtcExtensions
{
    /// <summary>
    /// Force la conversion de tous les DateTime en UTC avant la sauvegarde
    /// </summary>
    public static void EnsureUtcDateTimes(this DbContext context)
    {
        var entries = context.ChangeTracker.Entries()
            .Where(e => e.State == EntityState.Added || e.State == EntityState.Modified);

        foreach (var entry in entries)
        {
            ConvertDateTimePropertiesToUtc(entry);
        }
    }

    private static void ConvertDateTimePropertiesToUtc(EntityEntry entry)
    {
        var dateTimeProperties = entry.Properties
            .Where(p => p.Metadata.ClrType == typeof(DateTime) || p.Metadata.ClrType == typeof(DateTime?));

        foreach (var property in dateTimeProperties)
        {
            var value = property.CurrentValue;
            
            if (value is DateTime dateTime)
            {
                // Conversion des DateTime avec Kind=Unspecified en UTC
                if (dateTime.Kind == DateTimeKind.Unspecified)
                {
                    property.CurrentValue = DateTime.SpecifyKind(dateTime, DateTimeKind.Utc);
                }
                else if (dateTime.Kind == DateTimeKind.Local)
                {
                    property.CurrentValue = dateTime.ToUniversalTime();
                }
            }
            else if (value != null && value.GetType() == typeof(DateTime?))
            {
                var nullableDateTime = (DateTime?)value;
                if (nullableDateTime.HasValue)
                {
                    var dt = nullableDateTime.Value;
                    if (dt.Kind == DateTimeKind.Unspecified)
                    {
                        property.CurrentValue = DateTime.SpecifyKind(dt, DateTimeKind.Utc);
                    }
                    else if (dt.Kind == DateTimeKind.Local)
                    {
                        property.CurrentValue = dt.ToUniversalTime();
                    }
                }
            }
        }
    }
}

/// <summary>
/// Extension pour override SaveChanges et s'assurer de la conversion UTC
/// </summary>
public static class DbContextSaveExtensions
{
    /// <summary>
    /// Sauvegarde avec conversion UTC automatique
    /// </summary>
    public static int SaveChangesWithUtc(this DbContext context)
    {
        context.EnsureUtcDateTimes();
        return context.SaveChanges();
    }

    /// <summary>
    /// Sauvegarde asynchrone avec conversion UTC automatique
    /// </summary>
    public static async Task<int> SaveChangesWithUtcAsync(this DbContext context, CancellationToken cancellationToken = default)
    {
        context.EnsureUtcDateTimes();
        return await context.SaveChangesAsync(cancellationToken);
    }
}