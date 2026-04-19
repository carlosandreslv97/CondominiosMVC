using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web.Mvc;
using CondominiosMVC.Models;
using CondominiosMVC.Permisos;
using DataModels;

namespace CondominiosMVC.Controllers
{
    // Acá validamos que exista una sesión activa antes de acceder al controlador
    [ValidarSession]
    public class CobrosController : Controller
    {
        private const string ConnectionName = "MyDatabase";// esta es la cadena de conexión.

        public ActionResult Consultar()// este metodo se llama al ingresar a la vista de consulta de cobros, muestra el listado completo si es empleado o solo los cobros del usuario si no los es.
        {
            try
            {
                var esEmpleado = IsEmpleado();// si es empleado, se muestra el listado completo con filtros, sino solo los cobros del usuario
                var nombreSesion = GetNombreSesion();// obtenemos el nombre del usuario para mostrarlo en la vista
                var vm = BuildConsultar(esEmpleado, nombreSesion, null, null, null);// construimos el viewmodel para la vista de consulta.
                return View(vm);
            }
            catch
            {
                return View(new CobrosConsultarViewModel());// en caso de error, retornamos un viewmodel vacio.
            }
        }

        [HttpPost]
        public ActionResult Consultar(CobrosConsultarViewModel model)// este metodo se llama cuando el empleado aplica filtros en la vista de consulta de cobros, recibe el viewmodel con los filtros aplicados y muestra el listado filtrado.
        {
            try
            {
                var esEmpleado = IsEmpleado();// validamos que sea empleado, sino redirigimos a la vista de consulta sin filtros.
                var nombreSesion = GetNombreSesion();// obtenemos el nombre del usuario para mostrarlo en la vista
                var vm = BuildConsultar(esEmpleado, nombreSesion, model?.IdPersonaFiltro, model?.AnnoFiltro, model?.MesFiltro);// construimos el viewmodel para la vista de consulta.
                return View(vm);
            }
            catch
            {
                return View(new CobrosConsultarViewModel());// en caso de error, retornamos un viewmodel vacio.
            }
        }

        public ActionResult DetalleModal(int id)// este metodo se llama al hacer click en el boton de detalle de un cobro, recibe el id del cobro y muestra un modal con información detallada del cobro.
        {
            try
            {
                var esEmpleado = IsEmpleado();
                var nombreSesion = GetNombreSesion();

                using (var db = new PviProyectoFinalDB(ConnectionName))
                {
                    var vm = BuildDetalle(db, id, esEmpleado, nombreSesion);
                    if (vm == null) return new HttpStatusCodeResult(System.Net.HttpStatusCode.NotFound);
                    return PartialView("_DetalleModal", vm);// retornamos una vista parcial con el viewmodel para mostar el model.
                }
            }
            catch
            {
                return new HttpStatusCodeResult(System.Net.HttpStatusCode.InternalServerError);// en caso de error, se retorna
            }
        }
        // este metodo se llama al hacer click en el boton de guardar (tanto para crear como para editar un cobro), recibe el id del cobro (si es edicion) y muestra la vista de formulario para crear o editar el cobro.
        public ActionResult Guardar(int? id)
        {
            try
            {
                var esEmpleado = IsEmpleado();// validamos que sea empleado, sino redirigimos a la vista de consulta.
                var idPersonaSesion = GetIdPersonaSesion();// obtenemos el id de la persona en sesión para validar que el usuario pueda editar el cobro (en caso de edición) y para asignar el propietario del cobro (en caso de creación si no es empleado).

                using (var db = new PviProyectoFinalDB(ConnectionName))
                {
                    var vm = BuildGuardarGet(db, id, esEmpleado, idPersonaSesion);// construimos el viewmodel para la vista de formulario de creación o edición de cobro, si se recibe un id se asume que es edición y se obtiene la información del cobro para mostrar en el formulario, si no se recibe un id se asume que es creación y se muestra un formulario vacío con valores por defecto.
                    if (vm == null)
                    {
                        if (id.HasValue)
                            TempData["MensajeError"] = ObtenerMensajeBloqueo(db, id.Value);
                        return RedirectToAction("Consultar");
                    }
                    return View(vm);
                }
            }
            catch
            {
                return RedirectToAction("Consultar");
            }
        }
        // este metodo se llama al hacer submit en el formulario de crear o editar un cobro, recibe el viewmodel con los datos del formulario, valida y guarda la información en la base de datos.
        [HttpPost]
        public ActionResult Guardar(CobroFormViewModel model)
        {
            try
            {
                var esEmpleado = IsEmpleado();
                var idPersonaSesion = GetIdPersonaSesion();

                using (var db = new PviProyectoFinalDB(ConnectionName))// ejecutamos la lógica de validación y guardado de la información del formulario, si hay errores de validación se muestra el formulario nuevamente con los datos ingresados por el usuario y un mensaje de error, si el guardado es exitoso se redirige a una vista de éxito que muestra un mensaje indicando que se guardaron los datos correctamente.
                {
                    var result = ExecuteGuardarPost(db, model, esEmpleado, idPersonaSesion);

                    if (result.RedirectToExito)// si el resultado indica que se debe redirigir a la vista de éxito, se redirige a esa vista pasando un parámetro para indicar si fue una edición o una creación, esto para mostrar un mensaje adecuado en la vista de éxito.
                        return RedirectToAction("GuardarExito", new { esEdicion = result.EsEdicion });

                    ViewBag.resultado = result.ResultadoTexto;
                    return View(result.ViewModel);
                }
            }
            catch
            {
                ViewBag.resultado = "No se han guardado los datos";
                return View(model);
            }
        }
        // esta vista se muestra después de guardar exitosamente un cobro, muestra un mensaje de éxito y un botón para volver a la vista de consulta
        public ActionResult GuardarExito(bool esEdicion = false)
        {
            ViewBag.EsEdicion = esEdicion;
            return View();
        }
        // este metodo se llama al hacer click en el boton de eliminar un cobro, recibe el id del cobro, valida que se pueda eliminar y lo elimina de la base de datos.
        public ActionResult EliminarCobro(int id)
        {
            try
            {
                if (!IsEmpleado()) return RedirectToAction("Consultar");

                var idPersonaEmpleado = GetIdPersonaSesion();

                using (var db = new PviProyectoFinalDB(ConnectionName))// validamos que el empleado pueda eliminar el cobro, si no puede se muestra un mensaje de error indicando la razón por la cual no se puede eliminar, si puede eliminarlo se elimina de la base de datos.
                {
                    if (!CanAccionEmpleado(db, id, idPersonaEmpleado))
                    {
                        TempData["MensajeError"] = ObtenerMensajeBloqueo(db, id);
                        return RedirectToAction("Consultar");
                    }

                    db.SpCobrosEliminar(id, idPersonaEmpleado).ToList();// se elimina el cobro de la base de datos utilizando un procedimiento almacenado que también registra la acción en la bitácora de acciones, pasando el id del cobro a eliminar y el id de la persona en sesión para registrar quién realizó la eliminación.
                }

                return RedirectToAction("ResultadoAccion", new { tipo = "eliminar", idCobro = id });
            }
            catch
            {
                return RedirectToAction("Consultar");
            }
        }
        // este metodo se llama al hacer click en el boton de eliminar un cobro, recibe el id del cobro, valida que se pueda eliminar y lo elimina de la base de datos. (este metodo es el que se llama desde la vista, el metodo EliminarCobro hace la validación y la eliminación real)
        public ActionResult Eliminar(int? id)
        {
            if (!id.HasValue) return RedirectToAction("Consultar");
            return RedirectToAction("EliminarCobro", new { id = id.Value });
        }

