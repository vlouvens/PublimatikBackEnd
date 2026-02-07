using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Publimatik.Marketing.Infrastructure.Converters;

/// <summary>
/// ? CORRECTION POSTGRESQL UTC: Convertisseur pour s'assurer que tous les DateTime sont en UTC
/// </summary>
public class DateTimeUtcConverter : ValueConverter<DateTime, DateTime>
{
    public DateTimeUtcConverter() : base(
        // Conversion vers la base de données : s'assurer que c'est en UTC
        dateTime => dateTime.Kind == DateTimeKind.Unspecified 
            ? DateTime.SpecifyKind(dateTime, DateTimeKind.Utc) 
            : dateTime.ToUniversalTime(),
            
        // Conversion depuis la base de données : marquer comme UTC
        dateTime => DateTime.SpecifyKind(dateTime, DateTimeKind.Utc)
    )
    {
    }
}

/// <summary>
/// ? CORRECTION POSTGRESQL UTC: Convertisseur pour les DateTime? nullable
/// </summary>
public class NullableDateTimeUtcConverter : ValueConverter<DateTime?, DateTime?>
{
    public NullableDateTimeUtcConverter() : base(
        // Conversion vers la base de données : s'assurer que c'est en UTC si non null
        dateTime => dateTime.HasValue 
            ? (dateTime.Value.Kind == DateTimeKind.Unspecified 
                ? DateTime.SpecifyKind(dateTime.Value, DateTimeKind.Utc) 
                : dateTime.Value.ToUniversalTime()) 
            : null,
            
        // Conversion depuis la base de données : marquer comme UTC si non null
        dateTime => dateTime.HasValue 
            ? DateTime.SpecifyKind(dateTime.Value, DateTimeKind.Utc) 
            : null
    )
    {
    }
}