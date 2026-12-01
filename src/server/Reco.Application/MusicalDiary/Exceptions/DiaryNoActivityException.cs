using Reco.Domain.MusicalDiary;

namespace Reco.Application.MusicalDiary.Exceptions;

/// <summary>
/// Thrown when a diary entry is requested for a day without any user prompts.
/// The API maps it to HTTP 422 Unprocessable Entity.
/// </summary>
/// <param name="date">The day that has no activity.</param>
public sealed class DiaryNoActivityException(DiaryDate date)
    : Exception($"No conversation data found for {date}.");