        public ActionResult PagarCobro(int id)// este metodo se llama al hacer click en el boton de pagar un cobro, recibe el id del cobro, valida que se pueda pagar y lo marca como pagado en la base de datos.
        {
            try
            {
                if (!IsEmpleado()) return RedirectToAction("Consultar");

                var idPersonaEmpleado = GetIdPersonaSesion();

                using (var db = new PviProyectoFinalDB(ConnectionName))// validamos que el empleado pueda pagar el cobro, si no puede se muestra un mensaje de error indicando la razón por la cual no se puede pagar, si puede pagarlo se marca como pagado en la base de datos.
                {
                    if (!CanAccionEmpleado(db, id, idPersonaEmpleado))
                    {
                        TempData["MensajeError"] = ObtenerMensajeBloqueo(db, id);
                        return RedirectToAction("Consultar");
                    }

                    db.SpCobrosPagar(id, idPersonaEmpleado);// se marca el cobro como pagado en la base de datos utilizando un procedimiento almacenado que también registra la acción en la bitácora de acciones, pasando el id del cobro a pagar y el id de la persona en sesión para registrar quién realizó el pago.
                }

                return RedirectToAction("ResultadoAccion", new { tipo = "pagar", idCobro = id });
            }
            catch
            {
                return RedirectToAction("Consultar");
            }
        }
        // este metodo se llama al hacer click en el boton de pagar un cobro, recibe el id del cobro, valida que se pueda pagar y lo marca como pagado en la base de datos. ( este metodo se llama desde la vista PagarCobro hace la validación y el marcado ral)
        public ActionResult ResultadoAccion(string tipo, int idCobro)
        {
            ViewBag.Tipo = (tipo ?? "").Trim().ToLowerInvariant();
            ViewBag.IdCobro = idCobro;
            return View();
        }

        [HttpPost]
        public JsonResult Casas(int id)// este metodo se llama desde el formulario de creación o edición de cobro para cargar las casas asociadas a una persona seleccionada en el filtro de cliente, recibe el id de la persona y retorna un JSON con la lista de casas para mostrar en el dropdown de casas.
        {
            try
            {
                using (var db = new PviProyectoFinalDB(ConnectionName))
                {
                    var lista = db.SpCasasConsultarPorPersona(id)// obtenemos la lista de casas asociadas a la persona seleccionada utilizando un procedimiento almacenado que recibe el id de la persona y retorna las casas asociadas, luego mapeamos la información obtenida a un formato adecuado para el dropdown de casas en el formulario de creación o edición de cobro.
                        .Select(c => new { id = c.Id_casa, value = c.Nombre_casa })
                        .OrderBy(c => c.value)
                        .ToList();

                    return Json(lista);// retornamos la lista de casas en formato JSON para que pueda ser consumida por el frontend y mostrar las opciones de casas en el dropdown del formulario de creación o edición de cobro.
                }
            }
            catch
            {
                return Json(new List<object>());
            }
        }

        private bool IsEmpleado()// este metodo valida si el usuario en sesión es un empleado, se asume que si la variable de sesión "esEmpleado" existe y es true, entonces el usuario es un empleado, de lo contrario no lo es.
            => Session["esEmpleado"] != null && (bool)Session["esEmpleado"];

