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
    
    [ValidarSession]
    public class CobrosController : Controller
    {
        private const string ConnectionName = "MyDatabase";

        public ActionResult Consultar()
        {
            try
            {
                var esEmpleado = IsEmpleado();
                var nombreSesion = GetNombreSesion();
                var vm = BuildConsultar(esEmpleado, nombreSesion, null, null, null);
                return View(vm);
            }
            catch
            {
                return View(new CobrosConsultarViewModel());
            }
        }

        [HttpPost]
        public ActionResult Consultar(CobrosConsultarViewModel model)
        {
            try
            {
                var esEmpleado = IsEmpleado();
                var nombreSesion = GetNombreSesion();
                var vm = BuildConsultar(esEmpleado, nombreSesion, model?.IdPersonaFiltro, model?.AnnoFiltro, model?.MesFiltro);
                return View(vm);
            }
            catch
            {
                return View(new CobrosConsultarViewModel());
            }
        }

        public ActionResult DetalleModal(int id)
        {
            try
            {
                var esEmpleado = IsEmpleado();
                var nombreSesion = GetNombreSesion();

                using (var db = new PviProyectoFinalDB(ConnectionName))
                {
                    var vm = BuildDetalle(db, id, esEmpleado, nombreSesion);
                    if (vm == null) return new HttpStatusCodeResult(System.Net.HttpStatusCode.NotFound);
                    return PartialView("_DetalleModal", vm);
                }
            }
            catch
            {
                return new HttpStatusCodeResult(System.Net.HttpStatusCode.InternalServerError);
            }
        }

        public ActionResult Guardar(int? id)
        {
            try
            {
                var esEmpleado = IsEmpleado();
                var idPersonaSesion = GetIdPersonaSesion();

                using (var db = new PviProyectoFinalDB(ConnectionName))
                {
                    var vm = BuildGuardarGet(db, id, esEmpleado, idPersonaSesion);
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

        [HttpPost]
        public ActionResult Guardar(CobroFormViewModel model)
        {
            try
            {
                var esEmpleado = IsEmpleado();
                var idPersonaSesion = GetIdPersonaSesion();

                using (var db = new PviProyectoFinalDB(ConnectionName))
                {
                    var result = ExecuteGuardarPost(db, model, esEmpleado, idPersonaSesion);

                    if (result.RedirectToExito)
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

        public ActionResult GuardarExito(bool esEdicion = false)
        {
            ViewBag.EsEdicion = esEdicion;
            return View();
        }

        public ActionResult EliminarCobro(int id)
        {
            try
            {
                if (!IsEmpleado()) return RedirectToAction("Consultar");

                var idPersonaEmpleado = GetIdPersonaSesion();

                using (var db = new PviProyectoFinalDB(ConnectionName))
                {
                    if (!CanAccionEmpleado(db, id, idPersonaEmpleado))
                    {
                        TempData["MensajeError"] = ObtenerMensajeBloqueo(db, id);
                        return RedirectToAction("Consultar");
                    }

                    db.SpCobrosEliminar(id, idPersonaEmpleado).ToList();
                }

                return RedirectToAction("ResultadoAccion", new { tipo = "eliminar", idCobro = id });
            }
            catch
            {
                return RedirectToAction("Consultar");
            }
        }

        public ActionResult Eliminar(int? id)
        {
            if (!id.HasValue) return RedirectToAction("Consultar");
            return RedirectToAction("EliminarCobro", new { id = id.Value });
        }

        public ActionResult PagarCobro(int id)
        {
            try
            {
                if (!IsEmpleado()) return RedirectToAction("Consultar");

                var idPersonaEmpleado = GetIdPersonaSesion();

                using (var db = new PviProyectoFinalDB(ConnectionName))
                {
                    if (!CanAccionEmpleado(db, id, idPersonaEmpleado))
                    {
                        TempData["MensajeError"] = ObtenerMensajeBloqueo(db, id);
                        return RedirectToAction("Consultar");
                    }

                    db.SpCobrosPagar(id, idPersonaEmpleado);
                }

                return RedirectToAction("ResultadoAccion", new { tipo = "pagar", idCobro = id });
            }
            catch
            {
                return RedirectToAction("Consultar");
            }
        }

        public ActionResult ResultadoAccion(string tipo, int idCobro)
        {
            ViewBag.Tipo = (tipo ?? "").Trim().ToLowerInvariant();
            ViewBag.IdCobro = idCobro;
            return View();
        }

        [HttpPost]
        public JsonResult Casas(int id)
        {
            try
            {
                using (var db = new PviProyectoFinalDB(ConnectionName))
                {
                    var lista = db.SpCasasConsultarPorPersona(id)
                        .Select(c => new { id = c.Id_casa, value = c.Nombre_casa })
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


        private bool IsEmpleado()
            => Session["esEmpleado"] != null && (bool)Session["esEmpleado"];

        private int GetIdPersonaSesion()
            => (int)Session["idPersona"];

        private string GetNombreSesion()
            => (Session["nombreCompleto"] ?? "").ToString();

        private CobrosConsultarViewModel BuildConsultar(
            bool esEmpleado, string nombreSesion,
            int? idPersonaFiltro, int? anno, int? mes)
        {
            var vm = new CobrosConsultarViewModel
            {
                EsEmpleado = esEmpleado,
                Titulo = esEmpleado ? "Gestionar cobros" : "Mis cobros",
                IdPersonaFiltro = esEmpleado ? idPersonaFiltro : null,
                AnnoFiltro = esEmpleado ? anno : null,
                MesFiltro = esEmpleado ? mes : null
            };

            using (var db = new PviProyectoFinalDB(ConnectionName))
            {
                var lista = db.SpCobrosConsultarConCasaPersona()
              .Select(x => new CobroModel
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
              .ToList();

                if (!esEmpleado)
                {
                    var idPersonaSesion = (int)Session["idPersona"];
                    vm.Cobros = lista
                        .Where(x => x.IdPersona == idPersonaSesion)
                        .OrderByDescending(x => x.Anno)
                        .ThenByDescending(x => x.Mes)
                        .ToList();

                    return vm;
                }

                var personas = db.SpPersonasConsultarActivos()
                    .Select(p => new { IdPersona = p.Id_persona, NombreCompleto = p.Nombre_completo })
                    .OrderBy(p => p.NombreCompleto)
                    .ToList();

                vm.Clientes = new SelectList(personas, "IdPersona", "NombreCompleto", idPersonaFiltro);
                vm.Meses = new SelectList(GetMeses(), "Value", "Text", mes);
                vm.Annos = new SelectList(GetAnnos(), "Value", "Text", anno);

                if (idPersonaFiltro.HasValue)
                    lista = lista.Where(x => x.IdPersona == idPersonaFiltro.Value).ToList();

                if (mes.HasValue) lista = lista.Where(x => x.Mes == mes.Value).ToList();
                if (anno.HasValue) lista = lista.Where(x => x.Anno == anno.Value).ToList();

                vm.Cobros = lista.OrderByDescending(x => x.IdCobro).ToList();
                return vm;
            }
        }

        private CobroDetalleViewModel BuildDetalle(
            PviProyectoFinalDB db, int idCobro, bool esEmpleado, string nombreSesion)
        {
            var full = db.SpCobrosConsultarDetalleCompleto(idCobro).FirstOrDefault();
            if (full == null) return null;

            var cobroPorId = db.SpCobrosConsultarPorId(idCobro).FirstOrDefault();
            if (cobroPorId == null) return null;

            if (!esEmpleado)
            {
                var casaParaValidar = db.SpCasasConsultarPorId(cobroPorId.Id_casa).FirstOrDefault();
                if (casaParaValidar == null) return null;

                int? idPersonaAutenticada = null;
                if (System.Web.HttpContext.Current?.Session?["idPersona"] != null)
                    idPersonaAutenticada = (int)System.Web.HttpContext.Current.Session["idPersona"];

                if (idPersonaAutenticada == null || casaParaValidar.Id_persona != idPersonaAutenticada.Value)
                    return null;
            }

            var esPendiente = string.Equals(
                (full.Estado ?? "").Trim(), "Pendiente", StringComparison.OrdinalIgnoreCase);

            var casaInfo = db.SpCasasConsultarPorId(cobroPorId.Id_casa).FirstOrDefault();
         
            var vm = new CobroDetalleViewModel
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

            vm.Servicios = db.SpDetalleCobroConsultarPorCobro(idCobro)
                .Select(x => x.Nombre_servicio)
                .ToList();

            foreach (var b in db.SpBitacoraConsultarPorCobro(idCobro))
            {
                var parsed = ParseBitacoraDetalle(b.Detalle);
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

        private CobroFormViewModel BuildGuardarGet(
            PviProyectoFinalDB db, int? id, bool esEmpleado, int idPersonaSesion)
        {
            if (!id.HasValue)
            {
                return BuildCobroFormViewModel(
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

            var cobro = db.SpCobrosConsultarPorId(id.Value).FirstOrDefault();
            if (cobro == null) return null;

            if (EstadoNoPermiteAccion(cobro.Estado) || PeriodoEsMenorOIgualHoy(cobro.Anno, cobro.Mes))
                return null;

            var casa = db.SpCasasConsultarPorId(cobro.Id_casa).FirstOrDefault();
            if (casa == null) return null;

            var serviciosActuales = db.SpDetalleCobroConsultarIdsPorCobro(id.Value)
                .Select(x => x.Id_servicio)
                .ToList();

            return BuildCobroFormViewModel(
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

        private CobroSaveResult ExecuteGuardarPost(
            PviProyectoFinalDB db, CobroFormViewModel model, bool esEmpleado, int idPersonaSesion)
        {
            var isEdit = model.IdCobro != 0;

            if (!esEmpleado)
                model.IdPersona = idPersonaSesion;

            if (model.ServiciosSeleccionados == null)
                model.ServiciosSeleccionados = new List<int>();

            var vm = BuildCobroFormViewModel(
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

            if (vm.IdPersona.GetValueOrDefault() <= 0 || vm.IdCasa.GetValueOrDefault() <= 0 ||
                vm.Anno.GetValueOrDefault() <= 0 || vm.Mes.GetValueOrDefault() <= 0 || vm.ServiciosSeleccionados.Count < 1)
            {
                vm.Mensaje = "Debe completar todos los campos requeridos.";
                return CobroSaveResult.View(vm, "No se han guardado los datos");
            }

            if (isEdit)
            {
                if (!esEmpleado) return CobroSaveResult.Redirect(isEdit);

                var cobroActual = db.SpCobrosConsultarPorId(vm.IdCobro).FirstOrDefault();
                if (cobroActual == null) return CobroSaveResult.Redirect(isEdit);

                if (EstadoNoPermiteAccion(cobroActual.Estado) || PeriodoEsMenorOIgualHoy(cobroActual.Anno, cobroActual.Mes))
                    return CobroSaveResult.Redirect(isEdit);

                vm.IdCasa = cobroActual.Id_casa;
                vm.Anno = cobroActual.Anno;
                vm.Mes = cobroActual.Mes;
            }
            else
            {
                var existePendiente = db.SpCobrosValidarPendiente(vm.IdCasa.Value, vm.Mes.Value, vm.Anno.Value)
                    .FirstOrDefault()?.Existe == 1;

                if (existePendiente)
                {
                    vm.Mensaje = "No es posible generar el cobro: ya existe un cobro pendiente para ese periodo.";
                    return CobroSaveResult.View(vm, "No se han guardado los datos");
                }
            }

            var casaDb = db.SpCasasConsultarPorId(vm.IdCasa.Value).FirstOrDefault();
            if (casaDb == null) return CobroSaveResult.View(vm, "No se han guardado los datos");

            var serviciosDb = db.SpServiciosConsultarActivos()
                .Where(s => vm.ServiciosSeleccionados.Contains(s.Id_servicio))
                .Select(s => new { s.Id_servicio, s.Precio })
                .ToList();

            if (serviciosDb.Count < 1) return CobroSaveResult.View(vm, "No se han guardado los datos");

            var sumaServicios = serviciosDb.Sum(x => x.Precio);

            decimal montoBase;
            if (!isEdit)
                montoBase = (casaDb.Metros_cuadrados <= 0) ? 0 : (casaDb.Precio / casaDb.Metros_cuadrados);
            else
            {
                var denom = casaDb.Metros_cuadrados * 1000m;
                montoBase = denom <= 0 ? 0 : (casaDb.Precio / denom);
            }

            var monto = montoBase + sumaServicios;

            try
            {
                if (!isEdit)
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

                    db.SpBitacoraInsertar(
                        newId,
                        idPersonaSesion,
                        $"CREACION - Se creo un cobro para la casa {casaDb.Nombre_casa} del periodo {vm.Anno:0000}-{vm.Mes:00}."
                    ).ToList();

                    return CobroSaveResult.Redirect(isEdit);
                }

                var cobroActual2 = db.SpCobrosConsultarPorId(vm.IdCobro).FirstOrDefault();
                if (cobroActual2 == null) return CobroSaveResult.Redirect(isEdit);

                db.SpCobrosActualizar(
                    vm.IdCobro, cobroActual2.Id_casa, cobroActual2.Mes,
                    cobroActual2.Anno, cobroActual2.Estado, monto, cobroActual2.Fecha_pagada).ToList();

                db.SpDetalleCobroEliminarPorCobro(vm.IdCobro).ToList();

                foreach (var sid in serviciosDb.Select(x => x.Id_servicio))
                    db.SpDetalleCobroInsertar(vm.IdCobro, sid).ToList();

                db.SpBitacoraInsertar(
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

        private bool CanAccionEmpleado(PviProyectoFinalDB db, int idCobro, int idPersonaEmpleado)
        {
            var cobro = db.SpCobrosConsultarPorId(idCobro).FirstOrDefault();
            if (cobro == null) return false;

            if (EstadoNoPermiteAccion(cobro.Estado) || PeriodoEsMenorOIgualHoy(cobro.Anno, cobro.Mes))
                return false;

            var casa = db.SpCasasConsultarPorId(cobro.Id_casa).FirstOrDefault();
            if (casa == null) return false;

            if (casa.Id_persona == idPersonaEmpleado) return false;

            return true;
        }
       
        private string ObtenerMensajeBloqueo(PviProyectoFinalDB db, int idCobro)
        {
            try
            {
                var cobro = db.SpCobrosConsultarPorId(idCobro).FirstOrDefault();
                if (cobro == null)
                    return "El cobro consultado no existe.";

                if (EstadoNoPermiteAccion(cobro.Estado))
                    return $"El cobro #{idCobro} ya fue {cobro.Estado.ToLower()} y no puede modificarse.";

                if (PeriodoEsMenorOIgualHoy(cobro.Anno, cobro.Mes))
                    return $"El cobro #{idCobro} corresponde a un período vencido ({cobro.Mes:00}/{cobro.Anno}) y no puede modificarse (RF-004).";

                var casa = db.SpCasasConsultarPorId(cobro.Id_casa).FirstOrDefault();
                if (casa != null && casa.Id_persona == GetIdPersonaSesion())
                    return $"No puede gestionar el cobro #{idCobro} porque la casa pertenece a su propio usuario.";

                return "No se puede realizar esta acción sobre el cobro seleccionado.";
            }
            catch
            {
                return "No se puede realizar esta acción sobre el cobro seleccionado.";
            }
        }

        private static bool EstadoNoPermiteAccion(string estado)
        {
            var e = (estado ?? "").Trim();
            return e.Equals("Pagado", StringComparison.OrdinalIgnoreCase) ||
                   e.Equals("Eliminado", StringComparison.OrdinalIgnoreCase);
        }

        private static bool PeriodoEsMenorOIgualHoy(int anno, int mes)
        {
            var now = DateTime.Now;
            return (anno < now.Year) || (anno == now.Year && mes <= now.Month);
        }

        private static List<SelectListItem> GetMeses()
        {
            var items = new List<SelectListItem>();
            var culture = CultureInfo.GetCultureInfo("es-CR");
            for (var m = 1; m <= 12; m++)
                items.Add(new SelectListItem { Value = m.ToString(), Text = culture.DateTimeFormat.GetMonthName(m) });
            return items;
        }

        private static List<SelectListItem> GetAnnos()
        {
            var items = new List<SelectListItem>();
            for (var y = 2024; y <= 2034; y++)
                items.Add(new SelectListItem { Value = y.ToString(), Text = y.ToString() });
            return items;
        }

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
            var personas = db.SpPersonasConsultarActivos()
                .Select(p => new { IdPersona = p.Id_persona, NombreCompleto = p.Nombre_completo })
                .OrderBy(p => p.NombreCompleto)
                .ToList();

            var casas = idPersona.HasValue
                ? db.SpCasasConsultarPorPersona(idPersona.Value)
                    .Select(c => new { IdCasa = c.Id_casa, NombreCasa = c.Nombre_casa })
                    .OrderBy(c => c.NombreCasa)
                    .ToList<object>()
                : new List<object>();

            var servicios = db.SpServiciosConsultarActivos()
                .Select(s => new { s.Id_servicio, s.Nombre, s.Precio })
                .ToList();

            var vm = new CobroFormViewModel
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

            foreach (var s in servicios)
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