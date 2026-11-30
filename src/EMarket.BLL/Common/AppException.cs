namespace EMarket.BLL.Common
{
    // Thrown when a rule is broken (400, 401, 403, 409, 429...)
    public class AppException : Exception
    {
        public int StatusCode { get; }

        // For 429: how many seconds to wait
        public int? RetryAfterSeconds { get; set; }

        public AppException(string message, int statusCode = 400) : base(message)
        {
            StatusCode = statusCode;
        }
    }
}
