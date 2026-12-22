namespace Vote.Application.UseCases.Candidates.Common;

public sealed class CandidateConflictException(string message) : Exception(message);
