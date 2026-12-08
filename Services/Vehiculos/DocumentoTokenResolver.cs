using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Facturapro.Models;
using Facturapro.Models.Entities;
using Facturapro.Models.Entities.Enums;

namespace Facturapro.Services.Vehiculos
{
    /// <summary>
    /// Resolvedor centralizado de tokens para plantillas de documentos (.docx y .txt).
    /// Expone todas las propiedades de Cliente, Vehículo, Empresa, Factura, Vendedor,
    /// Financiamiento y Calendario con múltiples variantes (PascalCase, snake_case,
    /// UPPERCASE, alias comunes y nombres directos sin prefijo como {{cedula}}, {{calle}}, {{estado_civil}}).
    /// </summary>
    public static class DocumentoTokenResolver
    {
        private static readonly CultureInfo CulturaDO = new("es-DO");

        /// <summary>
        /// Construye el diccionario completo de tokens con StringComparer.OrdinalIgnoreCase.
        /// </summary>
        public static Dictionary<string, string?> ConstruirTokens(
            Vehiculo? vehiculo,
            Cliente? cliente,
            ConfiguracionEmpresa? empresa,
            ApplicationUser? usuario,
            decimal? precio = null,
            decimal? reservaMonto = null,
            string? metodoPago = null,
            DateTime? fecha = null,
            DateTime? fechaEntrega = null,
            string? notas = null,
            string? rutaDescripcion = null,
            string? paradas = null,
            int? kmSalida = null,
            int? kmLlegada = null,
            string? compromisoDescripcion = null,
            DateTime? fechaCumplimiento = null,
            string? condiciones = null,
            int? numeroCuotas = null,
            decimal? montoCuota = null,
            string? frecuencia = null,
            DateTime? fechaPrimeraCuota = null,
            string? garantia = null,
            int? diasGracia = null,
            decimal? porcentajeMora = null)
        {
            var dict = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
            var fechaDoc = fecha ?? DateTime.Now;

            // ================================================================
            // 1. FECHAS Y CALENDARIO
            // ================================================================
            var diaNum = fechaDoc.Day.ToString("00");
            var diaLetras = ConvertirNumeroCorto(fechaDoc.Day);
            var mesNombre = fechaDoc.ToString("MMMM", CulturaDO);
            var mesNombreCap = Capitalizar(mesNombre);
            var mesNum = fechaDoc.Month.ToString("00");
            var anioNum = fechaDoc.Year.ToString();
            var anioLetras = ConvertirNumeroLargo(fechaDoc.Year);
            var fechaCorta = fechaDoc.ToString("dd/MM/yyyy");
            var fechaLarga = $"{diaNum} de {mesNombre} de {anioNum}";
            var fechaFormal = $"a los {diaNum} ({diaLetras}) días del mes de {mesNombre} del año {anioNum} ({anioLetras})";
            var horaActual = DateTime.Now.ToString("hh:mm tt", CulturaDO);

            var ciudadDoc = vehiculo?.Sucursal?.Nombre ?? empresa?.Municipio ?? empresa?.Provincia ?? "Santo Domingo";
            var ciudadFecha = $"{ciudadDoc}, República Dominicana, a los {diaNum} días del mes de {mesNombre} del año {anioNum}";

            Registrar(dict, "Fecha", fechaLarga);
            Registrar(dict, "Fecha_Corta", fechaCorta);
            Registrar(dict, "Fecha_Larga", fechaLarga);
            Registrar(dict, "Fecha_Formal", fechaFormal);
            Registrar(dict, "Fecha_Hoy", fechaLarga);
            Registrar(dict, "Fecha_Actual", fechaLarga);
            Registrar(dict, "Dia", diaNum);
            Registrar(dict, "Dia_Numero", diaNum);
            Registrar(dict, "Dia_Letras", diaLetras);
            Registrar(dict, "Mes", mesNombreCap);
            Registrar(dict, "Mes_Nombre", mesNombreCap);
            Registrar(dict, "Mes_Numero", mesNum);
            Registrar(dict, "Anio", anioNum);
            Registrar(dict, "Ano", anioNum);
            Registrar(dict, "Anio_Letras", anioLetras);
            Registrar(dict, "Ano_Letras", anioLetras);
            Registrar(dict, "Hora", horaActual);
            Registrar(dict, "Ciudad_Fecha", ciudadFecha);

            // ================================================================
            // 2. CLIENTE / COMPRADOR / ADQUIRENTE
            // ================================================================
            if (cliente != null)
            {
                var esJuridica = cliente.TipoPersona == TipoPersonaCliente.PersonaJuridica;
                var nombreCompleto = cliente.NombreCompleto;
                var cedulaRaw = !string.IsNullOrEmpty(cliente.NIF) ? cliente.NIF : (cliente.RNC ?? string.Empty);
                var cedulaFormateada = FormatearCedulaRnc(cedulaRaw);
                var rncRaw = cliente.RNC ?? cliente.NIF ?? string.Empty;
                var rncFormateado = FormatearCedulaRnc(rncRaw);

                // Dirección desglosada
                var (calle, numero, sector, ciudadCli, provCli) = ParsearDireccion(cliente.Direccion, cliente.Ciudad);
                var calleNo = !string.IsNullOrEmpty(numero) && numero != "S/N" ? $"{calle} No. {numero}" : calle;

                // Estado civil y género
                var estadoCivilStr = cliente.EstadoCivil.HasValue ? FormatearEstadoCivil(cliente.EstadoCivil.Value) : "Soltero(a)";
                var generoStr = cliente.Genero.HasValue ? (cliente.Genero.Value == GeneroCliente.Femenino ? "Femenino" : "Masculino") : "Masculino";
                var nacionalidadStr = !string.IsNullOrWhiteSpace(cliente.Nacionalidad) ? cliente.Nacionalidad : "Dominicana";
                var profesionStr = !string.IsNullOrWhiteSpace(cliente.ProfesionOficio) ? cliente.ProfesionOficio : "Empleado(a)";

                // Edad y nacimiento
                var edad = cliente.Edad;
                var edadStr = edad > 0 ? edad.ToString() : "Mayor";
                var edadLetras = edad > 0 ? $"{ConvertirNumeroCorto(edad)} ({edad}) AÑOS" : "MAYOR DE EDAD";
                var fechaNacStr = cliente.FechaNacimiento?.ToString("dd/MM/yyyy") ?? string.Empty;
                var fechaNacLarga = cliente.FechaNacimiento?.ToString("dd 'de' MMMM 'de' yyyy", CulturaDO) ?? string.Empty;

                // Nombres y Cédula / RNC
                Registrar(dict, "Cedula", cedulaFormateada);
                Registrar(dict, "Cedula_Sin_Guiones", LimpiarNumeros(cedulaRaw));
                Registrar(dict, "RNC", rncFormateado);
                Registrar(dict, "RNC_Sin_Guiones", LimpiarNumeros(rncRaw));
                Registrar(dict, "NIF", cedulaRaw);
                Registrar(dict, "Cliente_Cedula", cedulaFormateada);
                Registrar(dict, "Cliente_RNC", rncFormateado);
                Registrar(dict, "Cliente_NIF", cedulaRaw);
                Registrar(dict, "Comprador_Cedula", cedulaFormateada);
                Registrar(dict, "Comprador_RNC", rncFormateado);

                Registrar(dict, "Nombre", nombreCompleto);
                Registrar(dict, "Nombre_Completo", nombreCompleto);
                Registrar(dict, "Cliente_Nombre", nombreCompleto);
                Registrar(dict, "Cliente_Nombre_Primero", cliente.Nombre);
                Registrar(dict, "Cliente_Apellido", cliente.Apellido ?? string.Empty);
                Registrar(dict, "Apellidos", cliente.Apellido ?? string.Empty);
                Registrar(dict, "Cliente_Nombre_Completo", nombreCompleto);
                Registrar(dict, "Comprador", nombreCompleto);
                Registrar(dict, "Comprador_Nombre", nombreCompleto);
                Registrar(dict, "Adquirente", nombreCompleto);

                // Domicilio y Dirección
                Registrar(dict, "Direccion", cliente.Direccion ?? string.Empty);
                Registrar(dict, "Cliente_Direccion", cliente.Direccion ?? string.Empty);
                Registrar(dict, "Domicilio", cliente.Direccion ?? string.Empty);
                Registrar(dict, "Calle", calle);
                Registrar(dict, "Numero", numero);
                Registrar(dict, "No", numero);
                Registrar(dict, "Calle_Numero", calleNo);
                Registrar(dict, "Calle_No", calleNo);
                Registrar(dict, "Sector", sector);
                Registrar(dict, "Ciudad", ciudadCli);
                Registrar(dict, "Cliente_Ciudad", ciudadCli);
                Registrar(dict, "Provincia", provCli);
                Registrar(dict, "Codigo_Postal", cliente.CodigoPostal ?? string.Empty);
                Registrar(dict, "Cliente_CodigoPostal", cliente.CodigoPostal ?? string.Empty);
                Registrar(dict, "Pais", cliente.Pais ?? "República Dominicana");
                Registrar(dict, "Cliente_Pais", cliente.Pais ?? "República Dominicana");

                // Datos civiles y personales
                Registrar(dict, "Estado_Civil", estadoCivilStr);
                Registrar(dict, "Estadocivil", estadoCivilStr);
                Registrar(dict, "Cliente_EstadoCivil", estadoCivilStr);
                Registrar(dict, "Cliente_Estado_Civil", estadoCivilStr);
                Registrar(dict, "Nacionalidad", nacionalidadStr);
                Registrar(dict, "Cliente_Nacionalidad", nacionalidadStr);
                Registrar(dict, "Profesion", profesionStr);
                Registrar(dict, "Oficio", profesionStr);
                Registrar(dict, "Ocupacion", profesionStr);
                Registrar(dict, "Profesion_Oficio", profesionStr);
                Registrar(dict, "Cliente_Profesion", profesionStr);
                Registrar(dict, "Cliente_Oficio", profesionStr);
                Registrar(dict, "Cliente_ProfesionOficio", profesionStr);

                Registrar(dict, "Telefono", cliente.Telefono ?? string.Empty);
                Registrar(dict, "Cliente_Telefono", cliente.Telefono ?? string.Empty);
                Registrar(dict, "Celular", cliente.Telefono ?? string.Empty);
                Registrar(dict, "Email", cliente.Email ?? string.Empty);
                Registrar(dict, "Correo", cliente.Email ?? string.Empty);
                Registrar(dict, "Cliente_Email", cliente.Email ?? string.Empty);

                Registrar(dict, "Genero", generoStr);
                Registrar(dict, "Sexo", generoStr);
                Registrar(dict, "Cliente_Genero", generoStr);
                Registrar(dict, "Fecha_Nacimiento", fechaNacStr);
                Registrar(dict, "Fecha_Nacimiento_Larga", fechaNacLarga);
                Registrar(dict, "Cliente_FechaNacimiento", fechaNacStr);
                Registrar(dict, "Edad", edadStr);
                Registrar(dict, "Edad_Letras", edadLetras);
                Registrar(dict, "Cliente_Edad", edadStr);
                Registrar(dict, "Mayor_De_Edad", "Mayor de edad");

                Registrar(dict, "Tipo_Persona", esJuridica ? "PERSONA JURÍDICA" : "PERSONA NATURAL");
                Registrar(dict, "Cliente_TipoPersona", esJuridica ? "PERSONA JURÍDICA" : "PERSONA NATURAL");

                // Persona Jurídica
                Registrar(dict, "Razon_Social", cliente.RazonSocial ?? cliente.Nombre);
                Registrar(dict, "Cliente_RazonSocial", cliente.RazonSocial ?? cliente.Nombre);
                Registrar(dict, "Registro_Mercantil", cliente.RegistroMercantil ?? string.Empty);
                Registrar(dict, "Cliente_RegistroMercantil", cliente.RegistroMercantil ?? string.Empty);
                Registrar(dict, "Rep_Legal_Nombre", cliente.NombreRepresentanteLegal ?? string.Empty);
                Registrar(dict, "Representante_Legal", cliente.NombreRepresentanteLegal ?? string.Empty);
                Registrar(dict, "Rep_Legal_RNC", FormatearCedulaRnc(cliente.RNCRepresentanteLegal ?? string.Empty));
                Registrar(dict, "Rep_Legal_Cedula", FormatearCedulaRnc(cliente.RNCRepresentanteLegal ?? string.Empty));
                Registrar(dict, "Rep_Legal_Telefono", cliente.TelefonoRepresentante ?? string.Empty);
                Registrar(dict, "Rep_Legal_Email", cliente.EmailRepresentante ?? string.Empty);

                // Licencia de Conducir
                Registrar(dict, "Licencia", cliente.NumeroLicencia ?? string.Empty);
                Registrar(dict, "Licencia_Numero", cliente.NumeroLicencia ?? string.Empty);
                Registrar(dict, "Numero_Licencia", cliente.NumeroLicencia ?? string.Empty);
                Registrar(dict, "Licencia_Categoria", cliente.CategoriaLicencia.HasValue ? cliente.CategoriaLicencia.Value.ToString() : string.Empty);
                Registrar(dict, "Licencia_FechaEmision", cliente.FechaEmisionLicencia?.ToString("dd/MM/yyyy") ?? string.Empty);
                Registrar(dict, "Licencia_FechaVencimiento", cliente.FechaVencimientoLicencia?.ToString("dd/MM/yyyy") ?? string.Empty);
                Registrar(dict, "Licencia_Vencimiento", cliente.FechaVencimientoLicencia?.ToString("dd/MM/yyyy") ?? string.Empty);
                Registrar(dict, "Licencia_Restricciones", cliente.RestriccionesLicencia ?? string.Empty);
                Registrar(dict, "Licencia_Vigente", cliente.LicenciaVigente ? "SÍ" : "NO");

                // Contacto de Emergencia
                Registrar(dict, "Contacto_Emergencia_Nombre", cliente.NombreContactoEmergencia ?? string.Empty);
                Registrar(dict, "Contacto_Emergencia_Telefono", cliente.TelefonoContactoEmergencia ?? string.Empty);
                Registrar(dict, "Contacto_Emergencia_Relacion", cliente.RelacionContactoEmergencia ?? string.Empty);
            }
            else
            {
                Registrar(dict, "Cedula", string.Empty);
                Registrar(dict, "RNC", string.Empty);
                Registrar(dict, "Nombre", string.Empty);
                Registrar(dict, "Cliente_Nombre", string.Empty);
                Registrar(dict, "Direccion", string.Empty);
                Registrar(dict, "Calle", string.Empty);
                Registrar(dict, "Numero", string.Empty);
                Registrar(dict, "No", string.Empty);
                Registrar(dict, "Estado_Civil", "Soltero(a)");
                Registrar(dict, "Nacionalidad", "Dominicana");
                Registrar(dict, "Profesion", string.Empty);
                Registrar(dict, "Oficio", string.Empty);
                Registrar(dict, "Telefono", string.Empty);
                Registrar(dict, "Email", string.Empty);
            }

            // ================================================================
            // 3. VEHÍCULO
            // ================================================================
            if (vehiculo != null)
            {
                var marcaStr = vehiculo.Marca?.Nombre ?? string.Empty;
                var modeloStr = vehiculo.Modelo?.Nombre ?? string.Empty;
                var colorStr = vehiculo.Color?.Nombre ?? string.Empty;
                var descVehiculo = $"{marcaStr} {modeloStr} {vehiculo.Anio}".Trim();
                var vinStr = vehiculo.VIN ?? string.Empty;
                var chasisStr = vehiculo.NumeroChasis ?? vehiculo.VIN ?? string.Empty;
                var placaStr = !string.IsNullOrWhiteSpace(vehiculo.Placa) ? vehiculo.Placa : "En Trámite";
                var motorStr = vehiculo.NumeroMotor ?? string.Empty;
                var tipoVehiculoStr = vehiculo.CategoriaVehiculo?.Nombre ?? "Automóvil / Jeepeta";
                var kilometrajeStr = vehiculo.Kilometraje.ToString("N0", CulturaDO);
                var anioVehiculoStr = vehiculo.Anio.ToString();
                var almacenStr = vehiculo.Almacen != null ? vehiculo.Almacen.Nombre : "Patio Central";
                var sucursalStr = vehiculo.Sucursal?.Nombre ?? "Principal";

                Registrar(dict, "Marca", marcaStr);
                Registrar(dict, "Vehiculo_Marca", marcaStr);
                Registrar(dict, "Modelo", modeloStr);
                Registrar(dict, "Vehiculo_Modelo", modeloStr);
                Registrar(dict, "Marca_Modelo", $"{marcaStr} {modeloStr}".Trim());
                Registrar(dict, "Vehiculo_Descripcion", descVehiculo);
                Registrar(dict, "Descripcion_Vehiculo", descVehiculo);
                Registrar(dict, "Anio", anioVehiculoStr);
                Registrar(dict, "Ano", anioVehiculoStr);
                Registrar(dict, "Vehiculo_Anio", anioVehiculoStr);
                Registrar(dict, "Vehiculo_Ano", anioVehiculoStr);

                Registrar(dict, "VIN", vinStr);
                Registrar(dict, "Vehiculo_VIN", vinStr);
                Registrar(dict, "Chasis", chasisStr);
                Registrar(dict, "Numero_Chasis", chasisStr);
                Registrar(dict, "Vehiculo_Chasis", chasisStr);

                Registrar(dict, "Placa", placaStr);
                Registrar(dict, "Numero_Placa", placaStr);
                Registrar(dict, "Vehiculo_Placa", placaStr);

                Registrar(dict, "Motor", motorStr);
                Registrar(dict, "Numero_Motor", motorStr);
                Registrar(dict, "Vehiculo_Motor", motorStr);

                Registrar(dict, "Color", colorStr);
                Registrar(dict, "Vehiculo_Color", colorStr);
                Registrar(dict, "Tipo_Vehiculo", tipoVehiculoStr);
                Registrar(dict, "Categoria_Vehiculo", tipoVehiculoStr);
                Registrar(dict, "Carroceria", tipoVehiculoStr);

                Registrar(dict, "Cilindrada", vehiculo.Cilindrada ?? string.Empty);
                Registrar(dict, "Vehiculo_Cilindrada", vehiculo.Cilindrada ?? string.Empty);
                Registrar(dict, "Cilindros", vehiculo.Cilindrada ?? string.Empty);
                Registrar(dict, "Transmision", vehiculo.Transmision ?? string.Empty);
                Registrar(dict, "Vehiculo_Transmision", vehiculo.Transmision ?? string.Empty);
                Registrar(dict, "Combustible", vehiculo.Combustible ?? string.Empty);
                Registrar(dict, "Vehiculo_Combustible", vehiculo.Combustible ?? string.Empty);
                Registrar(dict, "Traccion", vehiculo.Traccion ?? string.Empty);
                Registrar(dict, "Vehiculo_Traccion", vehiculo.Traccion ?? string.Empty);

                Registrar(dict, "Kilometraje", kilometrajeStr);
                Registrar(dict, "Km", kilometrajeStr);
                Registrar(dict, "Vehiculo_Kilometraje", kilometrajeStr);

                Registrar(dict, "Puertas", vehiculo.NumeroPuertas?.ToString() ?? string.Empty);
                Registrar(dict, "Numero_Puertas", vehiculo.NumeroPuertas?.ToString() ?? string.Empty);
                Registrar(dict, "Vehiculo_Puertas", vehiculo.NumeroPuertas?.ToString() ?? string.Empty);
                Registrar(dict, "Pasajeros", vehiculo.NumeroPasajeros?.ToString() ?? string.Empty);
                Registrar(dict, "Numero_Pasajeros", vehiculo.NumeroPasajeros?.ToString() ?? string.Empty);
                Registrar(dict, "Vehiculo_Pasajeros", vehiculo.NumeroPasajeros?.ToString() ?? string.Empty);

                Registrar(dict, "Condicion", vehiculo.Condicion ?? "Usado");
                Registrar(dict, "Vehiculo_Condicion", vehiculo.Condicion ?? "Usado");
                Registrar(dict, "Origen", vehiculo.Origen ?? "Consignación");
                Registrar(dict, "Vehiculo_Origen", vehiculo.Origen ?? "Consignación");
                Registrar(dict, "Estado_Vehiculo", vehiculo.Estado ?? "Disponible");

                Registrar(dict, "Almacen", almacenStr);
                Registrar(dict, "Patio", almacenStr);
                Registrar(dict, "Fila", vehiculo.Fila ?? string.Empty);
                Registrar(dict, "Posicion", vehiculo.Posicion ?? string.Empty);
                Registrar(dict, "Sucursal", sucursalStr);
                Registrar(dict, "Sucursal_Nombre", sucursalStr);
                Registrar(dict, "Sucursal_Ciudad", sucursalStr);
            }
            else
            {
                Registrar(dict, "Marca", string.Empty);
                Registrar(dict, "Modelo", string.Empty);
                Registrar(dict, "Chasis", string.Empty);
                Registrar(dict, "VIN", string.Empty);
                Registrar(dict, "Placa", string.Empty);
                Registrar(dict, "Motor", string.Empty);
                Registrar(dict, "Color", string.Empty);
                Registrar(dict, "Anio", string.Empty);
                Registrar(dict, "Ano", string.Empty);
            }

            // ================================================================
            // 4. PRECIOS Y CONDICIONES ECONÓMICAS
            // ================================================================
            var precioVal = precio ?? 0m;
            var reservaVal = reservaMonto ?? 0m;
            var saldoVal = precioVal > reservaVal ? (precioVal - reservaVal) : 0m;

            var precioFormateado = precioVal.ToString("C2", CulturaDO);
            var precioSinSimbolo = precioVal.ToString("N2", CulturaDO);
            var precioEnLetras = NumeroALetrasHelper.ConvertirParaContrato(precioVal);

            var reservaFormateado = reservaVal.ToString("C2", CulturaDO);
            var reservaEnLetras = NumeroALetrasHelper.ConvertirParaContrato(reservaVal);

            var saldoFormateado = saldoVal.ToString("C2", CulturaDO);
            var saldoEnLetras = NumeroALetrasHelper.ConvertirParaContrato(saldoVal);

            var metodoPagoStr = !string.IsNullOrWhiteSpace(metodoPago) ? metodoPago : "Contado";

            Registrar(dict, "Precio", precioFormateado);
            Registrar(dict, "Precio_Venta", precioFormateado);
            Registrar(dict, "Precio_Numero", precioFormateado);
            Registrar(dict, "Precio_Formateado", precioFormateado);
            Registrar(dict, "Precio_Sin_Simbolo", precioSinSimbolo);
            Registrar(dict, "Monto", precioFormateado);
            Registrar(dict, "Monto_Total", precioFormateado);

            Registrar(dict, "Precio_EnLetras", precioEnLetras);
            Registrar(dict, "Precio_En_Letras", precioEnLetras);
            Registrar(dict, "Precio_Letras", precioEnLetras);
            Registrar(dict, "Monto_Letras", precioEnLetras);
            Registrar(dict, "Valor_EnLetras", precioEnLetras);
            Registrar(dict, "Valor_En_Letras", precioEnLetras);

            Registrar(dict, "Reserva", reservaFormateado);
            Registrar(dict, "Reserva_Monto", reservaFormateado);
            Registrar(dict, "Inicial", reservaFormateado);
            Registrar(dict, "Monto_Inicial", reservaFormateado);
            Registrar(dict, "Reserva_EnLetras", reservaEnLetras);
            Registrar(dict, "Reserva_En_Letras", reservaEnLetras);
            Registrar(dict, "Inicial_EnLetras", reservaEnLetras);

            Registrar(dict, "Saldo", saldoFormateado);
            Registrar(dict, "Saldo_Monto", saldoFormateado);
            Registrar(dict, "Saldo_EnLetras", saldoEnLetras);
            Registrar(dict, "Saldo_En_Letras", saldoEnLetras);

            Registrar(dict, "Metodo_Pago", metodoPagoStr);
            Registrar(dict, "Metodopago", metodoPagoStr);
            Registrar(dict, "Forma_Pago", metodoPagoStr);
            Registrar(dict, "Condicion_Pago", metodoPagoStr);

            if (fechaEntrega.HasValue)
            {
                Registrar(dict, "Fecha_Entrega", fechaEntrega.Value.ToString("dd/MM/yyyy"));
                Registrar(dict, "Fecha_Entrega_Larga", fechaEntrega.Value.ToString("dd 'de' MMMM 'de' yyyy", CulturaDO));
            }
            else
            {
                Registrar(dict, "Fecha_Entrega", fechaDoc.AddDays(7).ToString("dd/MM/yyyy"));
                Registrar(dict, "Fecha_Entrega_Larga", fechaDoc.AddDays(7).ToString("dd 'de' MMMM 'de' yyyy", CulturaDO));
            }

            // ================================================================
            // 5. FINANCIAMIENTO / ACUERDO DE PAGO
            // ================================================================
            var cuotasNum = numeroCuotas ?? 12;
            var cuotaVal = montoCuota ?? (cuotasNum > 0 && precioVal > 0 ? Math.Round(precioVal / cuotasNum, 2) : 0m);
            var cuotaFormateada = cuotaVal.ToString("C2", CulturaDO);
            var cuotaEnLetras = NumeroALetrasHelper.ConvertirParaContrato(cuotaVal);
            var fecha1raCuota = fechaPrimeraCuota ?? fechaDoc.AddMonths(1);

            Registrar(dict, "Numero_Cuotas", cuotasNum.ToString());
            Registrar(dict, "Cuotas", cuotasNum.ToString());
            Registrar(dict, "Cantidad_Cuotas", cuotasNum.ToString());
            Registrar(dict, "Monto_Cuota", cuotaFormateada);
            Registrar(dict, "Valor_Cuota", cuotaFormateada);
            Registrar(dict, "Monto_Cuota_EnLetras", cuotaEnLetras);
            Registrar(dict, "Monto_Cuota_Letras", cuotaEnLetras);
            Registrar(dict, "Frecuencia", frecuencia ?? "Mensual");
            Registrar(dict, "Fecha_Primera_Cuota", fecha1raCuota.ToString("dd/MM/yyyy"));
            Registrar(dict, "Garantia", garantia ?? $"Vehículo {vehiculo?.Marca?.Nombre} {vehiculo?.Modelo?.Nombre} Chasis: {vehiculo?.VIN} con oposición prendaria Ley 483");
            Registrar(dict, "Dias_Gracia", (diasGracia ?? 10).ToString());
            Registrar(dict, "Porcentaje_Mora", (porcentajeMora ?? 5m).ToString("F1", CulturaDO));

            // ================================================================
            // 6. CARTA DE RUTA / CARTA COMPROMISO / NOTAS
            // ================================================================
            var kmTot = (kmSalida.HasValue && kmLlegada.HasValue) ? (kmLlegada.Value - kmSalida.Value).ToString("N0", CulturaDO) : "—";
            Registrar(dict, "Ruta_Descripcion", rutaDescripcion ?? string.Empty);
            Registrar(dict, "Paradas", paradas ?? "(Sin paradas intermedias)");
            Registrar(dict, "Km_Salida", kmSalida?.ToString("N0", CulturaDO) ?? "—");
            Registrar(dict, "Km_Llegada", kmLlegada?.ToString("N0", CulturaDO) ?? "—");
            Registrar(dict, "Km_Total", kmTot);

            Registrar(dict, "Compromiso_Descripcion", compromisoDescripcion ?? string.Empty);
            Registrar(dict, "Fecha_Cumplimiento", fechaCumplimiento?.ToString("dd/MM/yyyy") ?? string.Empty);
            Registrar(dict, "Condiciones", condiciones ?? string.Empty);
            Registrar(dict, "Observaciones", notas ?? string.Empty);
            Registrar(dict, "Notas", notas ?? string.Empty);
            Registrar(dict, "Nota", notas ?? string.Empty);

            // ================================================================
            // 7. EMPRESA / CONCESIONARIO / VENDEDOR
            // ================================================================
            var empNombre = !string.IsNullOrWhiteSpace(empresa?.NombreComercial) 
                ? empresa.NombreComercial 
                : (!string.IsNullOrWhiteSpace(empresa?.RazonSocialEmisor) ? empresa.RazonSocialEmisor : "AutoDealer Pro");
            var empRnc = FormatearCedulaRnc(empresa?.RNCEmisor ?? "000-00000-0");
            var empDir = empresa?.DireccionEmisor ?? string.Empty;
            var empTel = empresa?.TelefonoEmisor ?? string.Empty;
            var empEmail = empresa?.CorreoEmisor ?? string.Empty;
            var empCiudad = empresa?.Municipio ?? empresa?.Provincia ?? "Santo Domingo";

            var vendedorNombre = usuario != null ? $"{usuario.Nombre} {usuario.Apellido}".Trim() : "Vendedor";

            Registrar(dict, "Empresa_Nombre", empNombre);
            Registrar(dict, "Empresa", empNombre);
            Registrar(dict, "Dealer", empNombre);
            Registrar(dict, "Concesionario", empNombre);
            Registrar(dict, "Empresa_RNC", empRnc);
            Registrar(dict, "RNC_Empresa", empRnc);
            Registrar(dict, "Empresa_Direccion", empDir);
            Registrar(dict, "Empresa_Telefono", empTel);
            Registrar(dict, "Empresa_Email", empEmail);
            Registrar(dict, "Empresa_Ciudad", empCiudad);

            Registrar(dict, "Vendedor_Nombre", vendedorNombre);
            Registrar(dict, "Vendedor", vendedorNombre);
            Registrar(dict, "Asesor", vendedorNombre);
            Registrar(dict, "Usuario_Creador", vendedorNombre);
            Registrar(dict, "Vendedor_RNC", empRnc);
            Registrar(dict, "Vendedor_Direccion", empDir);

            // Código de contrato único
            var contratoId = $"ACT-{vehiculo?.Id ?? 0:0000}-{DateTime.Now:yyyyMMddHHmmss}";
            Registrar(dict, "Numero_Contrato", contratoId);
            Registrar(dict, "Numero_Documento", contratoId);

            return dict;
        }

