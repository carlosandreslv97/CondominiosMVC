using System;

namespace CondominiosMVC.Models
{
    public class CasaModel//Modelo de datos para representar una casa en el sistema de condominios
    {
        public int IdCasa { get; set; }
        public string NombreCasa { get; set; }
        public decimal MetrosCuadrados { get; set; }
        public int NumeroHabitaciones { get; set; }
        public int NumeroBanos { get; set; }
        public decimal Precio { get; set; }
        public int IdPersona { get; set; }
        public string Propietario { get; set; }
        public DateTime FechaConstruccion { get; set; }
        public bool Estado { get; set; }

        public string EstadoTexto => Estado ? "Activa" : "Inactiva";
    }
}