using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Vote.WebApi.Common.Models;

namespace Vote.WebApi.Common;

public class ApiResponseStatusCodeFilter: IResultFilter
{
    public void OnResultExecuting(ResultExecutingContext context)
    {
        if (context.Result is ObjectResult objectResult &&
            objectResult.Value is ApiResponse apiResponse &&
            apiResponse.StatusCode > 0)
        {
            objectResult.StatusCode = apiResponse.StatusCode;
        }
    }

    public void OnResultExecuted(ResultExecutedContext context)
    {
    }
}