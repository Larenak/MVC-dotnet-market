using System.Data;
using Market.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Market.Services;

/// <summary>Объединяет операции записи и защищает оформление заказов от конкурирующих изменений.</summary>
public sealed class WriteTransaction(MarketDbContext db) : IAsyncActionFilter
{
    /// <summary>Откатывает операцию при конкурирующих изменениях, не повторяя действия пользователя.</summary>
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var action = context.ActionDescriptor.RouteValues["action"];
        if (!HttpMethods.IsPost(context.HttpContext.Request.Method) ||
            action is "Error" or "Login" or "Logout" or "Favorite")
        {
            await next();
            return;
        }

        var isolation = action is "Checkout" or "Line" or "Transfer" or "Cancel" or "Receive"
            ? IsolationLevel.Serializable
            : IsolationLevel.ReadCommitted;
        await using var transaction = await db.Database.BeginTransactionAsync(isolation);
        var result = await next();
        if (result.Exception is not null)
        {
            if (IsConflict(result.Exception))
            {
                result.ExceptionHandled = true;
                result.Result = Conflict();
            }

            return;
        }

        try
        {
            await transaction.CommitAsync();
        }
        catch (PostgresException exception) when (IsConflict(exception))
        {
            result.Result = Conflict();
        }
    }

    private static bool IsConflict(Exception exception) =>
        exception is DbUpdateConcurrencyException ||
        exception.GetBaseException() is PostgresException { SqlState: "40001" or "40P01" or "23505" or "23503" };

    private static ViewResult Conflict() => new() { ViewName = "Conflict", StatusCode = 409 };
}
