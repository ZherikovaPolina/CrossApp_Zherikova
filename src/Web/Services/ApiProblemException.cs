namespace Web.Services;

public sealed class ApiProblemException(string message)
    : Exception(message)
{
}
