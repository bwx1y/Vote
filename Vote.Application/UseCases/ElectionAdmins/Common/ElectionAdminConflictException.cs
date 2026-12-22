namespace Vote.Application.UseCases.ElectionAdmins.Common;

public sealed class ElectionAdminConflictException(string message) : Exception(message);
