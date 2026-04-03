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
    public class CasasController : Controller
    {
        private const string ConnectionName = "MyDatabase";

        [HttpGet]
        public ActionResult Index()
        {
            if (!EsEmpleado())
                return RedirectToAction("Consultar", "Cobros");

            try
            {
                using (var db = new PviProyectoFinalDB(ConnectionName))
                {
                    var casas = db.SpCasasConsultarConPersona()
                        .Select(x => new CasaModel
                        {
                            IdCasa = x.Id_casa,
                            NombreCasa = x.Nombre_casa,
                            MetrosCuadrados = x.Metros_cuadrados,
                            NumeroHabitaciones = x.Numero_habitaciones,
                            NumeroBanos = x.Numero_banos,
                            Precio = x.Precio,
                            IdPersona = x.Id_persona,
                            Propietario = x.Propietario,
                            FechaConstruccion = x.Fecha_construccion,
                            Estado = x.Estado
                        })
                        .OrderBy(x => x.NombreCasa)
                        .ToList();

                    return View(casas);
                }
            }
            catch
            {
                return View(new List<CasaModel>());
            }
        }

        [HttpGet]
        public ActionResult Guardar(int? id)
        {
            if (!EsEmpleado())
                return RedirectToAction("Consultar", "Cobros");

            try
            {
                using (var db = new PviProyectoFinalDB(ConnectionName))
                {
                    if (!id.HasValue)
                    {
                        var vm = new CasaFormViewModel
                        {
                            Titulo = "Crear casa",
                            Estado = true,
                            EsEdicion = false,
                            PuedeInactivar = false
                        };
                        LoadDuenos(db, vm, null);
                        return View(vm);
                    }

                    var casa = db.SpCasasConsultarPorId(id.Value).FirstOrDefault();
                    if (casa == null)
                        return RedirectToAction("Index");

                    if (!casa.Estado)
                        return RedirectToAction("Mensaje", new { tipo = "inactiva" });

                    if (TieneCobrosPendientes(db, casa.Id_casa))
                        return RedirectToAction("Mensaje", new { tipo = "pendientes" });

                    var vmEdit = new CasaFormViewModel
                    {
                        IdCasa = casa.Id_casa,
                        NombreCasa = casa.Nombre_casa,
                        MetrosCuadrados = casa.Metros_cuadrados,
                        NumeroHabitaciones = casa.Numero_habitaciones,
                        NumeroBanos = casa.Numero_banos,
                        Precio = casa.Precio,
                        IdPersona = casa.Id_persona,
                        FechaConstruccion = casa.Fecha_construccion,
                        Estado = casa.Estado,
                        Titulo = "Modificar casa",
                        EsEdicion = true,
                        PuedeInactivar = true
                    };

                    LoadDuenos(db, vmEdit, casa.Id_persona);
                    return View(vmEdit);
                }
            }
            catch
            {
                return RedirectToAction("Index");
            }
        }

        [HttpPost]
        public ActionResult Guardar(CasaFormViewModel model)
        {
            if (!EsEmpleado())
                return RedirectToAction("Consultar", "Cobros");

            try
            {
                using (var db = new PviProyectoFinalDB(ConnectionName))
                {
                    var esEdicion = model.IdCasa != 0;
                    LoadDuenos(db, model, model.IdPersona);

                    if (!esEdicion)
                    {
                        model.Titulo = "Crear casa";
                        model.EsEdicion = false;
                        model.PuedeInactivar = false;

                        if (!ModelState.IsValid)
                            return View(model);

                        var nombre = (model.NombreCasa ?? "").Trim();
                        var esDuplicado = db.SpCasasValidarNombreDuplicado(nombre)
                            .FirstOrDefault()?.Es_duplicado == 1;

                        if (esDuplicado)
                        {
                            ModelState.AddModelError(nameof(model.NombreCasa), "El nombre de la casa ya existe.");
                            return View(model);
                        }

                        try
                        {
                            var precioCalculado = CalcularPrecioCasa(
                                model.FechaConstruccion.Value,
                                model.MetrosCuadrados,
                                model.NumeroHabitaciones,
                                model.NumeroBanos);

                            db.SpCasasInsertar(
                                nombre,
                                (int)model.MetrosCuadrados,
                                model.NumeroHabitaciones,
                                model.NumeroBanos,
                                precioCalculado,
                                model.IdPersona.Value,
                                model.FechaConstruccion.Value,
                                true).ToList();

                            return RedirectToAction("Resultado", new { tipo = "crear" });
                        }
                        catch
                        {
                            model.Mensaje = "No se han guardado los datos.";
                            return View(model);
                        }
                    }

                    model.Titulo = "Modificar casa";
                    model.EsEdicion = true;

                    var casaDb = db.SpCasasConsultarPorId(model.IdCasa).FirstOrDefault();
                    if (casaDb == null)
                        return RedirectToAction("Index");

                    if (!casaDb.Estado)
                        return RedirectToAction("Mensaje", new { tipo = "inactiva" });

                    if (TieneCobrosPendientes(db, casaDb.Id_casa))
                        return RedirectToAction("Mensaje", new { tipo = "pendientes" });

                    if (model.NumeroHabitaciones < 1 || model.NumeroHabitaciones > 8)
                        ModelState.AddModelError(nameof(model.NumeroHabitaciones), "Habitaciones debe ser entre 1 y 8.");

                    if (model.NumeroBanos < 1 || model.NumeroBanos > 4)
                        ModelState.AddModelError(nameof(model.NumeroBanos), "Baños debe ser entre 1 y 4.");

                    if (!ModelState.IsValid)
                    {
                        model.NombreCasa = casaDb.Nombre_casa;
                        model.MetrosCuadrados = casaDb.Metros_cuadrados;
                        model.Precio = casaDb.Precio;
                        model.IdPersona = casaDb.Id_persona;
                        model.FechaConstruccion = casaDb.Fecha_construccion;
                        model.Estado = casaDb.Estado;
                        model.PuedeInactivar = true;
                        return View(model);
                    }

                    try
                    {
                        var precioCalculado = CalcularPrecioCasa(
                            casaDb.Fecha_construccion,
                            casaDb.Metros_cuadrados,
                            model.NumeroHabitaciones,
                            model.NumeroBanos);

                        db.SpCasasActualizar(
                            casaDb.Id_casa,
                            casaDb.Metros_cuadrados,
                            model.NumeroHabitaciones,
                            model.NumeroBanos,
                            precioCalculado,
                            casaDb.Id_persona,
                            casaDb.Fecha_construccion,
                            casaDb.Estado);

                        return RedirectToAction("Resultado", new { tipo = "editar" });
                    }
                    catch
                    {
                        model.Mensaje = "No se han guardado los datos.";
                        model.NombreCasa = casaDb.Nombre_casa;
                        model.MetrosCuadrados = casaDb.Metros_cuadrados;
                        model.Precio = casaDb.Precio;
                        model.IdPersona = casaDb.Id_persona;
                        model.FechaConstruccion = casaDb.Fecha_construccion;
                        model.Estado = casaDb.Estado;
                        model.PuedeInactivar = true;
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
            if (!EsEmpleado())
                return RedirectToAction("Consultar", "Cobros");

            try
            {
                using (var db = new PviProyectoFinalDB(ConnectionName))
                {
                    var casa = db.SpCasasConsultarPorId(id).FirstOrDefault();
                    if (casa == null)
                        return RedirectToAction("Index");

                    if (!casa.Estado)
                        return RedirectToAction("Mensaje", new { tipo = "inactiva" });

                    if (TieneCobrosPendientes(db, casa.Id_casa))
                        return RedirectToAction("Mensaje", new { tipo = "pendientes" });

                    try
                    {
                        db.SpCasasInactivar(id).ToList();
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
            if (!EsEmpleado())
                return RedirectToAction("Consultar", "Cobros");

            ViewBag.Tipo = (tipo ?? "").Trim().ToLowerInvariant();
            return View();
        }

        [HttpGet]
        public ActionResult Resultado(string tipo)
        {
            if (!EsEmpleado())
                return RedirectToAction("Consultar", "Cobros");

            ViewBag.Tipo = (tipo ?? "").Trim().ToLowerInvariant();
            return View();
        }

        [HttpPost]
        public JsonResult Duenos()
        {
            try
            {
                using (var db = new PviProyectoFinalDB(ConnectionName))
                {
                    var lista = db.SpPersonasConsultarParaCasas()
                        .Select(p => new { id = p.Id_persona, value = p.Nombre_completo })
                        .OrderBy(p => p.value)
                        .ToList();

                    return Json(lista);
                }
            }
            catch
            {
                return Json(new List<object>());
            }
        }

        private static decimal CalcularPrecioCasa(
            DateTime fechaConstruccion,
            decimal metrosCuadrados,
            int numeroHabitaciones,
            int numeroBanos)
        {
            int anno = fechaConstruccion.Year;

            decimal valorBase;
            if (anno >= 1970 && anno <= 1989) valorBase = 20_000_000m;
            else if (anno >= 1990 && anno <= 2009) valorBase = 30_000_000m;
            else if (anno >= 2010 && anno <= 2029) valorBase = 40_000_000m;
            else valorBase = 30_000_000m;

            return valorBase
                + (numeroHabitaciones * 2_000_000m)
                + (numeroBanos * 500_000m)
                + (metrosCuadrados * 512m);
        }

        private bool EsEmpleado()
            => Session["esEmpleado"] != null && (bool)Session["esEmpleado"];

        private static bool TieneCobrosPendientes(PviProyectoFinalDB db, int idCasa)
            => db.SpCasasValidarPendientes(idCasa).FirstOrDefault()?.Tiene_pendientes == 1;

        private static void LoadDuenos(PviProyectoFinalDB db, CasaFormViewModel vm, int? selectedIdPersona)
        {
            var duenos = db.SpPersonasConsultarParaCasas()
                .Select(x => new { IdPersona = x.Id_persona, Nombre = x.Nombre_completo })
                .ToList();

            vm.Duenos = new SelectList(duenos, "IdPersona", "Nombre", selectedIdPersona);
        }
    }
}