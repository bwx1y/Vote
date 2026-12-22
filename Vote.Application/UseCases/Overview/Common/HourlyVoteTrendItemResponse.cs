namespace Vote.Application.UseCases.Overview.Common;

public sealed record HourlyVoteTrendItemResponse(DateTime HourUtc, int Votes);
