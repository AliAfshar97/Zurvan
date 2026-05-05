namespace EsbOne.Dto.Request
{
    public class TokenRequest
    {
        public string? grant_type { get; set; }   // password / refresh_token
        public string? Username { get; set; }
        public string? Password { get; set; }
        public string? refresh_token { get; set; }
    }

}
