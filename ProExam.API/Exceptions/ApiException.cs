namespace ProExam.API.Exceptions;

public class ApiException : Exception
{
    public int StatusCode { get; }

    public ApiException(int statusCode, string detail)
        : base(detail)
    {
        StatusCode = statusCode;
    }
}
