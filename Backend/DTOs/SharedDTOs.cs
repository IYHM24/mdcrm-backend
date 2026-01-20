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

    public class CreateClienteRequest
    {
        public string Nombre { get; set; } = string.Empty;
        public string Apellido { get; set; } = string.Empty;
        public string Identificacion { get; set; } = string.Empty;
        public string Tipo_Identificacion { get; set; } = string.Empty;
        public string Celular { get; set; } = string.Empty;
        public string? Correo { get; set; }
        public string? Celular_Alterno { get; set; }
        public string? Observacion { get; set; }
    }

    public class UpdateClienteRequest
    {
        public string? Nombre { get; set; }
        public string? Apellido { get; set; }
        public string? Identificacion { get; set; }
        public string? Tipo_Identificacion { get; set; }
        public string? Celular { get; set; }
        public string? Correo { get; set; }
        public string? Celular_Alterno { get; set; }
        public string? Observacion { get; set; }
    }
}