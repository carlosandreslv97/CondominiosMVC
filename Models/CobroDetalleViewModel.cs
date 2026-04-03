using System;
using System.Collections.Generic;

namespace CondominiosMVC.Models
{
    public class CobroDetalleViewModel
    {
        public int IdCobro { get; set; }
        public int IdCasa { get; set; }
        public string NombreCasa { get; set; }
        public string Propietario { get; set; }
        public int Mes { get; set; }
        public int Anno { get; set; }
        public string Estado { get; set; }
        public DateTime? FechaPagada { get; set; }
        public decimal Monto { get; set; }
        public decimal PrecioCasa { get; set; }
        public int NumeroNinos { get; set; }

        public List<string> Servicios { get; set; } = new List<string>();
        public List<BitacoraItemViewModel> Bitacora { get; set; } = new List<BitacoraItemViewModel>();

        public bool EsEmpleado { get; set; }
        public bool PuedeAccionarPendiente { get; set; }
    }

    public class BitacoraItemViewModel
    {
        public string Fecha { get; set; }
        public string Accion { get; set; }
        public string Detalle { get; set; }
        public string RealizadoPor { get; set; }
    }
}