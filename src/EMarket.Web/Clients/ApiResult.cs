namespace EMarket.Web.Clients
{
    // Answer from the API
    public class ApiResult
    {
        public bool Ok { get; set; }
        public int StatusCode { get; set; }
        public string Message { get; set; } = "";
        public string Body { get; set; } = "";
    }
}
