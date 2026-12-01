using Reco.Application.Common.Abstractions;

namespace Reco.Infrastructure.Time;

/// <summary><see cref="IDateTimeProvider"/> backed by the system clock.</summary>
internal sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;

    public DateOnly UtcToday => DateOnly.FromDateTime(DateTime.UtcNow);
}