        /// <summary>
        /// Registra una clave en el diccionario generando automáticamente sus alias y variaciones:
        /// Nombre original, minúsculas, MAYÚSCULAS, snake_case y variantes sin guiones.
        /// </summary>
        private static void Registrar(Dictionary<string, string?> dict, string clave, string? valor)
        {
            if (string.IsNullOrEmpty(clave)) return;

            var val = valor ?? string.Empty;

            // 1. Clave exacta
            dict[clave] = val;

            // 2. Clave en minúsculas (ej: cedula, estado_civil, calle)
            dict[clave.ToLowerInvariant()] = val;

            // 3. Clave en MAYÚSCULAS (ej: CEDULA, ESTADO_CIVIL, CALLE)
            dict[clave.ToUpperInvariant()] = val;

            // 4. snake_case si viene en PascalCase (ej: ClienteNombre -> cliente_nombre)
            var snake = A_SnakeCase(clave);
            if (!string.Equals(snake, clave, StringComparison.OrdinalIgnoreCase))
            {
                dict[snake] = val;
                dict[snake.ToUpperInvariant()] = val;
            }

            // 5. Sin guiones bajos (ej: Estado_Civil -> EstadoCivil)
            var sinGuion = clave.Replace("_", string.Empty);
            if (!string.Equals(sinGuion, clave, StringComparison.OrdinalIgnoreCase))
            {
                dict[sinGuion] = val;
                dict[sinGuion.ToLowerInvariant()] = val;
                dict[sinGuion.ToUpperInvariant()] = val;
            }
        }

