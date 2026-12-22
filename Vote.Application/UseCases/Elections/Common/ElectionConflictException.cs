namespace Vote.Application.UseCases.Elections.Common;

public sealed class ElectionConflictException(string message) : Exception(message);
