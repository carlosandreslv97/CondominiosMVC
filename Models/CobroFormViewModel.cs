using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web.Mvc;

namespace CondominiosMVC.Models
{
    public class CobroFormViewModel
    {
        public int IdCobro { get; set; }

        [Display(Name = "Cliente")]
        [Required(ErrorMessage = "Debe seleccionar un cliente.")]
        public int? IdPersona { get; set; }

        [Display(Name = "Casa")]
        [Required(ErrorMessage = "Debe seleccionar una casa.")]
        public int? IdCasa { get; set; }

        [Display(Name = "Año")]
        [Required(ErrorMessage = "Debe seleccionar un año.")]
        public int? Anno { get; set; }

        [Display(Name = "Mes")]
        [Required(ErrorMessage = "Debe seleccionar un mes.")]
        public int? Mes { get; set; }

        [Display(Name = "Servicios")]
        
        public List<int> ServiciosSeleccionados { get; set; } = new List<int>();

        public SelectList Clientes { get; set; }
        public SelectList Casas { get; set; }
        public SelectList Annos { get; set; }
        public SelectList Meses { get; set; }

        public List<ServicioCheckboxItem> Servicios { get; set; } = new List<ServicioCheckboxItem>();
        [Display(Name = "Número de niños")]
        [Range(0, 20, ErrorMessage = "El número de niños debe estar entre 0 y 20.")]
        public int NumeroNinos { get; set; }
        public bool EsEmpleado { get; set; }
        public bool BloquearCliente { get; set; }
        public bool BloquearCasa { get; set; }
        public bool BloquearPeriodo { get; set; }

        public string Titulo { get; set; }
        public string Mensaje { get; set; }
    }

    public class ServicioCheckboxItem
    {
        public int IdServicio { get; set; }
        public string Nombre { get; set; }
        public decimal Precio { get; set; }
        public bool Seleccionado { get; set; }
    }
}