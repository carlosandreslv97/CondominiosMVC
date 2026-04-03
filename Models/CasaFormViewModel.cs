using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web.Mvc;

namespace CondominiosMVC.Models
{
  
    public class CasaFormViewModel
    {
        public int IdCasa { get; set; }

        
        [Required(ErrorMessage = "El nombre de la casa es requerido.")]
        [StringLength(50, ErrorMessage = "Máximo 50 caracteres.")]
        [RegularExpression(@"^[a-zA-Z0-9]+$", ErrorMessage = "Solo letras y números, sin espacios. Ejemplo: A1, C101.")]
        public string NombreCasa { get; set; }

        [Required(ErrorMessage = "Metros cuadrados es requerido.")]
        [Range(0.01, double.MaxValue, ErrorMessage = "Metros cuadrados debe ser mayor a 0.")]
        public decimal MetrosCuadrados { get; set; }

        [Required(ErrorMessage = "Número de habitaciones es requerido.")]
        [Range(1, 8, ErrorMessage = "Habitaciones debe ser entre 1 y 8.")]
        public int NumeroHabitaciones { get; set; }

        [Required(ErrorMessage = "Número de baños es requerido.")]
        [Range(1, 4, ErrorMessage = "Baños debe ser entre 1 y 4.")]
        public int NumeroBanos { get; set; }



        [Required(ErrorMessage = "Precio es requerido.")]
        [Range(typeof(decimal), "0", "999999999999", ErrorMessage = "Precio inválido.")]
        public decimal Precio { get; set; }

        [Required(ErrorMessage = "Debe seleccionar un dueño.")]
        public int? IdPersona { get; set; }

        [Required(ErrorMessage = "Fecha de construcción es requerida.")]
        [DataType(DataType.Date)]
        public DateTime? FechaConstruccion { get; set; }

        public bool Estado { get; set; }

        public bool EsEdicion { get; set; }
        public bool PuedeInactivar { get; set; }
        public string Titulo { get; set; }
        public string Mensaje { get; set; }

        public SelectList Duenos { get; set; }
    }
}