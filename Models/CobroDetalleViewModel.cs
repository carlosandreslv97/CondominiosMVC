using System;
using System.Collections.Generic;

namespace CondominiosMVC.Models
{
    public class CobroDetalleViewModel// ViewModel para mostrar los detalles de un cobro específico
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

        public List<string> Servicios { get; set; } = new List<string>();// Lista de servicios asociados al cobro
        public List<BitacoraItemViewModel> Bitacora { get; set; } = new List<BitacoraItemViewModel>();// Lista de acciones realizadas sobre el cobro

        public bool EsEmpleado { get; set; }
        public bool PuedeAccionarPendiente { get; set; }
    }

    public class BitacoraItemViewModel// ViewModel para representar cada entrada en la bitácora de un cobro
    {
        public string Fecha { get; set; }
        public string Accion { get; set; }
        public string Detalle { get; set; }
        public string RealizadoPor { get; set; }
    }
}