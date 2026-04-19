using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using CondominiosMVC.Models;
using CondominiosMVC.Permisos;
using DataModels;

namespace CondominiosMVC.Controllers
{
    [ValidarSession]
    public class ServiciosController : Controller
    {
        private const string ConnectionName = "MyDatabase";

        [HttpGet]
        public ActionResult Index()//Consultar
        {
            if (!EsEmpleado()) return RedirectToAction("Consultar", "Cobros");

            try
            {//Consultar con categoría para mostrar el nombre de la categoría en la lista
                using (var db = new PviProyectoFinalDB(ConnectionName))
                {
                    var servicios = db.SpServiciosConsultarConCategoria()// SpServiciosConsultar() para no mostrar el nombre de la categoría
                        .Select(x => new ServicioModel//ServicioModel para mostrar el nombre de la categoría en la lista
                        {
                            IdServicio = x.Id_servicio,
                            NombreServicio = x.Nombre_servicio,
                            Descripcion = x.Descripcion,
                            Precio = x.Precio,
                            IdCategoria = x.Id_categoria,
                            NombreCategoria = x.Nombre_categoria,
                            Estado = x.Estado
                        })
                        .OrderBy(x => x.NombreServicio)
                        .ToList();

                    return View(servicios);//View(servicios) para mostrar el nombre de la categoría en la lista
                }
            }
            catch
            {
                return View(new List<ServicioModel>());
            }
        }

        [HttpGet]
        public ActionResult Guardar(int? id)//Crear o editar
        {
            if (!EsEmpleado()) return RedirectToAction("Consultar", "Cobros");//Si no es empleado, redirige a la consulta de cobros

            try
            {
                using (var db = new PviProyectoFinalDB(ConnectionName))//Usar la consulta con categoría para mostrar el nombre de la categoría en el formulario
                {
                    if (!id.HasValue)//Si no se proporciona un id, se asume que es para crear un nuevo servicio
                    {
                        var vm = new ServicioFormViewModel//ServicioFormViewModel para mostrar el nombre de la categoría en el formulario
                        {
                            Titulo = "Crear servicio",
                            EsEdicion = false,
                            Estado = true
                        };
                        LoadCategorias(db, vm, null);
                        return View(vm);
                    }

                    var s = db.SpServiciosConsultarPorId(id.Value).FirstOrDefault();//Consultar por id para editar, no se muestra el nombre de la categoría en el formulario, solo se carga la lista de categorías para seleccionar
                    if (s == null) return RedirectToAction("Index");

                    if (!s.Estado)//Si el servicio está inactivo, no se puede editar, redirige a un mensaje indicando que el servicio está inactivo
                        return RedirectToAction("Mensaje", new { tipo = "inactiva" });

                    if (TieneCobrosPendientesPorServicio(db, s.IdServicio))//Si el servicio tiene cobros pendientes, no se puede editar, redirige a un mensaje indicando que el servicio tiene cobros pendientes
                        return RedirectToAction("Mensaje", new { tipo = "pendientes" });

                    var vmEdit = new ServicioFormViewModel//ServicioFormViewModel para mostrar el nombre de la categoría en el formulario
                    {
                        IdServicio = s.IdServicio,
                        Nombre = s.Nombre,
                        Descripcion = s.Descripcion,
                        Precio = s.Precio,
                        IdCategoria = s.IdCategoria,
                        Estado = s.Estado,
                        Titulo = "Modificar servicio",
                        EsEdicion = true
                    };

                    LoadCategorias(db, vmEdit, s.IdCategoria);//Cargar la lista de categorías para mostrar el nombre de la categoría en el formulario
                    return View(vmEdit);
                }
            }
            catch
            {
                return RedirectToAction("Index");
            }
        }