        /// <summary>
        /// Desglosa una dirección dominicana típica en Calle, Número, Sector, Ciudad y Provincia.
        /// </summary>
        private static (string Calle, string Numero, string Sector, string Ciudad, string Provincia) ParsearDireccion(string? dir, string? ciudadParam)
        {
            if (string.IsNullOrWhiteSpace(dir))
            {
                var c = !string.IsNullOrWhiteSpace(ciudadParam) ? ciudadParam : "Santo Domingo";
                return ("S/D", "S/N", "S/S", c, c);
            }

            var texto = dir.Trim();
            var ciudad = !string.IsNullOrWhiteSpace(ciudadParam) ? ciudadParam : "Santo Domingo";
            var provincia = ciudad;
            var sector = "Distrito Nacional";
            var numero = "S/N";
            var calle = texto;

            // Buscar patrón de número: "No. 12", "#45", "No 12", "Num. 12", "Nº 12"
            var matchNo = Regex.Match(texto, @"(?:No\.?|#|Num\.?|Nº)\s*([A-Za-z0-9\-\/]+)", RegexOptions.IgnoreCase);
            if (matchNo.Success)
            {
                numero = matchNo.Groups[1].Value.Trim();
            }

            // Si hay comas, separar componentes: Calle, Sector, Ciudad
            var partes = texto.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (partes.Length >= 1)
            {
                var p0 = partes[0];
                if (matchNo.Success && p0.Contains(matchNo.Value, StringComparison.OrdinalIgnoreCase))
                {
                    var cleanedCalle = Regex.Replace(p0, @"(?:No\.?|#|Num\.?|Nº)\s*[A-Za-z0-9\-\/]+", "", RegexOptions.IgnoreCase).Trim(' ', ',', '#', '.');
                    calle = !string.IsNullOrWhiteSpace(cleanedCalle) ? cleanedCalle : p0;
                }
                else
                {
                    calle = p0;
                }
            }
            if (partes.Length >= 2)
            {
                sector = partes[1];
            }
            if (partes.Length >= 3)
            {
                ciudad = partes[2];
                provincia = ciudad;
            }

            return (calle, numero, sector, ciudad, provincia);
        }

