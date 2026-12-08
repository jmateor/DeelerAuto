using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace Facturapro.Models.Entities.Enums
{
    // ========================================================================
    // ENUMS DEL MÓDULO DE VEHÍCULOS — AutoDealer Pro
    // ========================================================================

    /// <summary>
    /// Estado del ciclo de vida de un vehículo dentro del dealer.
    /// Transiciones permitidas se controlan en VehiculoService.CambiarEstadoAsync.
    /// </summary>
    public enum EstadoVehiculo
    {
        [Display(Name = "Recibido")]          Recibido = 1,
        [Display(Name = "En Custodia")]       EnCustodia = 2,
        [Display(Name = "En Reparación")]     EnReparacion = 3,
        [Display(Name = "Listo para Venta")]  ListoParaVenta = 4,
        [Display(Name = "Disponible")]        Disponible = 5,
        [Display(Name = "Reservado")]         Reservado = 6,
        [Display(Name = "En Negociación")]    EnNegociacion = 7,
        [Display(Name = "Vendido")]           Vendido = 8,
        [Display(Name = "Entregado")]         Entregado = 9,
        [Display(Name = "Retenido")]          Retenido = 10
    }

    /// <summary>
    /// Origen del vehículo en inventario.
    /// </summary>
    public enum OrigenVehiculo
    {
        [Display(Name = "Consignación")]      Consignacion = 1,
        [Display(Name = "Compra Directa")]    CompraDirecta = 2,
        [Display(Name = "Trade-In")]          TradeIn = 3,
        [Display(Name = "Recuperado")]        Recuperado = 4,
        [Display(Name = "Financiamiento")]    Financiamiento = 5
    }

    /// <summary>
    /// Condición comercial del vehículo.
    /// </summary>
    public enum CondicionVehiculo
    {
        [Display(Name = "Nuevo")]         Nuevo = 1,
        [Display(Name = "Usado")]         Usado = 2,
        [Display(Name = "Certificado")]   Certificado = 3
    }

    /// <summary>
    /// Tipo de cliente para un dealer de vehículos.
    /// Se almacena en Cliente.TipoCliente como int (default 1=Comprador).
    /// </summary>
    public enum TipoClienteDealer
    {
        [Display(Name = "Comprador")]      Comprador = 1,
        [Display(Name = "Vendedor")]      Vendedor = 2,
        [Display(Name = "Consignatario")] Consignatario = 3,
        [Display(Name = "Financiera")]    Financiera = 4,
        [Display(Name = "Notario")]       Notario = 5,
        [Display(Name = "Perito")]        Perito = 6,
        [Display(Name = "Gestor")]        Gestor = 7,
        [Display(Name = "Transportista")] Transportista = 8
    }

    /// <summary>
    /// Tipos de documento asociados al expediente del vehículo.
    /// </summary>
    public enum TipoDocumentoVehiculo
    {
        [Display(Name = "Título de Propiedad")] TituloPropiedad = 1,
        [Display(Name = "Placa")]                Placa = 2,
        [Display(Name = "Seguro")]               Seguro = 3,
        [Display(Name = "Verificación")]         Verificacion = 4,
        [Display(Name = "Matrícula")]            Matricula = 5,
        [Display(Name = "Cédula Anterior")]      CedulaAnterior = 6,
        [Display(Name = "Contrato Firmado")]     ContratoFirmado = 7,
        [Display(Name = "Acto de Venta")]        ActoVenta = 8,
        [Display(Name = "Contrato Compra-Venta")] ContratoCompraventa = 9,
        [Display(Name = "Otro")]                 Otro = 99
    }

    /// <summary>
    /// Tipos de evento del timeline del vehículo.
    /// Se almacenan en VehiculoEvento.TipoEvento como string (no int) para legibilidad en BD.
    /// </summary>
    public static class TipoEventoVehiculo
    {
        public const string Recepcion            = "Recepcion";
        public const string CambioEstado         = "CambioEstado";
        public const string IngresoPatio         = "IngresoPatio";
        public const string CambioPatio          = "CambioPatio";
        public const string IngresoTaller        = "IngresoTaller";
        public const string SalidaTaller         = "SalidaTaller";
        public const string FotoSubida           = "FotoSubida";
        public const string DocumentoSubido      = "DocumentoSubido";
        public const string Reserva              = "Reserva";
        public const string LiberacionReserva    = "LiberacionReserva";
        public const string PromocionAplicada    = "PromocionAplicada";
        public const string PrecioModificado     = "PrecioModificado";
        public const string ComisionModificada   = "ComisionModificada";
        public const string CotizacionGenerada   = "CotizacionGenerada";
        public const string Venta                = "Venta";
        public const string Entrega              = "Entrega";
        public const string Nota                 = "Nota";
        public const string DocumentoGenerado    = "DocumentoGenerado";
        public const string DocumentoEliminado   = "DocumentoEliminado";
        public const string ComisionCalculada   = "ComisionCalculada";
        public const string ComisionPagada      = "ComisionPagada";
        public const string ComisionCancelada   = "ComisionCancelada";
        public const string SolicitudFinanciamientoCreada = "SolicitudFinanciamientoCreada";
        public const string SolicitudFinanciamientoEnviada = "SolicitudFinanciamientoEnviada";
        public const string SolicitudFinanciamientoAprobada = "SolicitudFinanciamientoAprobada";
        public const string SolicitudFinanciamientoRechazada = "SolicitudFinanciamientoRechazada";
        public const string SolicitudFinanciamientoDesistida = "SolicitudFinanciamientoDesistida";
        public const string GastoRegistrado      = "GastoRegistrado";
        public const string GastoModificado      = "GastoModificado";
        public const string GastoEliminado       = "GastoEliminado";
    }

    /// <summary>
    /// Categorías de documentos del módulo Expedientes.
    /// Se almacenan en VehiculoDocumento.TipoDocumento (string) con el valor del Slug.
    /// El dashboard itera <see cref="TipoDocumentoExpedienteCatalog"/> para mostrar las tarjetas.
    /// </summary>
    public enum TipoDocumentoExpediente
    {
        [Display(Name = "Acto de Venta")]            ActoVenta = 1,
        [Display(Name = "Contrato Compra-Venta")]    ContratoCompraventa = 2,
        [Display(Name = "Carta de Ruta")]            CartaRuta = 3,
        [Display(Name = "Carta Compromiso")]         CartaCompromiso = 4,
        [Display(Name = "Acuerdo de Pago")]          AcuerdoPago = 5
    }

    /// <summary>
    /// Metadatos visuales y operativos de cada categoría de documento del expediente.
    /// Centralizado en una clase estática para que el dashboard, los subcontroladores
    /// y los partials compartan la misma fuente de verdad.
    /// </summary>
    public static class TipoDocumentoExpedienteCatalog
    {
        /// <summary>
        /// Documentos del cliente que se requieren para generar esta categoría de documento de venta.
        /// Se valida vía <c>IClienteKycValidator</c> antes de generar el .docx.
        /// </summary>
        public record Metadata(
            TipoDocumentoExpediente Tipo,
            string Slug,
            string Nombre,
            string Descripcion,
            string Icono,
            string Color,
            string ColorBadge,
            bool Implementado,
            string AccionUrl,
            IReadOnlyList<TipoDocumentoCliente> DocumentosRequeridosCliente
        );

        public static IReadOnlyList<Metadata> GetAll() => new[]
        {
            new Metadata(
                TipoDocumentoExpediente.ActoVenta,
                Slug: "ActoVenta",
                Nombre: "Acto de Venta",
                Descripcion: "Documento legal que formaliza la venta del vehículo entre vendedor y comprador.",
                Icono: "ri-file-shield-2-line",
                Color: "success",
                ColorBadge: "bg-success",
                Implementado: true,
                AccionUrl: "/VehiculosExpedienteActoVenta",
                DocumentosRequeridosCliente: new[] {
                    TipoDocumentoCliente.CedulaAnverso,
                    TipoDocumentoCliente.CedulaReverso,
                    TipoDocumentoCliente.LicenciaAnverso,
                    TipoDocumentoCliente.LicenciaReverso,
                    TipoDocumentoCliente.RncEmpresa
                }
            ),
            new Metadata(
                TipoDocumentoExpediente.ContratoCompraventa,
                Slug: "ContratoCompraventa",
                Nombre: "Contrato Compra-Venta",
                Descripcion: "Contrato completo de compraventa con reserva, saldo y fecha de entrega. Debe ser notariado (Norma DGII 03-25).",
                Icono: "ri-contract-line",
                Color: "primary",
                ColorBadge: "bg-primary",
                Implementado: true,
                AccionUrl: "/VehiculosExpedienteContrato",
                DocumentosRequeridosCliente: new[] {
                    TipoDocumentoCliente.CedulaAnverso,
                    TipoDocumentoCliente.CedulaReverso,
                    TipoDocumentoCliente.LicenciaAnverso,
                    TipoDocumentoCliente.LicenciaReverso,
                    TipoDocumentoCliente.RncEmpresa
                }
            ),
            new Metadata(
                TipoDocumentoExpediente.CartaRuta,
                Slug: "CartaRuta",
                Nombre: "Carta de Ruta",
                Descripcion: "Carta de ruta del vehículo con origen, destino y paradas autorizadas.",
                Icono: "ri-route-line",
                Color: "warning",
                ColorBadge: "bg-warning",
                Implementado: true,
                AccionUrl: "/VehiculosExpedienteCartaRuta",
                DocumentosRequeridosCliente: new[] {
                    TipoDocumentoCliente.CedulaAnverso,
                    TipoDocumentoCliente.LicenciaAnverso
                }
            ),
            new Metadata(
                TipoDocumentoExpediente.CartaCompromiso,
                Slug: "CartaCompromiso",
                Nombre: "Carta Compromiso",
                Descripcion: "Carta de compromiso de pago o de entrega firmada por las partes.",
                Icono: "ri-hand-heart-line",
                Color: "purple",
                ColorBadge: "bg-purple",
                Implementado: true,
                AccionUrl: "/VehiculosExpedienteCartaCompromiso",
                DocumentosRequeridosCliente: new[] {
                    TipoDocumentoCliente.CedulaAnverso
                }
            ),
            new Metadata(
                TipoDocumentoExpediente.AcuerdoPago,
                Slug: "AcuerdoPago",
                Nombre: "Acuerdo de Pago",
                Descripcion: "Acuerdo de pago en cuotas con número de cuotas, monto y fecha de vencimiento.",
                Icono: "ri-money-dollar-box-line",
                Color: "info",
                ColorBadge: "bg-info",
                Implementado: true,
                AccionUrl: "/VehiculosExpedienteAcuerdoPago",
                DocumentosRequeridosCliente: new[] {
                    TipoDocumentoCliente.CedulaAnverso,
                    TipoDocumentoCliente.CedulaReverso,
                    TipoDocumentoCliente.LicenciaAnverso,
                    TipoDocumentoCliente.CartaSaldoFinanciera
                }
            )
        };

        public static Metadata? GetBySlug(string slug) =>
            GetAll().FirstOrDefault(m =>
                string.Equals(m.Slug, slug, StringComparison.OrdinalIgnoreCase));

        public static Metadata? GetByTipo(TipoDocumentoExpediente tipo) =>
            GetAll().FirstOrDefault(m => m.Tipo == tipo);
    }

    // ========================================================================
    // ENUMS DEL MÓDULO CLIENTES + KYC VEHICULAR
    // ========================================================================

    /// <summary>
    /// Tipo de persona del cliente. Determina qué validaciones y qué campos se piden.
    /// Se infiere automáticamente del RNC (9 dígitos → natural, 11 con guiones → jurídica)
    /// pero el usuario puede override.
    /// </summary>
    public enum TipoPersonaCliente
    {
        [Display(Name = "Persona Natural")] PersonaNatural = 1,
        [Display(Name = "Persona Jurídica")] PersonaJuridica = 2
    }

    /// <summary>
    /// Estado civil del cliente. Requerido en actos de venta y contratos notariados
    /// (Ley 301-Notario y costumbre notarial dominicana).
    /// </summary>
    public enum EstadoCivilCliente
    {
        [Display(Name = "Soltero/a")]  Soltero = 1,
        [Display(Name = "Casado/a")]   Casado = 2,
        [Display(Name = "Divorciado/a")] Divorciado = 3,
        [Display(Name = "Viudo/a")]    Viudo = 4,
        [Display(Name = "Unión Libre")] UnionLibre = 5
    }

    /// <summary>
    /// Género del cliente (opcional, autodeclarado).
    /// </summary>
    public enum GeneroCliente
    {
        [Display(Name = "Masculino")]         Masculino = 1,
        [Display(Name = "Femenino")]          Femenino = 2,
        [Display(Name = "Otro")]              Otro = 3,
        [Display(Name = "Prefiero no decir")] PrefieroNoDecir = 4
    }

    /// <summary>
    /// Categorías de licencia de conducir INTRANT (República Dominicana).
    /// <para>00 = Carnet de aprendizaje (16+ años)</para>
    /// <para>01 = Motocicletas (18+ años)</para>
    /// <para>02 = Vehículos particulares (16+ años) — la más común para compradores de dealer</para>
    /// <para>03 = Transporte público de pasajeros</para>
    /// <para>04 = Vehículos pesados / carga</para>
    /// </summary>
    public enum CategoriaLicenciaINTRANT
    {
        [Display(Name = "00 — Aprendizaje")]   Aprendizaje = 0,
        [Display(Name = "01 — Motocicletas")]   Motocicletas = 1,
        [Display(Name = "02 — Particulares")]  Particulares = 2,
        [Display(Name = "03 — Transporte Público")] TransportePublico = 3,
        [Display(Name = "04 — Vehículos Pesados")]   VehiculosPesados = 4
    }

    /// <summary>
    /// Perfil de riesgo crediticio del cliente. Editable manualmente; una integración futura
    /// con bureaus (P1) lo llenaría automáticamente.
    /// </summary>
    public enum PerfilRiesgoCliente
    {
        [Display(Name = "Bajo")]    Bajo = 1,
        [Display(Name = "Medio")]   Medio = 2,
        [Display(Name = "Alto")]    Alto = 3,
        [Display(Name = "Crítico")] Critico = 4
    }

    /// <summary>
    /// Estado de un documento del cliente dentro de su expediente documental.
    /// </summary>
    public enum EstadoDocumentoCliente
    {
        [Display(Name = "Pendiente")] Pendiente = 1,
        [Display(Name = "Válido")]    Valido = 2,
        [Display(Name = "Vencido")]   Vencido = 3,
        [Display(Name = "Rechazado")] Rechazado = 4
    }

    /// <summary>
    /// Tipos de documento asociados al expediente del cliente (KYC).
    /// Cédula anverso/reverso, licencia, RNC, documentos societarios, etc.
    /// </summary>
    public enum TipoDocumentoCliente
    {
        [Display(Name = "Cédula Anverso")]        CedulaAnverso = 1,
        [Display(Name = "Cédula Reverso")]        CedulaReverso = 2,
        [Display(Name = "Licencia Anverso")]      LicenciaAnverso = 3,
        [Display(Name = "Licencia Reverso")]      LicenciaReverso = 4,
        [Display(Name = "RNC de Empresa")]        RncEmpresa = 5,
        [Display(Name = "Registro Mercantil")]   RegistroMercantil = 6,
        [Display(Name = "Acta de Asamblea")]      ActaAsamblea = 7,
        [Display(Name = "Poder Notarial")]        PoderNotarial = 8,
        [Display(Name = "Carta Autorización Timbrada")] CartaAutorizacionTimbrada = 9,
        [Display(Name = "Pasaporte")]             Pasaporte = 10,
        [Display(Name = "Carta de Saldo Financiera")]   CartaSaldoFinanciera = 11,
        [Display(Name = "Comprobante de Domicilio")]     ComprobanteDomicilio = 12,
        [Display(Name = "Carta de Trabajo / Ingresos")]  CartaTrabajoIngresos = 13,
        [Display(Name = "Estados de Cuenta Bancarios")]  EstadosCuentaBancarios = 14,
        [Display(Name = "Referencias Personales / Comerciales")] ReferenciasPersonalesComerciales = 15,
        [Display(Name = "Autorización Consulta Buró")]   AutorizacionBuro = 16,
        [Display(Name = "Título / Matrícula Vehículo (Prenda)")] TituloMatriculaVehiculoPrenda = 17,
        [Display(Name = "Otro")]                  Otro = 99
    }

    /// <summary>
    /// Estado del workflow de una solicitud de financiamiento a una financiera.
    /// Transiciones: Borrador → Enviada → EnRevision → (Aprobada | Rechazada | Desistida).
    /// </summary>
    public enum EstadoSolicitudFinanciamiento
    {
        [Display(Name = "Borrador")]     Borrador = 1,
        [Display(Name = "Enviada")]      Enviada = 2,
        [Display(Name = "En Revisión")]  EnRevision = 3,
        [Display(Name = "Aprobada")]     Aprobada = 4,
        [Display(Name = "Rechazada")]    Rechazada = 5,
        [Display(Name = "Desistida")]    Desistida = 6
    }
}
