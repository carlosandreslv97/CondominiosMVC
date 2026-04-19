using System;

namespace CondominiosMVC.Models
{
    public class CobroModel//Modelo para mostrar los cobros en la vista
    {
        public int IdCobro { get; set; }
        public int IdPersona { get; set; }
        public string NombreCasa { get; set; }
        public string Propietario { get; set; }
        public int Mes { get; set; }
        public int Anno { get; set; }
        public string Estado { get; set; }
        public decimal Monto { get; set; }
        public DateTime? FechaPagada { get; set; }
    }
}