        [HttpPost]
        public ActionResult Guardar(ServicioFormViewModel model)
        {
            if (!EsEmpleado()) return RedirectToAction("Consultar", "Cobros");

            try
            {
                using (var db = new PviProyectoFinalDB(ConnectionName))//Usar la consulta con categoría para mostrar el nombre de la categoría en el formulario
                {
                    var esEdicion = model.IdServicio != 0;
                    model.EsEdicion = esEdicion;
                    model.Titulo = esEdicion ? "Modificar servicio" : "Crear servicio";

                    LoadCategorias(db, model, model.IdCategoria);//Cargar la lista de categorías para mostrar el nombre de la categoría en el formulario

                    if (!model.IdCategoria.HasValue || model.IdCategoria.Value <= 0)//Validar que se haya seleccionado una categoría, si no se selecciona, agregar un error al modelo indicando que se debe seleccionar una categoría
                        ModelState.AddModelError(nameof(model.IdCategoria), "Debe seleccionar una categoría.");

                    if (!ModelState.IsValid)
                        return View(model);
                    // Validar que no exista otro servicio con el mismo nombre y categoría, si es edición, excluir el servicio actual de la validación, si se encuentra un duplicado, agregar un error al modelo indicando que no puede existir el mismo nombre con la misma categoría
                    try
                    {
                        if (!esEdicion)
                        {
                            var nombre = (model.Nombre ?? "").Trim();
                            var esDuplicado = db.SpServiciosValidarNombreDuplicado(nombre, model.IdCategoria.Value, 0)//SpServiciosValidarNombreDuplicado para validar el nombre duplicado, se pasa 0 para indicar que es una creación y no se excluye ningún id de servicio
                                .FirstOrDefault()?.Es_duplicado == 1;

                            if (esDuplicado)
                            {
                                model.Mensaje = "No puede existir el mismo nombre con la misma categoría.";
                                return View(model);
                            }

                            db.SpServiciosInsertar(//SpServiciosInsertar para crear un nuevo servicio
                                model.Nombre.Trim(),
                                model.Descripcion.Trim(),
                                model.Precio,
                                model.IdCategoria.Value,
                                true).ToList();

                            return RedirectToAction("Resultado", new { tipo = "crear" });
                        }

                        var actual = db.SpServiciosConsultarPorId(model.IdServicio).FirstOrDefault();//Consultar por id para editar, no se muestra el nombre de la categoría en el formulario, solo se carga la lista de categorías para seleccionar
                        if (actual == null) return RedirectToAction("Index");

                        if (!actual.Estado)//Si el servicio está inactivo, no se puede editar, redirige a un mensaje indicando que el servicio está inactivo
                            return RedirectToAction("Mensaje", new { tipo = "inactiva" });

                        if (TieneCobrosPendientesPorServicio(db, actual.IdServicio))//Si el servicio tiene cobros pendientes, no se puede editar, redirige a un mensaje indicando que el servicio tiene cobros pendientes
                            return RedirectToAction("Mensaje", new { tipo = "pendientes" });

                        model.Nombre = actual.Nombre;

                        var esDuplicadoEd = db.SpServiciosValidarNombreDuplicado(//SpServiciosValidarNombreDuplicado para validar el nombre duplicado, se pasa el id del servicio actual para excluirlo de la validación
                                (actual.Nombre ?? "").Trim(), model.IdCategoria.Value, model.IdServicio)
                            .FirstOrDefault()?.Es_duplicado == 1;

                        if (esDuplicadoEd)//Si se encuentra un duplicado, agregar un error al modelo indicando que no puede existir el mismo nombre con la misma categoría
                        {
                            model.Mensaje = "No puede existir el mismo nombre con la misma categoría.";
                            return View(model);
                        }

                        db.SpServiciosActualizar(//SpServiciosActualizar para editar un servicio existente
                            model.IdServicio,
                            actual.Nombre,
                            model.Descripcion.Trim(),
                            model.Precio,
                            model.IdCategoria.Value,
                            true).ToList();

                        return RedirectToAction("Resultado", new { tipo = "editar" });
                    }
                    catch
                    {
                        model.Mensaje = "No se han guardado los datos.";
                        return View(model);
                    }
                }
            }
            catch
            {
                model.Mensaje = "No se han guardado los datos.";
                return View(model);
            }
        }