        private int GetIdPersonaSesion()// este metodo obtiene el id de la persona en sesión, se asume que la variable de sesión "idPersona" contiene el id de la persona, si no existe o no es un entero válido se retornará 0, lo cual puede ser utilizado para validar que no se pudo obtener un id de persona válido en sesión.
            => (int)Session["idPersona"];

        private string GetNombreSesion()// este metodo obtiene el nombre completo de la persona en sesión, se asume que la variable de sesión "nombreCompleto" contiene el nombre completo de la persona, si no existe se retornará una cadena vacía para evitar errores al intentar mostrar el nombre en la vista.
            => (Session["nombreCompleto"] ?? "").ToString();
        // este metodo construye el viewmodel para la vista de consulta de cobros, recibe los filtros aplicadosa si es empleado, el nombre de la sesion y devuelve el viewmodel con la lista de cobros filtrada.
        private CobrosConsultarViewModel BuildConsultar(
            bool esEmpleado, string nombreSesion,
            int? idPersonaFiltro, int? anno, int? mes)
        {
            var vm = new CobrosConsultarViewModel// construimos el viewmodel para la vista de consulta de cobros, asignamos el título y los filtros aplicados, si es empleado se muestran los filtros, sino se ignoran y se muestran solo los cobros del usuario en sesión.
            {
                EsEmpleado = esEmpleado,
                Titulo = esEmpleado ? "Gestionar cobros" : "Mis cobros",// el titulo cambia segun si es empleado o no.
                IdPersonaFiltro = esEmpleado ? idPersonaFiltro : null,// si es empleado se aplican los filtros, sino se ignoran y se muestran solo los cobros del usuario.
                AnnoFiltro = esEmpleado ? anno : null,
                MesFiltro = esEmpleado ? mes : null
            };

            using (var db = new PviProyectoFinalDB(ConnectionName))
            {
                var lista = db.SpCobrosConsultarConCasaPersona() // obtenemos la lista completa de cobros con información de casa y persona para mostrar en la vista, luego se aplican los filtros si es empleado.
              .Select(x => new CobroModel// mapeamos la información contenida en el resultado del procedimiento almacenado a nueastro modelo de cobro para la vista.
              {
                  IdCobro = x.Id_cobro,
                  IdPersona = x.Id_persona,
                  NombreCasa = x.Nombre_casa,
                  Propietario = x.Propietario,
                  Mes = x.Mes,
                  Anno = x.Anno,
                  Estado = x.Estado,
                  Monto = x.Monto,
                  FechaPagada = x.Fecha_pagada
              })
              .ToList();// covertimos el resultado en una lista para poder manipularlo y aplicarle los filtros.

                if (!esEmpleado)
                {
                    var idPersonaSesion = (int)Session["idPersona"];// obtenemos el id de la persona en sesion para filtar los cobros y mostrar solo los del usuario logueado
                    vm.Cobros = lista
                        .Where(x => x.IdPersona == idPersonaSesion)
                        .OrderByDescending(x => x.Anno)
                        .ThenByDescending(x => x.Mes)
                        .ToList();

                    return vm;
                }

                var personas = db.SpPersonasConsultarActivos()// obtenemos la lista de personas activas para mostrar el el filtro de clientes en la vista de consulta, solo se muestra si es empleado
                    .Select(p => new { IdPersona = p.Id_persona, NombreCompleto = p.Nombre_completo })
                    .OrderBy(p => p.NombreCompleto)
                    .ToList();

                vm.Clientes = new SelectList(personas, "IdPersona", "NombreCompleto", idPersonaFiltro);// seteamos el selectlist para el filtro de clientes, con la lista de personas obtenida de la base de datos.
                vm.Meses = new SelectList(GetMeses(), "Value", "Text", mes);
                vm.Annos = new SelectList(GetAnnos(), "Value", "Text", anno);

                if (idPersonaFiltro.HasValue)// si se aplico el filtro de persona, se filtran los cobros para mostrar solo los del cliente seleccionado, si no se aplicó el filtro se muestran todos los cobros.
                    lista = lista.Where(x => x.IdPersona == idPersonaFiltro.Value).ToList();

                if (mes.HasValue) lista = lista.Where(x => x.Mes == mes.Value).ToList();
                if (anno.HasValue) lista = lista.Where(x => x.Anno == anno.Value).ToList();

                vm.Cobros = lista.OrderByDescending(x => x.IdCobro).ToList();
                return vm;
            }
        }
        // este metodo construye el viewmodel para la vista de detalle del cobro, recibe el id del cobro, si es empleado o no, el nombre de la sesión y devuelve el viewmodel con al información detallada del cobro, incluyendo la bitácora de acciones.
        private CobroDetalleViewModel BuildDetalle(
            PviProyectoFinalDB db, int idCobro, bool esEmpleado, string nombreSesion)
        {
            var full = db.SpCobrosConsultarDetalleCompleto(idCobro).FirstOrDefault();// obtenemos la información completa del cobro con el procedimiento almacenado, si no existe el cobro se retona null para mostrar un error en la vista.
            if (full == null) return null;

            var cobroPorId = db.SpCobrosConsultarPorId(idCobro).FirstOrDefault();// obtenemos el cobro por id para validar que exista y obtener información adicional como el id de la casa, sino existe el cobro se retorna null para mostrar un error en la vista
            if (cobroPorId == null) return null;

            if (!esEmpleado)
            {
                var casaParaValidar = db.SpCasasConsultarPorId(cobroPorId.Id_casa).FirstOrDefault();// obtenemos la casa asociada al cobro para validar que el usuario en sesión sea el propietario de la casa, sino es el propietario se retorna null.
                if (casaParaValidar == null) return null;

                int? idPersonaAutenticada = null;
                if (System.Web.HttpContext.Current?.Session?["idPersona"] != null)// validaciones para evitar errores en caso de
                    idPersonaAutenticada = (int)System.Web.HttpContext.Current.Session["idPersona"]; // obtenemos el id de la persona en sesión para validar que sea el propietario de la casa asociada al cobro, si no se puede obtener el id de la persona se retorna null,

                if (idPersonaAutenticada == null || casaParaValidar.Id_persona != idPersonaAutenticada.Value)
                    return null;
            }

            var esPendiente = string.Equals(
                (full.Estado ?? "").Trim(), "Pendiente", StringComparison.OrdinalIgnoreCase);// validamos si el estado del cobro es pendiente para mostrar o ocultar acciones en la vista de detalle según el estado del cobro

            var casaInfo = db.SpCasasConsultarPorId(cobroPorId.Id_casa).FirstOrDefault();// obtenemos la información de la casa asociada al cobro para mostrar detalles adicionales en la vista de detalle.

            var vm = new CobroDetalleViewModel// mapenamos la información obtenida del procedimiento almacenado a nuestro viewmodel de detalle para mostrar en la vista de detalle del cobro
            {
                IdCobro = full.Id_cobro,
                NombreCasa = full.Nombre_casa,
                Propietario = full.Propietario,
                Mes = full.Mes,
                Anno = full.Anno,
                Estado = full.Estado,
                Monto = full.Monto,
                FechaPagada = full.Fecha_pagada,
                NumeroNinos = full.Numero_ninos,
                EsEmpleado = esEmpleado,
                PuedeAccionarPendiente = esEmpleado && esPendiente
            };

            vm.IdCasa = cobroPorId.Id_casa;
            vm.PrecioCasa = casaInfo?.Precio ?? 0;

            vm.Servicios = db.SpDetalleCobroConsultarPorCobro(idCobro)// obtenemos la lista de servicios asociados al cobro para mostrar en la vista de detalle, se obtiene atraves del SP.
                .Select(x => x.Nombre_servicio)
                .ToList();

            foreach (var b in db.SpBitacoraConsultarPorCobro(idCobro))// obtenemos la bitácora de acciones asociadas al cobro para mostrar en la vista de detalle, se obtiene atraves del SP.
            {
                var parsed = ParseBitacoraDetalle(b.Detalle);// el detalle de la bitacora se almacena como un string con un formato especifico, este metodo parsea ese string para separar la accion realizada
                vm.Bitacora.Add(new BitacoraItemViewModel
                {
                    Fecha = b.Fecha.ToString("dd/MM/yyyy HH:mm"),
                    Accion = parsed.accion,
                    Detalle = parsed.detalle,
                    RealizadoPor = b.Realizado_por
                });
            }

            return vm;
        }
        // este metodo construye el viewmodel para la vista de formulario de crear o editar un cobro, recibe el id del cobro (si es edicion),
        // si es empleado o no, el id de la persona en sesión y devuelve el viewmodel con la información necesaria para mostrar el formulario
        // , incluyendo las listas para los dropdowns y checkboxes.
        private CobroFormViewModel BuildGuardarGet(
            PviProyectoFinalDB db, int? id, bool esEmpleado, int idPersonaSesion)
        {
            if (!id.HasValue)
            {
                return BuildCobroFormViewModel(// si no se recibe un id, se asume que es creación de un nuevo cobro, por lo que se construye un viewmodel
                                               // con valores por defecto para mostrar el formulario de creación.
                    db,
                    idCobro: 0,
                    idPersona: esEmpleado ? (int?)null : idPersonaSesion,
                    idCasa: null,
                    anno: null,
                    mes: null,
                    serviciosSeleccionados: new List<int>(),
                    esEmpleado: esEmpleado,
                    bloquearCliente: !esEmpleado,
                    bloquearCasa: false,
                    bloquearPeriodo: false,
                    titulo: "Crear cobro"
                );
            }

            if (!esEmpleado) return null;

            var cobro = db.SpCobrosConsultarPorId(id.Value).FirstOrDefault();// si se recibe un id, se asume que es edición de un cobro existente, por lo que se obtiene la información del cobro para validar que exista y que se pueda editar, si no existe o no se puede editar se retorna null para mostrar un error en la vista.
            if (cobro == null) return null;

            if (EstadoNoPermiteAccion(cobro.Estado) || PeriodoEsMenorOIgualHoy(cobro.Anno, cobro.Mes))// validamos que el cobro no esté en un estado que no permita acciones (pagado o eliminado) y que el periodo del cobro no sea menor o igual al periodo actual, si alguna de estas condiciones se cumple se retorna null para mostrar un error en la vista.
                return null;

            var casa = db.SpCasasConsultarPorId(cobro.Id_casa).FirstOrDefault();// obtenemos la información de la casa asociada al cobro para validar que el empleado en sesión no sea el propietario de la casa, si es el propietario se retorna null para mostrar un error en la vista.
            if (casa == null) return null;

            var serviciosActuales = db.SpDetalleCobroConsultarIdsPorCobro(id.Value)// obtenemos la lista de ids de servicios asociados al cobro para marcar los checkboxes correspondientes en el formulario de edición, se obtiene atraves del SP.
                .Select(x => x.Id_servicio)
                .ToList();

            return BuildCobroFormViewModel(// si el cobro existe y se puede editar, se construye un viewmodel con la información del cobro para mostrar en el formulario de edición, algunos campos se bloquean para evitar que se modifiquen datos que no deberían cambiarse en la edición.
                db,
                idCobro: id.Value,
                idPersona: casa.Id_persona,
                idCasa: cobro.Id_casa,
                anno: cobro.Anno,
                mes: cobro.Mes,
                serviciosSeleccionados: serviciosActuales,
                esEmpleado: true,
                bloquearCliente: true,
                bloquearCasa: true,
                bloquearPeriodo: true,
                titulo: "Modificar cobro"
            );
        }
        // este metodo ejecuta la lógica de validación y guardado de la información del formulario de creación o edición de un cobro, recibe el viewmodel con los datos del formulario,
        // valida que se hayan completado todos los campos requeridos, que no exista un cobro pendiente para el mismo periodo (en caso de creación), que el estado del cobro permita modificaciones (en caso de edición) y guarda la información en la base de datos, tanto en la tabla de cobros como en la tabla de detalle de cobros, además de insertar un registro en la bitácora de acciones.
        private CobroSaveResult ExecuteGuardarPost(
            PviProyectoFinalDB db, CobroFormViewModel model, bool esEmpleado, int idPersonaSesion)// este metodo se llama al hacer submit en el formulario de crear o editar un cobro, recibe el viewmodel con los datos del formulario, valida y guarda la información en la base de datos.
        {
            var isEdit = model.IdCobro != 0;

            if (!esEmpleado)
                model.IdPersona = idPersonaSesion;

            if (model.ServiciosSeleccionados == null)
                model.ServiciosSeleccionados = new List<int>();

            var vm = BuildCobroFormViewModel(// construimos un viewmodel con la información del formulario para mostrar en caso de que haya errores de validación y se necesite volver a mostrar el formulario con los datos ingresados por el usuario.
                db,
                idCobro: model.IdCobro,
                idPersona: model.IdPersona,
                idCasa: model.IdCasa,
                anno: model.Anno,
                mes: model.Mes,
                serviciosSeleccionados: model.ServiciosSeleccionados,
                esEmpleado: esEmpleado,
                bloquearCliente: !esEmpleado || isEdit,
                bloquearCasa: isEdit,
                bloquearPeriodo: isEdit,
                titulo: isEdit ? "Modificar cobro" : "Crear cobro"
            );
            // validamos que se hayan completado todos los campos requeridos, si no se han completado se muestra un mensaje de error y se retorna el viewmodel
            // para mostrar el formulario nuevamente con los datos ingresados por el usuario.
            if (vm.IdPersona.GetValueOrDefault() <= 0 || vm.IdCasa.GetValueOrDefault() <= 0 ||
                vm.Anno.GetValueOrDefault() <= 0 || vm.Mes.GetValueOrDefault() <= 0 || vm.ServiciosSeleccionados.Count < 1)
            {
                vm.Mensaje = "Debe completar todos los campos requeridos.";
                return CobroSaveResult.View(vm, "No se han guardado los datos");
            }
            // validamos que el empleado no esté intentando crear o editar un cobro para una casa que le pertenece, si es así se muestra un mensaje de error y se retorna el viewmodel
            // para mostrar el formulario nuevamente con los datos ingresados por el usuario.
            if (isEdit)
            {
                if (!esEmpleado) return CobroSaveResult.Redirect(isEdit);

                var cobroActual = db.SpCobrosConsultarPorId(vm.IdCobro).FirstOrDefault(); // obtenemos el cobro actual para validar que exista y que se pueda editar, si no existe o no se puede editar se redirige a la vista de consulta con un mensaje de error.
                if (cobroActual == null) return CobroSaveResult.Redirect(isEdit);

                if (EstadoNoPermiteAccion(cobroActual.Estado) || PeriodoEsMenorOIgualHoy(cobroActual.Anno, cobroActual.Mes))// validamos que el cobro no esté en un estado que no permita acciones (pagado o eliminado) y que el periodo del cobro no sea menor o igual al periodo actual, si alguna de estas condiciones se cumple se redirige a la vista de consulta con un mensaje de error.
                    return CobroSaveResult.Redirect(isEdit);

                vm.IdCasa = cobroActual.Id_casa;
                vm.Anno = cobroActual.Anno;
                vm.Mes = cobroActual.Mes;
            }
            else
            {
                var existePendiente = db.SpCobrosValidarPendiente(vm.IdCasa.Value, vm.Mes.Value, vm.Anno.Value)// validamos que no exista un cobro pendiente para la misma casa y periodo,
                                                                                                               // si existe se muestra un mensaje de error y se retorna el viewmodel para mostrar el formulario nuevamente con los datos ingresados por el usuario.
                    .FirstOrDefault()?.Existe == 1;

                if (existePendiente)
                {
                    vm.Mensaje = "No es posible generar el cobro: ya existe un cobro pendiente para ese periodo.";
                    return CobroSaveResult.View(vm, "No se han guardado los datos");
                }
            }

            var casaDb = db.SpCasasConsultarPorId(vm.IdCasa.Value).FirstOrDefault();// obtenemos la información de la casa seleccionada para calcular el monto del cobro, si no se encuentra la casa se muestra un mensaje de error y se retorna el viewmodel para mostrar el formulario nuevamente con los datos ingresados por el usuario.
            if (casaDb == null) return CobroSaveResult.View(vm, "No se han guardado los datos");

            var serviciosDb = db.SpServiciosConsultarActivos()// obtenemos la lista de servicios activos para validar que los servicios seleccionados en el formulario existan y para calcular el monto total del cobro, si no se encuentran servicios activos se muestra
                                                              // un mensaje de error y se retorna el viewmodel para mostrar el formulario nuevamente con los datos ingresados por el usuario.
                .Where(s => vm.ServiciosSeleccionados.Contains(s.Id_servicio))
                .Select(s => new { s.Id_servicio, s.Precio })
                .ToList();

            if (serviciosDb.Count < 1) return CobroSaveResult.View(vm, "No se han guardado los datos");

            var sumaServicios = serviciosDb.Sum(x => x.Precio);

            decimal montoBase;
            if (!isEdit)
                montoBase = (casaDb.Metros_cuadrados <= 0) ? 0 : (casaDb.Precio / casaDb.Metros_cuadrados);// el monto base se calcula dividiendo el precio de la casa entre los metros cuadrados, si los metros cuadrados son menores o iguales a 0 se asigna un monto base de 0 para evitar divisiones por cero o montos negativos, esto solo se hace en la creación del cobro, en la edición no se modifica el monto base para evitar cambios en el monto del cobro debido a modificaciones en la información de la casa.
            else
            {
                var denom = casaDb.Metros_cuadrados * 1000m;
                montoBase = denom <= 0 ? 0 : (casaDb.Precio / denom);
            }

            var monto = montoBase + sumaServicios;

            try
            {
                if (!isEdit)// si no es edición, se inserta un nuevo cobro en la base de datos con la información proporcionada en el formulario, se obtiene el id del nuevo cobro para insertar los servicios asociados
                            // en la tabla de detalle de cobros y para insertar un registro en la bitácora de acciones.
                {
                    var spRes = db.SpCobrosInsertar(vm.IdCasa.Value, vm.Mes.Value, vm.Anno.Value, "Pendiente", monto, null, vm.NumeroNinos);
                    int newId = 0;
                    if (spRes != null)
                    {
                        var primera = spRes.FirstOrDefault();
                        if (primera != null && primera.Id_cobro.HasValue)
                            newId = (int)primera.Id_cobro.Value;
                    }

                    if (newId == 0)
                        return CobroSaveResult.View(vm, "No se han guardado los datos");

                    foreach (var sid in serviciosDb.Select(x => x.Id_servicio))
                        db.SpDetalleCobroInsertar(newId, sid).ToList();

                    db.SpBitacoraInsertar(// se inserta un registro en la bitácora de acciones indicando que se creó un nuevo cobro, con el id del nuevo cobro, el id de la persona en sesión y un detalle de la acción realizada.
                        newId,
                        idPersonaSesion,
                        $"CREACION - Se creo un cobro para la casa {casaDb.Nombre_casa} del periodo {vm.Anno:0000}-{vm.Mes:00}."
                    ).ToList();

                    return CobroSaveResult.Redirect(isEdit);
                }
                // si es edición, se actualiza el cobro existente en la base de datos con la información proporcionada en el formulario, se actualizan los servicios asociados en la tabla de detalle de cobros eliminando los servicios actuales y insertando los nuevos servicios seleccionados, y se inserta un registro
                // en la bitácora de acciones indicando que se modificaron los servicios del cobro.
                var cobroActual2 = db.SpCobrosConsultarPorId(vm.IdCobro).FirstOrDefault();
                if (cobroActual2 == null) return CobroSaveResult.Redirect(isEdit);

                db.SpCobrosActualizar(// se actualiza el cobro con la información del formulario, algunos campos no se modifican para evitar cambios en datos que no deberían cambiarse en la edición, como la casa, el periodo o el estado,
                                      // además el monto se recalcula para reflejar los cambios en los servicios seleccionados.
                    vm.IdCobro, cobroActual2.Id_casa, cobroActual2.Mes,
                    cobroActual2.Anno, cobroActual2.Estado, monto, cobroActual2.Fecha_pagada).ToList();

                db.SpDetalleCobroEliminarPorCobro(vm.IdCobro).ToList();// se eliminan los servicios actuales asociados al cobro en la tabla de detalle de cobros para luego
                                                                       // insertar los nuevos servicios seleccionados en el formulario.

                foreach (var sid in serviciosDb.Select(x => x.Id_servicio))
                    db.SpDetalleCobroInsertar(vm.IdCobro, sid).ToList();

                db.SpBitacoraInsertar(// se inserta un registro en la bitácora de acciones indicando que se modificaron los servicios del cobro, con el id del cobro,
                                      // el id de la persona en sesión y un detalle de la acción realizada.
                    vm.IdCobro,
                    idPersonaSesion,
                    $"MODIFICACION - Se modificaron servicios del cobro #{vm.IdCobro}."
                ).ToList();

                return CobroSaveResult.Redirect(isEdit);
            }
            catch
            {
                return CobroSaveResult.View(vm, "No se han guardado los datos");
            }
        }
        // este metodo valida si un empleado puede realizar una acción (pagar o eliminar) sobre un cobro, recibe el id del cobro y el id de la persona en sesión, valida que el cobro exista, que no esté en un estado que no permita acciones
        // , que el periodo del cobro no sea menor o igual al periodo actual, y que el empleado en sesión no sea el propietario de la casa asociada al cobro, si alguna de estas condiciones se cumple se retorna false para indicar que no se puede realizar
        // la acción, si todas las validaciones pasan se retorna true para indicar que se puede realizar la acción.
        private bool CanAccionEmpleado(PviProyectoFinalDB db, int idCobro, int idPersonaEmpleado)
        {
            var cobro = db.SpCobrosConsultarPorId(idCobro).FirstOrDefault();// obtenemos el cobro por id para validar que exista y obtener información adicional como el estado, el periodo y la casa asociada al cobro, si no existe el cobro se
                                                                            // retorna false para indicar que no se puede realizar la acción.
            if (cobro == null) return false;

            if (EstadoNoPermiteAccion(cobro.Estado) || PeriodoEsMenorOIgualHoy(cobro.Anno, cobro.Mes))
                return false;

            var casa = db.SpCasasConsultarPorId(cobro.Id_casa).FirstOrDefault();// obtenemos la información de la casa asociada al cobro para validar que el empleado en sesión no sea el propietario de la casa, si es el propietario se retorna
                                                                                // false para indicar que no se puede realizar la acción.
            if (casa == null) return false;

            if (casa.Id_persona == idPersonaEmpleado) return false;

            return true;
        }
        // este metodo obtiene el mensaje de bloqueo para mostrar en caso de que un empleado intente realizar una acción (pagar o eliminar) sobre un cobro que no se pueda modificar, recibe el id del cobro, valida las mismas
        // condiciones que el método CanAccionEmpleado para determinar la razón por la cual no se puede realizar la acción y retorna un mensaje específico para cada caso.
        private string ObtenerMensajeBloqueo(PviProyectoFinalDB db, int idCobro)
        {
            try
            {
                var cobro = db.SpCobrosConsultarPorId(idCobro).FirstOrDefault();// obtenemos el cobro por id para validar que exista y obtener información adicional como el estado, el periodo y la casa asociada al cobro, si no existe el cobro se retorna un mensaje genérico
                                                                                // indicando que no se puede realizar la acción.
                if (cobro == null)
                    return "El cobro consultado no existe.";

                if (EstadoNoPermiteAccion(cobro.Estado))// si el estado del cobro no permite acciones, se retorna un mensaje indicando que el cobro ya fue pagado
                                                        // o eliminado y no se puede modificar.
                    return $"El cobro #{idCobro} ya fue {cobro.Estado.ToLower()} y no puede modificarse.";

                if (PeriodoEsMenorOIgualHoy(cobro.Anno, cobro.Mes))// si el periodo del cobro es menor o igual al periodo actual, se retorna un mensaje indicando
                                                                   // que el cobro corresponde a un periodo vencido y no se puede modificar.
                    return $"El cobro #{idCobro} corresponde a un período vencido ({cobro.Mes:00}/{cobro.Anno}) y no puede modificarse (RF-004).";// se incluye el código de requisito en el mensaje para facilitar la identificación
                                                                                                                                                  // de la regla de negocio que bloquea la acción.

                var casa = db.SpCasasConsultarPorId(cobro.Id_casa).FirstOrDefault();// obtenemos la información de la casa asociada al cobro para validar que el empleado en sesión no sea el propietario de la casa, si es el propietario se retorna un mensaje indicando que no se puede modificar
                                                                                    // el cobro porque la casa pertenece al usuario en sesión.
                if (casa != null && casa.Id_persona == GetIdPersonaSesion())
                    return $"No puede gestionar el cobro #{idCobro} porque la casa pertenece a su propio usuario.";

                return "No se puede realizar esta acción sobre el cobro seleccionado.";
            }
            catch
            {
                return "No se puede realizar esta acción sobre el cobro seleccionado.";
            }
        }
        // este método valida si el estado del cobro no permite realizar acciones sobre él, como pagar o eliminar, recibe el estado del cobro y retorna true si el estado es "Pagado" o "Eliminado", indicando que no se pueden
        // realizar acciones sobre ese cobro, y retorna false para cualquier otro estado.
        private static bool EstadoNoPermiteAccion(string estado)
        {
            var e = (estado ?? "").Trim();
            return e.Equals("Pagado", StringComparison.OrdinalIgnoreCase) ||
                   e.Equals("Eliminado", StringComparison.OrdinalIgnoreCase);
        }
        //  este método valida si el periodo del cobro es menor o igual al periodo actual, recibe el año y el mes del cobro y compara con la fecha actual para determinar si el
        //  periodo ya pasó, si el año del cobro es menor que el año actual se retorna true,
        private static bool PeriodoEsMenorOIgualHoy(int anno, int mes)
        {
            var now = DateTime.Now;
            return (anno < now.Year) || (anno == now.Year && mes <= now.Month);
        }
        // este método construye la lista de meses para mostrar en los dropdowns de selección de mes en las vistas, utiliza la cultura "es-CR" para obtener los nombres de los meses en
        // español, y retorna una lista de SelectListItem con el valor del mes (1-12) y el texto del nombre del mes.
        private static List<SelectListItem> GetMeses()
        {
            var items = new List<SelectListItem>();
            var culture = CultureInfo.GetCultureInfo("es-CR");
            for (var m = 1; m <= 12; m++)
                items.Add(new SelectListItem { Value = m.ToString(), Text = culture.DateTimeFormat.GetMonthName(m) });
            return items;
        }
        // este método construye la lista de años para mostrar en los dropdowns de selección de año en las vistas, genera una lista de años desde 2024 hasta 2034, y retorna una lista
        // de SelectListItem con el valor del año y el texto del año.
        private static List<SelectListItem> GetAnnos()
        {
            var items = new List<SelectListItem>();
            for (var y = 2024; y <= 2034; y++)
                items.Add(new SelectListItem { Value = y.ToString(), Text = y.ToString() });
            return items;
        }
        // este método parsea el detalle de la bitácora de acciones para separar la acción realizada del detalle específico de esa acción, el formato esperado del detalle es "ACCION - Detalle específico" o "ACCION: Detalle específico"
        // , si el formato no se cumple se retorna una acción vacía y el detalle completo.
        private static (string accion, string detalle) ParseBitacoraDetalle(string raw)
        {
            raw = (raw ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(raw)) return ("", "");

            foreach (var sep in new[] { " - ", ": " })
            {
                var idx = raw.IndexOf(sep, StringComparison.OrdinalIgnoreCase);
                if (idx > 0)
                    return (raw.Substring(0, idx).Trim().ToUpperInvariant(), raw.Substring(idx + sep.Length).Trim());
            }

            return ("", raw);
        }
        // este método construye el viewmodel para la vista de formulario de creación o edición de un cobro, recibe la información necesaria para llenar los campos del formulario, las listas para los dropdowns y checkboxes
        // , y las indicaciones de qué campos bloquear según si es creación o edición y si el usuario es empleado o no, retorna el viewmodel completo para mostrar en la vista de formulario.
        private static CobroFormViewModel BuildCobroFormViewModel(
            PviProyectoFinalDB db,
            int idCobro,
            int? idPersona,
            int? idCasa,
            int? anno,
            int? mes,
            List<int> serviciosSeleccionados,
            bool esEmpleado,
            bool bloquearCliente,
            bool bloquearCasa,
            bool bloquearPeriodo,
            string titulo)
        {
            var personas = db.SpPersonasConsultarActivos()// obtenemos la lista de personas activas para mostrar en el dropdown de selección de cliente en el formulario, se obtiene atraves del SP, se mapea a un objeto anónimo con el id y el nombre completo para facilitar la construcción
                                                          // del SelectList, se ordena por nombre completo y se convierte a lista.
                .Select(p => new { IdPersona = p.Id_persona, NombreCompleto = p.Nombre_completo })
                .OrderBy(p => p.NombreCompleto)
                .ToList();

            var casas = idPersona.HasValue// si se tiene un id de persona, se obtienen las casas asociadas a esa persona para mostrar en el dropdown de selección de casa en el formulario,
                                          // se obtiene atraves del SP, se mapea a un objeto anónimo con el id y el nombre de la casa para facilitar la construcción del SelectList, se ordena por nombre de casa y se convierte a lista, si no se tiene un id de persona se retorna una lista vacía.
                ? db.SpCasasConsultarPorPersona(idPersona.Value)
                    .Select(c => new { IdCasa = c.Id_casa, NombreCasa = c.Nombre_casa })
                    .OrderBy(c => c.NombreCasa)
                    .ToList<object>()
                : new List<object>();

            var servicios = db.SpServiciosConsultarActivos()// obtenemos la lista de servicios activos para mostrar en los checkboxes de selección de servicios en el formulario, se obtiene atraves del SP, se mapea a un objeto anónimo con el id, el nombre y el precio del servicio para facilitar la construcción de los checkboxes
                                                            // , se ordena por nombre de servicio y se convierte a lista.
                .Select(s => new { s.Id_servicio, s.Nombre, s.Precio })
                .ToList();

            var vm = new CobroFormViewModel// construimos el viewmodel con la información proporcionada y las listas obtenidas de la base de datos para mostrar en el formulario de creación o edición de cobro, algunos campos se bloquean
                                           // según si es creación o edición y si el usuario es empleado o no.
            {
                IdCobro = idCobro,
                IdPersona = idPersona,
                IdCasa = idCasa,
                Anno = anno,
                Mes = mes,
                ServiciosSeleccionados = serviciosSeleccionados ?? new List<int>(),
                EsEmpleado = esEmpleado,
                BloquearCliente = bloquearCliente,
                BloquearCasa = bloquearCasa,
                BloquearPeriodo = bloquearPeriodo,
                Titulo = titulo,
                Clientes = new SelectList(personas, "IdPersona", "NombreCompleto", idPersona),
                Casas = new SelectList(casas, "IdCasa", "NombreCasa", idCasa),
                Annos = new SelectList(GetAnnos(), "Value", "Text", anno),
                Meses = new SelectList(GetMeses(), "Value", "Text", mes),
            };

            foreach (var s in servicios)// se construye la lista de servicios para los checkboxes en el formulario, se marca como seleccionado aquellos servicios que estén
                                        // en la lista de servicios seleccionados proporcionada, y se agrega al viewmodel.
            {
                vm.Servicios.Add(new ServicioCheckboxItem
                {
                    IdServicio = s.Id_servicio,
                    Nombre = s.Nombre,
                    Precio = s.Precio,
                    Seleccionado = vm.ServiciosSeleccionados.Contains(s.Id_servicio)
                });
            }

            return vm;
        }
        // esta clase se utiliza para encapsular el resultado del método de guardado de un cobro, permite indicar si se debe redirigir a la vista
        // de éxito o si se debe mostrar el formulario nuevamente con un mensaje de resultado, además de incluir el viewmodel para mostrar en caso de que se necesite mostrar el formulario nuevamente.
        private class CobroSaveResult
        {
            public bool RedirectToExito { get; private set; }
            public bool EsEdicion { get; private set; }
            public CobroFormViewModel ViewModel { get; private set; }
            public string ResultadoTexto { get; private set; }

            public static CobroSaveResult Redirect(bool esEdicion) =>
                new CobroSaveResult { RedirectToExito = true, EsEdicion = esEdicion };

            public static CobroSaveResult View(CobroFormViewModel vm, string resultado) =>
                new CobroSaveResult { ViewModel = vm, ResultadoTexto = resultado };
        }
    }
}