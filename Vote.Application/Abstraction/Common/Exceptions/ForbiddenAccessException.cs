namespace Vote.Application.Abstraction.Common.Exceptions;

public sealed class ForbiddenAccessException(string message) : Exception(message);
