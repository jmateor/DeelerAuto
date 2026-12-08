using Facturapro.Data;
using Facturapro.Models.Entities;
using Facturapro.Models.Entities.Enums;
using Facturapro.Models.ViewModels;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace Facturapro.Services.Clientes
{
    /// <summary>
    /// Validador del checklist KYC al generar un documento de venta.
    /// Devuelve un <c>KycChecklistViewModel</c> con (EsValido, Faltantes, Advertencias).
    /// Los documentos requeridos por categoría vienen de <c>TipoDocumentoExpedienteCatalog</c>.
    /// </summary>
    public interface IClienteKycValidator
    {
        Task<KycChecklistViewModel> ValidarAsync(int clienteId, int vehiculoId, TipoDocumentoExpediente tipoDocumento);
    }

    public class ClienteKycValidator : IClienteKycValidator
    {
        private readonly ApplicationDbContext _context;

        public ClienteKycValidator(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<KycChecklistViewModel> ValidarAsync(int clienteId, int vehiculoId, TipoDocumentoExpediente tipo)
        {
            var cliente = await _context.Clientes
                .Include(c => c.Documentos)
                .FirstOrDefaultAsync(c => c.Id == clienteId);
            if (cliente == null) return KycChecklistViewModel.Invalido("Cliente no existe");

            var vehiculo = await _context.Vehiculos
                .Include(v => v.Marca).Include(v => v.Modelo)
                .FirstOrDefaultAsync(v => v.Id == vehiculoId);
            if (vehiculo == null) return KycChecklistViewModel.Invalido("Vehículo no existe");

            var meta = TipoDocumentoExpedienteCatalog.GetByTipo(tipo);
            if (meta == null) return KycChecklistViewModel.Invalido($"Tipo de documento no reconocido: {tipo}");

            var docRequeridos = meta.DocumentosRequeridosCliente ?? Array.Empty<TipoDocumentoCliente>();
            var checklist = new KycChecklistViewModel
            {
                ClienteId = clienteId,
                VehiculoId = vehiculoId,
                TipoDocumento = tipo,
                TipoDocumentoNombre = meta.Nombre,
                DocumentosRequeridos = docRequeridos.ToList(),
                ClienteNombre = cliente.NombreCompleto,
                VehiculoDescripcion = $"{vehiculo.Marca?.Nombre} {vehiculo.Modelo?.Nombre} {vehiculo.Anio}"
            };

            // 1. Verificar documentos subidos
            foreach (var docReq in docRequeridos)
            {
                if (docReq == TipoDocumentoCliente.RncEmpresa && cliente.TipoPersona != TipoPersonaCliente.PersonaJuridica)
                    continue; // RNC empresa solo si es persona jurídica

                var subido = cliente.Documentos.FirstOrDefault(d => d.TipoDocumento == docReq);
                if (subido == null)
                {
                    checklist.Faltantes.Add($"FALTA: {GetNombreDocumento(docReq)}");
                }
                else
                {
                    if (subido.Estado == EstadoDocumentoCliente.Vencido)
                        checklist.Faltantes.Add($"FALTA: {GetNombreDocumento(docReq)} (vencido el {subido.FechaVencimiento:dd/MM/yyyy})");
                    else if (subido.Estado == EstadoDocumentoCliente.Rechazado)
                        checklist.Faltantes.Add($"FALTA: {GetNombreDocumento(docReq)} (rechazado)");
                    else
                        checklist.DocumentosSubidos.Add(docReq);
                }
            }

            // 2. Edad mínima
            if (cliente.FechaNacimiento.HasValue && cliente.Edad < 18)
                checklist.Faltantes.Add("El cliente debe ser mayor de 18 años");

            // 3. Validaciones de licencia
            if (docRequeridos.Contains(TipoDocumentoCliente.LicenciaAnverso))
            {
                if (string.IsNullOrEmpty(cliente.NumeroLicencia))
                    checklist.Faltantes.Add("Licencia: falta número");
                if (!cliente.FechaVencimientoLicencia.HasValue)
                    checklist.Faltantes.Add("Licencia: falta fecha de vencimiento");
                else if (!cliente.LicenciaVigente)
                    checklist.Faltantes.Add("Licencia: está vencida");
                else if (cliente.DiasParaVencimientoLicencia < 30)
                    checklist.Advertencias.Add($"⚠️ Licencia vence en {cliente.DiasParaVencimientoLicencia} días");

                // Categoría de licencia
                if (cliente.CategoriaLicencia.HasValue
                    && cliente.CategoriaLicencia < CategoriaLicenciaINTRANT.Particulares
                    && tipo != TipoDocumentoExpediente.CartaRuta) // CartaRuta admite cualquier categoría
                    checklist.Advertencias.Add($"⚠️ Licencia categoría {cliente.CategoriaLicencia} (puede no aplicar para vehículos particulares)");
            }

            // 4. Persona jurídica
            if (cliente.TipoPersona == TipoPersonaCliente.PersonaJuridica)
            {
                if (string.IsNullOrEmpty(cliente.RegistroMercantil))
                    checklist.Faltantes.Add("Persona jurídica: falta Registro Mercantil");
                if (string.IsNullOrEmpty(cliente.RNCRepresentanteLegal))
                    checklist.Faltantes.Add("Persona jurídica: falta RNC del representante legal");
            }

            // 5. Riesgo
            if (cliente.ListaRiesgo)
                checklist.Faltantes.Add("Cliente en lista de riesgo. ESCALAR a Gerencia antes de continuar.");
            if (cliente.PerfilRiesgo == PerfilRiesgoCliente.Critico)
                checklist.Advertencias.Add("⚠️ Cliente con perfil de riesgo CRÍTICO");

            checklist.EsValido = !checklist.Faltantes.Any();
            return checklist;
        }

        private static string GetNombreDocumento(TipoDocumentoCliente tipo)
        {
            var memberInfo = tipo.GetType().GetMember(tipo.ToString());
            if (memberInfo.Length > 0)
            {
                var attrs = memberInfo[0].GetCustomAttributes(typeof(DisplayAttribute), false);
                if (attrs.Length > 0) return ((DisplayAttribute)attrs[0]).Name ?? tipo.ToString();
            }
            return tipo.ToString();
        }
    }
}