        /// <summary>
        /// Formatea una cédula dominicana (000-0000000-0) o RNC (1-31-12345-6 / 000-00000-0).
        /// </summary>
        public static string FormatearCedulaRnc(string? doc)
        {
            if (string.IsNullOrWhiteSpace(doc)) return string.Empty;
            var digitos = Regex.Replace(doc, @"[^\d]", "");

            if (digitos.Length == 11)
            {
                // Cédula Dominicana: 000-0000000-0
                return $"{digitos.Substring(0, 3)}-{digitos.Substring(3, 7)}-{digitos.Substring(10, 1)}";
            }
            else if (digitos.Length == 9)
            {
                // RNC Empresa 9 dígitos: 1-31-12345-6 o 000-00000-0
                return $"{digitos.Substring(0, 1)}-{digitos.Substring(1, 2)}-{digitos.Substring(3, 5)}-{digitos.Substring(8, 1)}";
            }

            return doc;
        }

        private static string LimpiarNumeros(string? doc)
        {
            if (string.IsNullOrEmpty(doc)) return string.Empty;
            return Regex.Replace(doc, @"[^\d]", "");
        }

        private static string FormatearEstadoCivil(EstadoCivilCliente ec)
        {
            return ec switch
            {
                EstadoCivilCliente.Soltero => "Soltero(a)",
                EstadoCivilCliente.Casado => "Casado(a)",
                EstadoCivilCliente.UnionLibre => "Unión Libre",
                EstadoCivilCliente.Divorciado => "Divorciado(a)",
                EstadoCivilCliente.Viudo => "Viudo(a)",
                _ => "Soltero(a)"
            };
        }

