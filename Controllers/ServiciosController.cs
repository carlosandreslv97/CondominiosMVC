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
        public ActionResult Index()
        {
            if (!EsEmpleado()) return RedirectToAction("Consultar", "Cobros");

            try
            {
                using (var db = new PviProyectoFinalDB(ConnectionName))
                {
                    var servicios = db.SpServiciosConsultarConCategoria()
                        .Select(x => new ServicioModel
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

                    return View(servicios);
                }
            }
            catch
            {
                return View(new List<ServicioModel>());
            }
        }

        [HttpGet]
        public ActionResult Guardar(int? id)
        {
            if (!EsEmpleado()) return RedirectToAction("Consultar", "Cobros");

            try
            {
                using (var db = new PviProyectoFinalDB(ConnectionName))
                {
                    if (!id.HasValue)
                    {
                        var vm = new ServicioFormViewModel
                        {
                            Titulo = "Crear servicio",
                            EsEdicion = false,
                            Estado = true
                        };
                        LoadCategorias(db, vm, null);
                        return View(vm);
                    }

                    var s = db.SpServiciosConsultarPorId(id.Value).FirstOrDefault();
                    if (s == null) return RedirectToAction("Index");

                    if (!s.Estado)
                        return RedirectToAction("Mensaje", new { tipo = "inactiva" });

                    if (TieneCobrosPendientesPorServicio(db, s.IdServicio))
                        return RedirectToAction("Mensaje", new { tipo = "pendientes" });

                    var vmEdit = new ServicioFormViewModel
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

                    LoadCategorias(db, vmEdit, s.IdCategoria);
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
                using (var db = new PviProyectoFinalDB(ConnectionName))
                {
                    var esEdicion = model.IdServicio != 0;
                    model.EsEdicion = esEdicion;
                    model.Titulo = esEdicion ? "Modificar servicio" : "Crear servicio";

                    LoadCategorias(db, model, model.IdCategoria);

                    if (!model.IdCategoria.HasValue || model.IdCategoria.Value <= 0)
                        ModelState.AddModelError(nameof(model.IdCategoria), "Debe seleccionar una categoría.");

                    if (!ModelState.IsValid)
                        return View(model);

                    try
                    {
                        if (!esEdicion)
                        {
                            var nombre = (model.Nombre ?? "").Trim();
                            var esDuplicado = db.SpServiciosValidarNombreDuplicado(nombre, model.IdCategoria.Value, 0)
                                .FirstOrDefault()?.Es_duplicado == 1;

                            if (esDuplicado)
                            {
                                model.Mensaje = "No puede existir el mismo nombre con la misma categoría.";
                                return View(model);
                            }

                            db.SpServiciosInsertar(
                                model.Nombre.Trim(),
                                model.Descripcion.Trim(),
                                model.Precio,
                                model.IdCategoria.Value,
                                true).ToList();

                            return RedirectToAction("Resultado", new { tipo = "crear" });
                        }

                        var actual = db.SpServiciosConsultarPorId(model.IdServicio).FirstOrDefault();
                        if (actual == null) return RedirectToAction("Index");

                        if (!actual.Estado)
                            return RedirectToAction("Mensaje", new { tipo = "inactiva" });

                        if (TieneCobrosPendientesPorServicio(db, actual.IdServicio))
                            return RedirectToAction("Mensaje", new { tipo = "pendientes" });

                        model.Nombre = actual.Nombre;

                        var esDuplicadoEd = db.SpServiciosValidarNombreDuplicado(
                                (actual.Nombre ?? "").Trim(), model.IdCategoria.Value, model.IdServicio)
                            .FirstOrDefault()?.Es_duplicado == 1;

                        if (esDuplicadoEd)
                        {
                            model.Mensaje = "No puede existir el mismo nombre con la misma categoría.";
                            return View(model);
                        }

                        db.SpServiciosActualizar(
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
        public ActionResult Inactivar(int id)
        {
            if (!EsEmpleado()) return RedirectToAction("Consultar", "Cobros");

            try
            {
                using (var db = new PviProyectoFinalDB(ConnectionName))
                {
                    var s = db.SpServiciosConsultarPorId(id).FirstOrDefault();
                    if (s == null) return RedirectToAction("Index");

                    if (!s.Estado)
                        return RedirectToAction("Mensaje", new { tipo = "inactiva" });

                    if (TieneCobrosPendientesPorServicio(db, s.IdServicio))
                        return RedirectToAction("Mensaje", new { tipo = "pendientes" });

                    try
                    {
                        db.SpServiciosInactivar(id).ToList();
                        return RedirectToAction("Resultado", new { tipo = "inactivar" });
                    }
                    catch
                    {
                        return RedirectToAction("Index");
                    }
                }
            }
            catch
            {
                return RedirectToAction("Index");
            }
        }

        [HttpGet]
        public ActionResult Mensaje(string tipo)
        {
            if (!EsEmpleado()) return RedirectToAction("Consultar", "Cobros");
            ViewBag.Tipo = (tipo ?? "").Trim().ToLowerInvariant();
            return View();
        }

        [HttpGet]
        public ActionResult Resultado(string tipo)
        {
            if (!EsEmpleado()) return RedirectToAction("Consultar", "Cobros");
            ViewBag.Tipo = (tipo ?? "").Trim().ToLowerInvariant();
            return View();
        }

        [HttpPost]
        public JsonResult Categorias()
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
                return Json(new List<object>());
            }
        }


        private bool EsEmpleado()
            => Session["esEmpleado"] != null && (bool)Session["esEmpleado"];

        private static bool TieneCobrosPendientesPorServicio(PviProyectoFinalDB db, int idServicio)
            => db.SpServiciosValidarPendientes(idServicio).FirstOrDefault()?.Tiene_pendientes == 1;

        private static void LoadCategorias(PviProyectoFinalDB db, ServicioFormViewModel vm, int? selectedId)
        {
            var cats = db.SpCategoriasConsultar()
                .Select(x => new { IdCategoria = x.Id_categoria, Nombre = x.Nombre })
                .ToList();

            vm.Categorias = new SelectList(cats, "IdCategoria", "Nombre", selectedId);
        }
    }
}