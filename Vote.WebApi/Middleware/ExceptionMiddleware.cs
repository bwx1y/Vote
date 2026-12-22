using System.Net;
using System.Text.Json;
using FluentValidation;
using Vote.Application.Abstraction.Common.Exceptions;
using Vote.Application.UseCases.Candidates.Common;
using Vote.Application.UseCases.ElectionAdmins.Common;
using Vote.Application.UseCases.Elections.Common;
using Vote.Application.UseCases.Profile.Common;
using Vote.Application.UseCases.User.Common;
using Vote.Application.UseCases.Voters.Common;
using Vote.Application.UseCases.Votes.Common;
using Vote.WebApi.Common;
using Vote.WebApi.Common.Models;

namespace Vote.WebApi.Middleware;

public class ExceptionMiddleware(
    RequestDelegate next,
    ILogger<ExceptionMiddleware> logger,
    IHostEnvironment env)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, message, errors) = exception switch
        {
            ValidationException validationEx => (
                StatusCodes.Status400BadRequest,
                "Validation failed.",
                (object)validationEx.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray())
            ),
            KeyNotFoundException notFoundEx => (
                StatusCodes.Status404NotFound,
                notFoundEx.Message,
                null
            ),
            UnauthorizedAccessException unauthorizedEx => (
                StatusCodes.Status401Unauthorized,
                string.IsNullOrWhiteSpace(unauthorizedEx.Message)
                    ? "You do not have access."
                    : unauthorizedEx.Message,
                null
            ),
            ForbiddenAccessException forbiddenEx => (
                StatusCodes.Status403Forbidden,
                string.IsNullOrWhiteSpace(forbiddenEx.Message)
                    ? "You do not have permission to access this resource."
                    : forbiddenEx.Message,
                null
            ),
            ProfileConflictException conflictEx => (
                StatusCodes.Status409Conflict,
                conflictEx.Message,
                null
            ),
            UserConflictException userConflictEx => (
                StatusCodes.Status409Conflict,
                userConflictEx.Message,
                null
            ),
            VoterConflictException voterConflictEx => (
                StatusCodes.Status409Conflict,
                voterConflictEx.Message,
                null
            ),
            ElectionVotingConflictException electionVotingConflictEx => (
                StatusCodes.Status409Conflict,
                electionVotingConflictEx.Message,
                null
            ),
            ElectionAdminConflictException electionAdminConflictEx => (
                StatusCodes.Status409Conflict,
                electionAdminConflictEx.Message,
                null
            ),
            CandidateConflictException candidateConflictEx => (
                StatusCodes.Status409Conflict,
                candidateConflictEx.Message,
                null
            ),
            ElectionConflictException electionConflictEx => (
                StatusCodes.Status409Conflict,
                electionConflictEx.Message,
                null
            ),
            // Tambahkan case DomainException di sini setelah class-nya dibuat di Vote.Domain
            ArgumentException argEx => (
                StatusCodes.Status400BadRequest,
                argEx.Message,
                null
            ),
            _ => (
                StatusCodes.Status500InternalServerError,
                env.IsDevelopment() ? exception.Message : "An internal server error occurred.",
                null
            )
        };

        if (statusCode == StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled exception occurred.");
        }

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = statusCode;

        var response = ApiResponse.Fail(message, statusCode, errors);
        await context.Response.WriteAsync(response.ToString());
    }
}