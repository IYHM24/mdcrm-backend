
using System.ComponentModel.DataAnnotations;


namespace Models
{
    public class ClienteModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "El nombre es requerido")]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "El apellido es requerido")]
        public string Apellido { get; set; } = string.Empty;

        [Required(ErrorMessage = "La identificacion es requerida")]
        [MaxLength(15, ErrorMessage = "identificacion debe tener maximo 15 caracteres")]
        public string Identificacion { get; set; } = string.Empty;

        [Required(ErrorMessage = "El tipo de identificacion es requerido")]
        [MaxLength(3, ErrorMessage = "El tipo de identificacion excede los 3 caracteres")]
        [RegularExpression("^(CC|TI|CE|NIT|PEP)$", ErrorMessage = "El tipo de identificación debe ser CC, TI, CE o NIT")]
        public string Tipo_Identificacion { get; set; } = string.Empty;

        [Required(ErrorMessage = "El celular es requerido")]
        [MaxLength(10, ErrorMessage = "El celular debe contener maximo 10 caracteres")]
        public string Celular { get; set; } = string.Empty;

        [MaxLength(320, ErrorMessage = "El correo debe contener maximo 320 caracteres")]
        public string? Correo { get; set; } = string.Empty;

        [MaxLength(10, ErrorMessage = "El celular alterno debe contener maximo 10 caracteres")]
        public string? Celular_Alterno { get; set; } = string.Empty;

        public string? Observacion { get; set; } = string.Empty;


        // Relación con informes (si necesitas asociar clientes con informes)
        public virtual ICollection<InformeModel>? Informes { get; set; }

        // Timestamps
        public DateTime? CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

    }
}
