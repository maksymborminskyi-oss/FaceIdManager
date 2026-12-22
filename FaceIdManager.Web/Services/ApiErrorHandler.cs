using System.Net;
using System.Text.Json;

namespace FaceIdManager.Web.Services;

public static class ApiErrorHandler
{
    public static async Task EnsureSuccessAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken = default)
    {
        if (response.IsSuccessStatusCode)
            return;

        var message = response.StatusCode switch
        {
            HttpStatusCode.BadRequest =>
                "Проверьте правильность введённых данных.",

            HttpStatusCode.Unauthorized =>
                "Необходимо войти в систему заново.",

            HttpStatusCode.Forbidden =>
                "У вас недостаточно прав для выполнения этого действия.",

            HttpStatusCode.NotFound =>
                "Запрашиваемый объект не найден.",

            HttpStatusCode.Conflict =>
                await GetConflictMessageAsync(
                    response, cancellationToken),

            >= HttpStatusCode.InternalServerError =>
                "Произошла внутренняя ошибка сервера. Попробуйте позже.",

            _ =>
                "Не удалось выполнить запрос. Попробуйте позже."
        };

        throw new HttpRequestException(
            message,
            null,
            response.StatusCode);
    }

    private static async Task<string> GetConflictMessageAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        try
        {
            var content = await response.Content.ReadAsStringAsync(
                cancellationToken);

            using var document = JsonDocument.Parse(content);

            if (document.RootElement.TryGetProperty(
                "message", out var messageElement))
            {
                var apiMessage = messageElement.GetString();

                return apiMessage switch
                {
                    "Cannot delete access point because it has associated access logs."
                        => "Невозможно удалить точку: с ней связаны записи в журнале доступа. Чтобы сохранить историю событий, деактивируйте точку доступа.",

                    "Cannot delete access point because it has associated access permissions."
                        => "Невозможно удалить точку: с ней связаны разрешения доступа.",

                    _ => "Операция невозможна из-за конфликта данных."
                };
            }
        }
        catch (JsonException)
        {
            // Некорректный JSON не раскрываем пользователю.
        }

        return "Операция невозможна из-за конфликта данных.";
    }
}