using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using EMarket.Shared.Dtos;

namespace EMarket.Web.Clients
{
    // Calls the API from the server
    public class ApiClient
    {
        private readonly HttpClient _http;
        private readonly JsonSerializerOptions _json;

        public ApiClient(HttpClient http)
        {
            _http = http;

            // Read JSON names in any letter case
            _json = new JsonSerializerOptions();
            _json.PropertyNameCaseInsensitive = true;
        }

        // Send a POST. Use accessToken = null for public calls
        public async Task<ApiResult> PostAsync(string path, object body, string? accessToken)
        {
            ApiResult result = new ApiResult();

            // Build the request
            string jsonText = JsonSerializer.Serialize(body);
            HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, path);
            request.Content = new StringContent(jsonText, Encoding.UTF8, "application/json");

            if (accessToken != null)
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            }

            // Send it
            HttpResponseMessage response;
            try
            {
                response = await _http.SendAsync(request);
            }
            catch (Exception)
            {
                result.Ok = false;
                result.Message = "Cannot reach the server. Is the API running?";
                return result;
            }

            // Save the answer
            result.StatusCode = (int)response.StatusCode;
            result.Ok = response.IsSuccessStatusCode;
            result.Body = await response.Content.ReadAsStringAsync();

            if (result.Ok == false)
            {
                result.Message = GetErrorMessage(result.Body);
            }
            return result;
        }

        // Login and refresh answer -> LoginResponse
        public LoginResponse? ReadLogin(ApiResult result)
        {
            return JsonSerializer.Deserialize<LoginResponse>(result.Body, _json);
        }

        // Find the error text in the API answer
        private string GetErrorMessage(string body)
        {
            try
            {
                ApiError? error = JsonSerializer.Deserialize<ApiError>(body, _json);

                if (error != null)
                {
                    // One message
                    if (error.Message != "")
                    {
                        return error.Message;
                    }

                    // Field errors: take the first one
                    foreach (KeyValuePair<string, string[]> item in error.Errors)
                    {
                        if (item.Value.Length > 0)
                        {
                            return item.Value[0];
                        }
                    }
                }
            }
            catch (Exception)
            {
                // Not JSON: use the default text below
            }

            return "Something went wrong.";
        }
    }
}
