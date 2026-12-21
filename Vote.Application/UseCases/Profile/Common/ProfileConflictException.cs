namespace Vote.Application.UseCases.Profile.Common;

public sealed class ProfileConflictException(string message) : Exception(message);