        [HttpGet]
        public ActionResult Inactivar(int id)//Inactivar un servicio, no se elimina de la base de datos, solo se cambia su estado a inactivo para que no se muestre en la lista de servicios disponibles al momento de crear o editar un cobro
        {
            if (!EsEmpleado()) return RedirectToAction("Consultar", "Cobros");

            try
            {//Consultar por id para inactivar, no se muestra el nombre de la categoría en el formulario, solo se carga la lista de categorías para seleccionar
                using (var db = new PviProyectoFinalDB(ConnectionName))
                {
                    var s = db.SpServiciosConsultarPorId(id).FirstOrDefault();//Consultar por id para inactivar, no se muestra el nombre de la categoría en el formulario, solo se carga la lista de categorías para seleccionar
                    if (s == null) return RedirectToAction("Index");

                    if (!s.Estado)
                        return RedirectToAction("Mensaje", new { tipo = "inactiva" });//Si el servicio ya está inactivo, redirige a un mensaje indicando que el servicio ya está inactivo

                    if (TieneCobrosPendientesPorServicio(db, s.IdServicio))
                        return RedirectToAction("Mensaje", new { tipo = "pendientes" });//Si el servicio tiene cobros pendientes, no se puede inactivar, redirige a un mensaje indicando que el servicio tiene cobros pendientes

                    try
                    {
                        db.SpServiciosInactivar(id).ToList();//SpServiciosInactivar para inactivar un servicio existente
                        return RedirectToAction("Resultado", new { tipo = "inactivar" });
                    }
                    catch
                    {
                        return RedirectToAction("Index");//En caso de error al inactivar, redirige a la lista de servicios
                    }
                }
            }
            catch
            {
                return RedirectToAction("Index");
            }
        }

        [HttpGet]
        public ActionResult Mensaje(string tipo)//Mensaje para mostrar diferentes mensajes dependiendo del tipo
        {
            if (!EsEmpleado()) return RedirectToAction("Consultar", "Cobros");
            ViewBag.Tipo = (tipo ?? "").Trim().ToLowerInvariant();
            return View();
        }

        [HttpGet]
        public ActionResult Resultado(string tipo)//Mensaje para mostrar diferentes mensajes dependiendo del tipo
        {
            if (!EsEmpleado()) return RedirectToAction("Consultar", "Cobros");
            ViewBag.Tipo = (tipo ?? "").Trim().ToLowerInvariant();
            return View();
        }

        [HttpPost]
        public JsonResult Categorias()//Obtener la lista de categorías para mostrar en el formulario
        {
            try
            {
                using (var db = new PviProyectoFinalDB(ConnectionName))
                {
                    var lista = db.SpCategoriasConsultar()
                        .Select(c => new { id = c.Id_categoria, value = c.Nombre })
                        .OrderBy(c => c.value)
                        .ToList();

                    return Json(lista);
                }
            }
            catch
            {
                return Json(new List<object>());//En caso de error, se devuelve una lista vacía
            }
        }

        private bool EsEmpleado()//Verificar si el usuario es un empleado
            => Session["esEmpleado"] != null && (bool)Session["esEmpleado"];

        private static bool TieneCobrosPendientesPorServicio(PviProyectoFinalDB db, int idServicio)//Verificar si el servicio tiene cobros pendientes
            => db.SpServiciosValidarPendientes(idServicio).FirstOrDefault()?.Tiene_pendientes == 1;

        private static void LoadCategorias(PviProyectoFinalDB db, ServicioFormViewModel vm, int? selectedId)//Cargar la lista de categorías para el formulario
        {
            var cats = db.SpCategoriasConsultar()
                .Select(x => new { IdCategoria = x.Id_categoria, Nombre = x.Nombre })
                .ToList();

            vm.Categorias = new SelectList(cats, "IdCategoria", "Nombre", selectedId);
        }
    }
}