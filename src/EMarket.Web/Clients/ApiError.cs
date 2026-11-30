namespace EMarket.Web.Clients
{
    // Error answer from the API: { "message": "..." } or { "errors": { "Field": ["..."] } }
    public class ApiError
    {
        public string Message { get; set; } = "";
        public Dictionary<string, string[]> Errors { get; set; } = new Dictionary<string, string[]>();
    }
}
