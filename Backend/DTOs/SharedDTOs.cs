namespace Backend.DTOs
{
    public class UserInfoResponse
    {
        public string? UserId { get; set; }
        public string? Email { get; set; }
        public string? Name { get; set; }
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? DocumentNumber { get; set; }
        public string[] Roles { get; set; } = Array.Empty<string>();
        public bool IsAuthenticated { get; set; }
    }

    public class CreateInformeRequest
    {
        public string Asegurado { get; set; } = string.Empty;
        public string CC { get; set; } = string.Empty;
    }

    public class UpdateInformeRequest
    {
        public string? Asegurado { get; set; }
        public string? CC { get; set; }
    }
}