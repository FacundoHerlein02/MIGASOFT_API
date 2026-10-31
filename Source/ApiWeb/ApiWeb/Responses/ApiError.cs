namespace ApiWeb.Responses
{
    public sealed record ApiError(string Code, string Type, string Message, string? Field = null);
}
