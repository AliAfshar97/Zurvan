namespace EsbOne.Handler
{
    public class LoggingHandler : DelegatingHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            //Console.WriteLine($"Request: {request.RequestUri}");

            var response = await base.SendAsync(request, cancellationToken);

            //Console.WriteLine($"Response: {response.StatusCode}");

            return response;
        }
    }
}
