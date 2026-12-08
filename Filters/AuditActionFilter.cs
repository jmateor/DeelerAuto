using Facturapro.Services;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Facturapro.Filters
{
    /// <summary>
    /// Action Filter que registra automáticamente las acciones Create, Edit, Delete y Details
    /// de todos los controladores en el sistema de auditoría.
    /// </summary>
    public class AuditActionFilter : IAsyncActionFilter
    {
        private readonly IAuditService _auditService;

        public AuditActionFilter(IAuditService auditService)
        {
            _auditService = auditService;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            // Solo auditar acciones que modifican datos
            var actionName = context.ActionDescriptor.RouteValues["action"];
            var controllerName = context.ActionDescriptor.RouteValues["controller"];

            // Excluir controladores de auditoría y home para no generar ruido
            if (controllerName == "Auditoria" || controllerName == "Home" || controllerName == "Account")
            {
                await next();
                return;
            }

            // Determinar el tipo de acción basado en el nombre del método
            string? tipoAccion = actionName?.ToLower() switch
            {
                "create" or "createconfirmed" or "agregar" or "agregarlinea" or "nuevo" => "Create",
                "edit" or "editconfirmed" or "actualizar" or "update" => "Edit",
                "delete" or "deleteconfirmed" or "eliminar" or "eliminarlinea" or "anular" => "Delete",
                "details" => "Details",
                "procesar" or "procesarventa" or "procesarpago" or "procesardevolucion" => "Procesar",
                "pagar" or "registrarpago" or "abonar" => "Pago",
                "importar" => "Importar",
                "exportar" => "Exportar",
                "generar" or "generarcodigobarras" or "regenerar" => "Generar",
                "firmar" or "enviar" or "enviardgii" => "Envío",
                "sincronizar" or "sincronizarstocksfaltantes" => "Sincronización",
                _ => null
            };

            // Si no es una acción auditable, salir
            if (tipoAccion == null)
            {
                await next();
                return;
            }

            // Capturar el ID de la entidad si existe en los argumentos
            string? entidadId = null;
            if (context.ActionArguments.ContainsKey("id"))
            {
                entidadId = context.ActionArguments["id"]?.ToString();
            }

            var usuario = context.HttpContext.User?.Identity?.Name ?? "Sistema";
            var ip = context.HttpContext.Connection.RemoteIpAddress?.ToString();

            // Ejecutar la acción
            var executedContext = await next();

            // Solo auditar si la acción fue exitosa
            if (executedContext.Exception == null)
            {
                // Determinar nivel según resultado
                string nivel = "Info";
                string descripcion = $"{tipoAccion} en {controllerName}";

                if (executedContext.Result is Microsoft.AspNetCore.Mvc.ObjectResult objectResult)
                {
                    if (objectResult.StatusCode >= 400)
                    {
                        nivel = "Error";
                        descripcion += " (Error en la operación)";
                    }
                    else
                    {
                        descripcion += " (Operación exitosa)";
                    }
                }
                else if (executedContext.Result is Microsoft.AspNetCore.Mvc.RedirectToActionResult)
                {
                    descripcion += " (Operación exitosa)";
                }

                // Log de auditoría
                await _auditService.LogAsync(
                    usuario,
                    controllerName ?? "Sistema",
                    tipoAccion,
                    descripcion,
                    entidadId,
                    nivel,
                    ip
                );
            }
        }
    }
}