        private static string Capitalizar(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            return char.ToUpper(s[0]) + s.Substring(1);
        }

        private static string A_SnakeCase(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            return Regex.Replace(s, "([a-z0-9])([A-Z])", "$1_$2").ToLowerInvariant();
        }

        private static string ConvertirNumeroCorto(int n)
        {
            var unidades = new[] { "CERO", "UNO", "DOS", "TRES", "CUATRO", "CINCO", "SEIS", "SIETE", "OCHO", "NUEVE", "DIEZ",
                                   "ONCE", "DOCE", "TRECE", "CATORCE", "QUINCE", "DIECISÉIS", "DIECISIETE", "DIECIOCHO", "DIECINUEVE",
                                   "VEINTE", "VEINTIUNO", "VEINTIDÓS", "VEINTITRÉS", "VEINTICUATRO", "VEINTICINCO", "VEINTISÉIS", "VEINTISIETE", "VEINTIOCHO", "VEINTINUEVE", "TREINTA", "TREINTA Y UNO" };
            if (n >= 0 && n < unidades.Length)
                return unidades[n];
            return n.ToString();
        }

        private static string ConvertirNumeroLargo(int n)
        {
            if (n == 2026) return "DOS MIL VEINTISÉIS";
            if (n == 2025) return "DOS MIL VEINTICINCO";
            if (n == 2027) return "DOS MIL VEINTISIETE";
            if (n == 2024) return "DOS MIL VEINTICUATRO";
            if (n >= 2000 && n < 2100) return $"DOS MIL {ConvertirNumeroCorto(n - 2000)}";
            return n.ToString();
        }
    }
}
