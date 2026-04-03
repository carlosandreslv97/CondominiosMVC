using System;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using DataModels;

namespace CondominiosMVC.Controllers
{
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
            {
                email = (email ?? string.Empty).Trim();
                clave = (clave ?? string.Empty).Trim();

                if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(clave))
                {
                    ViewBag.Mensaje = "Debe ingresar el email y la clave.";
                    return View();
                }

                using (var db = new PviProyectoFinalDB("MyDatabase"))
                {
                    var result = db.SpPersonaAuthenticate(email, clave).FirstOrDefault();

                    if (result != null)
                    {
                        Session["idPersona"] = result.IdPersona;
                        Session["nombreCompleto"] = result.NombreCompleto;
                        Session["esEmpleado"] = (result.EsEmpleado ?? false);

                        return RedirectToAction("Consultar", "Cobros");
                    }
                }

                ViewBag.Mensaje = "Usuario o clave incorrectos, o el usuario no está activo.";
                return View();
            }
            catch
            {
                ViewBag.Mensaje = "Ocurrió un error durante la autenticación.";
                return View();
            }
        }
        public ActionResult CerrarSesion()
        {
            try
            {
                Session.Clear();
                Session.Abandon();

                var cookie = new HttpCookie("ASP.NET_SessionId", "")
                {
                    Expires = DateTime.UtcNow.AddDays(-1)
                };
                Response.Cookies.Add(cookie);
            }
            catch { }

            return RedirectToAction("Index", "Authentication");
        }
    }
}