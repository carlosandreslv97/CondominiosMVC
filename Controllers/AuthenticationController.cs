using System;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using DataModels;

namespace CondominiosMVC.Controllers
{
    // Este es el controlador que que se va a encargar de la autenticacion de los usuarios.
    public class AuthenticationController : Controller
    {
        public ActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public ActionResult Index(string email, string clave)
        {
            try
            { // acá nos aseguramos que email y clave no sean nulos y elimina espacios en blanco
                email = (email ?? string.Empty).Trim();// Si el email es nulo, se asigna una cadena vacía y luego se eliminan los espacios en blanco
                clave = (clave ?? string.Empty).Trim();// Si la clave es nula, se asigna una cadena vacía y luego se eliminan los espacios en blanco

                if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(clave)) //verificamos que ambos campos tengan valor
                {
                    ViewBag.Mensaje = "Debe ingresar el email y la clave.";
                    return View();
                }

                using (var db = new PviProyectoFinalDB("MyDatabase")) // Aca creamos la conexión a la base de datos usando el connection string "MyDatabase"
                {
                    var result = db.SpPersonaAuthenticate(email, clave).FirstOrDefault();// llamamos al procedimiento almacenado para autenticar al usuario

                    if (result != null) // Si el usuario existe y es válido
                    {   // Se guardan datos del usuario en la sesión
                        Session["idPersona"] = result.IdPersona;
                        Session["nombreCompleto"] = result.NombreCompleto;// Se guarda el nombre completo del usuario
                        Session["esEmpleado"] = (result.EsEmpleado ?? false);    // Se guarda si el usuario es empleado (si es null, se asume false)

                        // Redirigimos al módulo de cobros
                        return RedirectToAction("Consultar", "Cobros");
                    }
                }
                // mostramos un mensaje si las credenciales son incorrectas o el usuario no está activo
                ViewBag.Mensaje = "Usuario o clave incorrectos, o el usuario no está activo.";
                return View();
            }
            catch
            {
                ViewBag.Mensaje = "Ocurrió un error durante la autenticación.";
                return View();
            }
        }

        public ActionResult CerrarSesion()    // este seria el metodo para cerrar sesión
        {
            try
            {
                Session.Clear();  // Limpia todos los datos de la sesión
                Session.Abandon();     // Finaliza la sesión actual

                var cookie = new HttpCookie("ASP.NET_SessionId", "") // Elimina la cookie de sesión manualmente
                {
                    Expires = DateTime.UtcNow.AddDays(-1)   // Se establece una fecha pasada para invalidarla
                };
                Response.Cookies.Add(cookie);
            }
            catch { }

            return RedirectToAction("Index", "Authentication");// Redirige nuevamente al login
        }
    }
}