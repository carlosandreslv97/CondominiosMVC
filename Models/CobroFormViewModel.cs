using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web.Mvc;

namespace CondominiosMVC.Models
{
    public class CobroFormViewModel
    {
        public int IdCobro { get; set; }
        // Propiedades para el formulario de creación/edición de cobros
        [Display(Name = "Cliente")]
        [Required(ErrorMessage = "Debe seleccionar un cliente.")]
        public int? IdPersona { get; set; }
        // Para edición, se puede mostrar el nombre del cliente seleccionado
        [Display(Name = "Casa")]
        [Required(ErrorMessage = "Debe seleccionar una casa.")]
        public int? IdCasa { get; set; }
        // Para edición, se puede mostrar el nombre de la casa seleccionada
        [Display(Name = "Año")]
        [Required(ErrorMessage = "Debe seleccionar un año.")]
        public int? Anno { get; set; }
        // Para edición, se puede mostrar el año seleccionado
        [Display(Name = "Mes")]
        [Required(ErrorMessage = "Debe seleccionar un mes.")]
        public int? Mes { get; set; }

        [Display(Name = "Servicios")]

        public List<int> ServiciosSeleccionados { get; set; } = new List<int>();// Lista de IDs de servicios seleccionados

        public SelectList Clientes { get; set; }
        public SelectList Casas { get; set; }
        public SelectList Annos { get; set; }
        public SelectList Meses { get; set; }
        // Para mostrar la lista de servicios con checkboxes en la vista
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