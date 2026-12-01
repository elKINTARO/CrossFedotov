using Core;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Api;

// [дод 3] Доменні винятки → коректні HTTP-коди замість 500.
//   DomainException         → 409 Conflict    (правило домену не дозволяє: «вже підтверджено», ліміт чернеток)
//   ArgumentException       → 400 Bad Request (інваріант аргументу, який не відловила валідація)
//   BadHttpRequestException → 400 Bad Request (порожнє тіло, кривий JSON, "quantity":"abc", page=abc).
//     У Development Minimal API кидає його як виняток (ThrowOnBadRequest), і без цього рядка був би 500.
// Усе інше обробник не бере (false) — далі стандартний 500 ProblemDetails без stack trace.
public sealed class DomainExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        (int status, string title) = exception switch
        {
            DomainException => (StatusCodes.Status409Conflict, "Конфлікт зі станом ресурсу"),
            BadHttpRequestException bad => (bad.StatusCode, "Некоректний запит"),
            ArgumentException => (StatusCodes.Status400BadRequest, "Некоректні дані"),
            _ => (0, "")
        };

        if (status == 0)
            return false;

        context.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = exception.Message   // повідомлення домену, без типу винятку і стека
            }
        });
    }
}