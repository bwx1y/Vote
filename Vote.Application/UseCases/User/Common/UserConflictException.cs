namespace Vote.Application.UseCases.User.Common;

public sealed class UserConflictException(string message) : Exception(message);