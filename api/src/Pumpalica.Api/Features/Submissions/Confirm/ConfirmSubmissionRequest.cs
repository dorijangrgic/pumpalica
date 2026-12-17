namespace Pumpalica.Api.Features.Submissions.Confirm;

/// <param name="AiResult">Reps or seconds counted on the device by MediaPipe.</param>
/// <param name="AiDetails">Optional raw analysis as JSON, kept for later checks.</param>
public sealed record ConfirmSubmissionRequest(Guid VideoId, int? AiResult, string? AiDetails);
