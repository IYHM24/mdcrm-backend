namespace Models
{
    public class InformeModel
    {
        public int Id { get; set; }
        public int? Poliza { get; set; }
        public string? Asegurado { get; set; }
        public string? CC { get; set; }
        public int? Prima { get; set; }
        public string? Observacion { get; set; }
        public string? Datacredito { get; set; }
        public string? Cifin { get; set; }
        public int? Fch_Inicio { get; set; }
        
        // Relación con usuario (quien creó o maneja el informe)
        public int? CreatedByUserId { get; set; }
        public virtual ApplicationUser? CreatedByUser { get; set; }

        // Relación con cliente (quien creó o maneja el informe)
        public int? ClientId { get; set; }
        public virtual ClienteModel? Client { get; set; }

        // Timestamps
        public DateTime? CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}
