using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web.Mvc;

namespace CondominiosMVC.Models
{
    public class ServicioFormViewModel
    {
        public int IdServicio { get; set; }

        [Display(Name = "Nombre")]
        [Required(ErrorMessage = "El nombre es requerido.")]
        [StringLength(250, ErrorMessage = "Máximo 250 caracteres.")]
        [RegularExpression(@"^[a-zA-Z0-9\s\-\.\,]+$", ErrorMessage = "Solo alfanumérico.")]
        public string Nombre { get; set; }

        [Display(Name = "Descripción")]
        [Required(ErrorMessage = "La descripción es requerida.")]
        [StringLength(250, ErrorMessage = "Máximo 250 caracteres.")]
        [RegularExpression(@"^[a-zA-Z0-9\s\-\.\,]+$", ErrorMessage = "Solo alfanumérico.")]
        public string Descripcion { get; set; }

        [Display(Name = "Precio")]
        [Required(ErrorMessage = "El precio es requerido.")]
        [Range(typeof(decimal), "0.01", "999999999999", ErrorMessage = "Debe ser mayor a 0.")]
        public decimal Precio { get; set; }

        [Display(Name = "Categoría")]
        [Required(ErrorMessage = "Debe seleccionar una categoría.")]
        public int? IdCategoria { get; set; }

        public bool Estado { get; set; }

        public bool EsEdicion { get; set; }
        public string Titulo { get; set; }
        public string Mensaje { get; set; }

        public SelectList Categorias { get; set; }
    }
}