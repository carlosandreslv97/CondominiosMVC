using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using CondominiosMVC.Models;
using CondominiosMVC.Permisos;
using DataModels;

namespace CondominiosMVC.Controllers
{
    // Acá validamos que exista una sesión activa antes de acceder al controlador
    [ValidarSession]
    public class CasasController : Controller
    {
        private const string ConnectionName = "MyDatabase";// Aca creamos la conexión a la base de datos usando el connection string "MyDatabase"

        [HttpGet]
        public ActionResult Index()
        {
            if (!EsEmpleado())// Solo empleados pueden acceder
                return RedirectToAction("Consultar", "Cobros");

            try
            {
                using (var db = new PviProyectoFinalDB(ConnectionName))// Consulta las casas junto con el propietario usando el procedimiento almacenado, se proyecta a una lista de CasaModel y se ordena por nombre para mostrar en la vista.
                {
                    var casas = db.SpCasasConsultarConPersona() // Consulta las casas junto con el propietario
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
                        .ToList();// Ordena por nombre

                    return View(casas);
                }
            }
            catch
            {
                return View(new List<CasaModel>());// En caso de error se muestra una lista vacía
            }
        }
        // este formulario permite crear y editar casas.
        [HttpGet]
        public ActionResult Guardar(int? id)
        {
            if (!EsEmpleado())
                return RedirectToAction("Consultar", "Cobros");// Solo empleados pueden acceder

            try
            {
                using (var db = new PviProyectoFinalDB(ConnectionName))// Si no se proporciona un id se asume que es para crear una nueva casa, si se proporciona un id se consulta la casa para editarla, se validan el estado y los cobros pendientes antes de permitir editar o inactivar.
                {
                    if (!id.HasValue) // Crear nueva casa, se carga un viewmodel vacío para mostrar el formulario de creación.
                    {
                        var vm = new CasaFormViewModel
                        {
                            Titulo = "Crear casa",
                            Estado = true,
                            EsEdicion = false,
                            PuedeInactivar = false
                        };
                        LoadDuenos(db, vm, null); // Cargar lista de dueños para el dropdown en el formulario de creación, no se selecciona ningún dueño por defecto.
                        return View(vm);
                    }

                    var casa = db.SpCasasConsultarPorId(id.Value).FirstOrDefault();   // Editar casa existente, se consulta por id para cargar los datos en el formulario.
                    if (casa == null)
                        return RedirectToAction("Index");

                    if (!casa.Estado)// Validaciones de estado e historial de cobros pendientes antes de permitir editar o inactivar
                        return RedirectToAction("Mensaje", new { tipo = "inactiva" });

                    if (TieneCobrosPendientes(db, casa.Id_casa))
                        return RedirectToAction("Mensaje", new { tipo = "pendientes" });

                    var vmEdit = new CasaFormViewModel  // Cargar datos de la casa en el viewmodel para mostar en el formulario.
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

                    LoadDuenos(db, vmEdit, casa.Id_persona);// Cargar lista de dueños para el dropdown en el formulario de edición, se selecciona el dueño actual de la casa.
                    return View(vmEdit);
                }
            }
            catch
            {
                return RedirectToAction("Index");
            }
        }
        // guardar tanto para creación como edicion, con validadaciones de datos.
        [HttpPost]
        public ActionResult Guardar(CasaFormViewModel model)
        {
            if (!EsEmpleado())
                return RedirectToAction("Consultar", "Cobros");// Solo empleados pueden acceder

            try
            {
                using (var db = new PviProyectoFinalDB(ConnectionName))
                {
                    var esEdicion = model.IdCasa != 0; // Determina si es edición o creación según si IdCasa tiene valor, para aplicar logica diferente en cada caso
                    LoadDuenos(db, model, model.IdPersona);// Recarga lista de dueños para el dropdown

                    if (!esEdicion) // crear nueva casa, se validan los datos y se inserta la nueva casa en la base de datos utilizando el procedimiento almacenado.
                    {
                        model.Titulo = "Crear casa";
                        model.EsEdicion = false;
                        model.PuedeInactivar = false;

                        if (!ModelState.IsValid) // Validaciones de datos, si no son validos se regresa al formulario.
                            return View(model);
                        // Validar nombre duplicado solo al crear, no se puede cambiar el nombre en edicion.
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
                            // Calcular precio según la logica dada y guardar la nueva casa en la base de datos.
                            var precioCalculado = CalcularPrecioCasa(
                                model.FechaConstruccion.Value,
                                model.MetrosCuadrados,
                                model.NumeroHabitaciones,
                                model.NumeroBanos);
                            // Insertar en base de datos usando el procedimiento almacenado, se pasan los datos del formulario y el precio calculado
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
                    //  editar casa existente, se validan los datos y se actualiza la casa en la base de datos utilzando el proceimiento almancenado.
                    model.Titulo = "Modificar casa";
                    model.EsEdicion = true;

                    var casaDb = db.SpCasasConsultarPorId(model.IdCasa).FirstOrDefault();// Se consulta la casa en base de datos para validar su estado y cobros pendientes antes de permitir editar o inactivar, además de cargar los datos que no se pueden editar como el nombre, metros cuadrados, precio, fecha de construcción y dueño.
                    if (casaDb == null)
                        return RedirectToAction("Index");

                    if (!casaDb.Estado)
                        return RedirectToAction("Mensaje", new { tipo = "inactiva" });// Validaciones de estado e historial de cobros pendientes antes de permitir editar o inactivar

                    if (TieneCobrosPendientes(db, casaDb.Id_casa))
                        return RedirectToAction("Mensaje", new { tipo = "pendientes" });
                    // Validaciones de datos, si no son validos se regresa al formulario.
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
                        // Calcular precio según la logica dada y actualizar la casa en la base de datos.
                        var precioCalculado = CalcularPrecioCasa(
                            casaDb.Fecha_construccion,
                            casaDb.Metros_cuadrados,
                            model.NumeroHabitaciones,
                            model.NumeroBanos);
                        // Actualizar en base de datos usando el procedimiento alamacenado, se pasan los datos del formulario y el precio calculado.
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
        // inactivar casa, se valida que la casa exista, que esté activa y que no tenga cobros pendientes antes de permitir inactivar.
        [HttpGet]
        public ActionResult Inactivar(int id)
        {
            if (!EsEmpleado())
                return RedirectToAction("Consultar", "Cobros");// Solo empleados pueden acceder

            try
            {
                using (var db = new PviProyectoFinalDB(ConnectionName))
                {
                    var casa = db.SpCasasConsultarPorId(id).FirstOrDefault(); // consultar casa por id para validar sus estado y cobros pendientes antes de permitir inactivar.
                    if (casa == null)
                        return RedirectToAction("Index"); // si no existe se regresa al estado iniacial

                    if (!casa.Estado)
                        return RedirectToAction("Mensaje", new { tipo = "inactiva" });  // si la casa ya esta inactiva se muestra mensaje indicando que no se puede inactivar

                    if (TieneCobrosPendientes(db, casa.Id_casa))
                        return RedirectToAction("Mensaje", new { tipo = "pendientes" }); // si la casa tiene cobros pendientes se muestra mensaje indicando que no se puede inactivar.

                    try
                    {
                        db.SpCasasInactivar(id).ToList();  // Inactivar casa usando el procedimiento almacenado, se pasa el id de la casa a inactivar.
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
        // este metodo se encarga de mostrar mensajes de validación usando el mismo view pero con diferente mensaje segun el tipo.
        [HttpGet]
        public ActionResult Mensaje(string tipo)
        {
            if (!EsEmpleado())
                return RedirectToAction("Consultar", "Cobros");// Solo empleados pueden acceder

            ViewBag.Tipo = (tipo ?? "").Trim().ToLowerInvariant();// Se asigna el tipo a ViewBag para mostrar el mensaje correspondiente en la vista, se normaliza el valor para evitar problemas con mayúsculas o espacios.
            return View();
        }

        [HttpGet]
        public ActionResult Resultado(string tipo)
        {
            if (!EsEmpleado())
                return RedirectToAction("Consultar", "Cobros");// Solo empleados pueden acceder

            ViewBag.Tipo = (tipo ?? "").Trim().ToLowerInvariant();// Se asigna el tipo a ViewBag para mostrar el mensaje correspondiente en la vista, se normaliza el valor para evitar problemas con mayúsculas o espacios.
            return View();
        }

        [HttpPost]
        public JsonResult Duenos()// este metodo se encarga de cargar la lista de dueños para el dropdown en el formulario, se consulta la base de datos y se devuelve un json con el id y nombre de cada dueño.
        {
            try
            {
                using (var db = new PviProyectoFinalDB(ConnectionName))// Consulta la lista de personas para cargar el dropdown de dueños, se proyecta a una lista de objetos con id y value para mostrar en el dropdown.
                {
                    var lista = db.SpPersonasConsultarParaCasas()// Consulta la lista de personas para cargar el dropdown de dueños
                        .Select(p => new { id = p.Id_persona, value = p.Nombre_completo })
                        .OrderBy(p => p.value)
                        .ToList();

                    return Json(lista);
                }
            }
            catch
            {
                return Json(new List<object>());// En caso de error se devuelve una lista vacía
            }
        }
        // este metodo se encarga de calcular el precio de la casa segun la logica.
        private static decimal CalcularPrecioCasa(// Calculo del precio de la casa según la lógica dada, se determina el valor base según el año de construcción y se suman los incrementos por habitaciones, baños y metros cuadrados.
            DateTime fechaConstruccion,
            decimal metrosCuadrados,
            int numeroHabitaciones,
            int numeroBanos)
        {
            int anno = fechaConstruccion.Year;
            // determinar valor base según el año de construcción, se asigna un valor base dependiendo del rango de años en el que se encuentre la construcción de la casa.
            decimal valorBase;
            if (anno >= 1970 && anno <= 1989) valorBase = 20_000_000m;
            else if (anno >= 1990 && anno <= 2009) valorBase = 30_000_000m;
            else if (anno >= 2010 && anno <= 2029) valorBase = 40_000_000m;
            else valorBase = 30_000_000m;
            // calculo del precio sumando el valor base más los incrementos por habitaciones, banos y metros cuadrados
            return valorBase
                + (numeroHabitaciones * 2_000_000m)
                + (numeroBanos * 500_000m)
                + (metrosCuadrados * 512m);
        }
        // este metodo se encarga de validar si el usuario es empleado, se verifica la sesión para determinarlo
        private bool EsEmpleado()
            => Session["esEmpleado"] != null && (bool)Session["esEmpleado"];
        // este metodo se encarga de validar si la casa tiene cobros pendientes.
        private static bool TieneCobrosPendientes(PviProyectoFinalDB db, int idCasa)
            => db.SpCasasValidarPendientes(idCasa).FirstOrDefault()?.Tiene_pendientes == 1;
        // este metodo se encarga de cargar la lista de dueños para el dropdown en el formulario, se consulta la base de datos.
        private static void LoadDuenos(PviProyectoFinalDB db, CasaFormViewModel vm, int? selectedIdPersona)
        {
            var duenos = db.SpPersonasConsultarParaCasas()
                .Select(x => new { IdPersona = x.Id_persona, Nombre = x.Nombre_completo })
                .ToList();// Consulta la lista de personas para cargar el dropdown de dueños.

            vm.Duenos = new SelectList(duenos, "IdPersona", "Nombre", selectedIdPersona);// carga la lista de dueños en el viewmodel para mostrar el dropdown en el formulario.
        }
    }
}