using System.Collections.Generic;
using System.Web.Mvc;

namespace CondominiosMVC.Models
{
    public class CobrosConsultarViewModel
    {
        public string Titulo { get; set; }
        public bool EsEmpleado { get; set; }

        public int? IdPersonaFiltro { get; set; }
        public int? MesFiltro { get; set; }
        public int? AnnoFiltro { get; set; }

        public SelectList Clientes { get; set; }
        public SelectList Meses { get; set; }
        public SelectList Annos { get; set; }

        public List<CobroModel> Cobros { get; set; } = new List<CobroModel>();
    }
}