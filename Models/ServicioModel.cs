namespace CondominiosMVC.Models
{
    public class ServicioModel
    {
        public int IdServicio { get; set; }
        public string NombreServicio { get; set; }
        public string Descripcion { get; set; }
        public decimal Precio { get; set; }
        public int IdCategoria { get; set; }
        public string NombreCategoria { get; set; }
        public bool Estado { get; set; }

        public string EstadoTexto => Estado ? "Activa" : "Inactiva";// Propiedad calculada para mostrar el estado como texto
    }
}