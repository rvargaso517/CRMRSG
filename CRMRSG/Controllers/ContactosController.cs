using System;
using System.Web.Mvc;
using CRMRSG.EntityFramework;
using Dapper;
using CRMRSG.Models;
using System.Data;

namespace CRMRSG.Controllers
{
    public class ContactosController : Controller
    {
        private bool TienePermiso(string permiso)
        {
            if (Session["UsuarioId"] == null) return false;
            if (Session["RolId"] != null && (int)Session["RolId"] == 1) return true;
            if (Session["Permisos"] == null) return false;
            string perms = Session["Permisos"].ToString();
            return perms.Split(',').Contains(permiso) || perms.Split(',').Contains("Admin:Acceso");
        }

        // GET: Contactos/Editar/5
        public ActionResult Editar(int? id)
        {
            if (!TienePermiso("Clientes:Gestionar"))
                return Json(new { success = false, message = "No autorizado" }, JsonRequestBehavior.AllowGet);

            if (id == null) return HttpNotFound();

            using (var db = DbConnectionFactory.GetConnection())
            {
                var contacto = db.QueryFirstOrDefault<contacto>(
                    "sp_contactos_obtener_por_id",
                    new { p_id_contacto = id },
                    commandType: CommandType.StoredProcedure);

                if (contacto == null) return HttpNotFound();

                return View(contacto);
            }
        }

        // POST: Contactos/Editar/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Editar(contacto modelo)
        {
            if (!TienePermiso("Clientes:Gestionar"))
                return Json(new { success = false, message = "No autorizado" });

            if (string.IsNullOrWhiteSpace(modelo.nombre))
                ModelState.AddModelError("nombre", "El nombre del contacto es obligatorio.");

            if (!ModelState.IsValid)
                return View(modelo);

            using (var db = DbConnectionFactory.GetConnection())
            {
                db.Execute(
                    "sp_contactos_actualizar",
                    new {
                        p_id_contacto = modelo.id_contacto,
                        p_nombre = modelo.nombre,
                        p_apellido = modelo.apellido,
                        p_puesto = modelo.puesto,
                        p_telefono = modelo.telefono,
                        p_correo = modelo.correo,
                        p_id_cliente = modelo.id_cliente
                    },
                    commandType: CommandType.StoredProcedure);

                // Bitácora
                string ip = Request.UserHostAddress ?? "127.0.0.1";
                int uid = Session["UsuarioId"] != null ? (int)Session["UsuarioId"] : 1;
                db.Execute(
                    "sp_bitacora_insertar",
                    new {
                        p_accion = "Modificación",
                        p_tabla_afectada = "contactos",
                        p_id_registro_afectado = modelo.id_contacto,
                        p_valor_anterior = "DatosPrevios",
                        p_valor_nuevo = "DatosActualizados",
                        p_direccion_ip = ip,
                        p_id_usuario = uid
                    },
                    commandType: CommandType.StoredProcedure);
            }

            TempData["Success"] = "Contacto actualizado correctamente.";
            return RedirectToAction("Detalle", "Clientes", new { id = modelo.id_cliente });
        }

        // POST: Contactos/Eliminar/5
        [HttpPost]
        public ActionResult Eliminar(int id)
        {
            if (!TienePermiso("Clientes:Gestionar"))
                return Json(new { success = false, message = "No autorizado" });

            using (var db = DbConnectionFactory.GetConnection())
            {
                var contacto = db.QueryFirstOrDefault<contacto>(
                    "sp_contactos_obtener_por_id",
                    new { p_id_contacto = id },
                    commandType: CommandType.StoredProcedure);

                if (contacto == null)
                    return Json(new { success = false, message = "Contacto no encontrado." });

                // No hay dependencias directas para contactos, proceder a eliminar
                db.Execute(
                    "sp_contactos_eliminar",
                    new { p_id_contacto = id },
                    commandType: CommandType.StoredProcedure);

                // Bitácora
                string ip = Request.UserHostAddress ?? "127.0.0.1";
                int uid = Session["UsuarioId"] != null ? (int)Session["UsuarioId"] : 1;
                db.Execute(
                    "sp_bitacora_insertar",
                    new {
                        p_accion = "Eliminación",
                        p_tabla_afectada = "contactos",
                        p_id_registro_afectado = id,
                        p_valor_anterior = $"Nombre: {contacto.nombre}",
                        p_valor_nuevo = "ELIMINADO",
                        p_direccion_ip = ip,
                        p_id_usuario = uid
                    },
                    commandType: CommandType.StoredProcedure);
            }

            return Json(new { success = true, message = "Contacto eliminado." });
        }
    }
}
