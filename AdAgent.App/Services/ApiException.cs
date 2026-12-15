namespace AdAgent.App.Services;

// Thrown by ApiClient when the backend returns an error. Message = text to show the user.
public class ApiException : Exception
{
    public int StatusCode { get; }

    public ApiException(string message, int statusCode) : base(message)
    {
        StatusCode = statusCode;
    }
}
