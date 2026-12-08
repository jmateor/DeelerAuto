---
name: dgii-facturacion-electronica
version: 1.0.0
description: Guía completa y mejores prácticas para Facturación Electrónica e-CF ante la DGII (Dirección General de Impuestos Internos de la República Dominicana). Utilizar al mencionar DGII, e-CF, NCF, comprobantes fiscales, certificados digitales, firma XML-DSig, semilla o timbres.
category: integrations
author: FacturaPro Team
tags:
  - dgii
  - ecf
  - ncf
  - dominican-republic
  - electronic-invoicing
  - xml-dsig
---

# DGII Facturación Electrónica (e-CF) — República Dominicana

Este skill documenta la arquitectura técnica, protocolos de comunicación, reglas de firma digital y especificaciones oficiales para integrar sistemas con la **Dirección General de Impuestos Internos (DGII)** de la República Dominicana según la **Ley 32-23** y la **Norma General 01-2020**.

---

## 1. Ambientes y Endpoints Oficiales

La DGII opera tres ambientes claramente diferenciados:

| Ambiente | Propósito | URL Base e-CF Estándar | URL Base Factura Consumo (FC) | URL Portal Consulta Timbre (Web) |
|---|---|---|---|---|
| **TesteCF** | Desarrollo y Sandbox | `https://ecf.dgii.gov.do/testecf/` | `https://fc.dgii.gov.do/testecf/` | `https://ecf.dgii.gov.do/testecf/ConsultaTimbre` |
| **CerteCF** | Certificación Formal | `https://ecf.dgii.gov.do/certecf/` | `https://fc.dgii.gov.do/certecf/` | `https://ecf.dgii.gov.do/certecf/ConsultaTimbre` |
| **eCF (Prod)**| Operación Real Fiscal| `https://ecf.dgii.gov.do/ecf/` | `https://fc.dgii.gov.do/ecf/` | `https://ecf.dgii.gov.do/ecf/ConsultaTimbre` |

> ⚠️ **Aclaración Importante sobre URLs:**
> - Las URLs base (ej. `https://ecf.dgii.gov.do/testecf/` o `https://ecf.dgii.gov.do/ecf/`) son **APIs técnicas (Web Services)** para comunicación máquina a máquina. Si un usuario las abre en un navegador web (Chrome, Edge), el servidor de la DGII responderá con un error genérico `404 Not Found` porque no contienen páginas HTML de bienvenida.
> - La página visual para consultar e-CF mediante el navegador o código QR es el portal **`ConsultaTimbre`** (o a través del portal principal de la DGII en `https://dgii.gov.do/servicios/consultas/Paginas/NCF.aspx`).

---

## 2. Protocolo de Autenticación OAuth 2.0 + Certificado Digital

Para cualquier interacción protegida con la API de la DGII, se debe obtener un Token Bearer JWT mediante el flujo de 3 pasos:

### Paso 1: Obtener Semilla
- **Método:** `GET {UrlBase}autenticacion/api/autenticacion/semilla`
- **Autenticación requerida:** Ninguna (endpoint público).
- **Estructura XML devuelta por la DGII:**
  ```xml
  <?xml version="1.0" encoding="utf-8"?>
  <SemillaModel xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema">
    <valor>GzUhKkQJGYwukcO8A2WKXCA8...</valor>
    <fecha>2026-09-09T19:17:52.8532221-04:00</fecha>
  </SemillaModel>
  ```
- **Regla de Parsing:** Buscar por `LocalName` insensible a mayúsculas/minúsculas admitiendo indistintamente `<valor>` / `<Semilla>` y `<fecha>` / `<FechaGeneracion>`.

### Paso 2: Firma Digital XML-DSig de la Semilla
- **Certificado:** Archivo `.pfx` o `.p12` emitido por entidad autorizada por INDOTEL (Viafirma, Avansi, etc.) con clave privada.
- **Preservación de Espacios:** `doc.PreserveWhitespace = true;` antes de cargar el XML. De lo contrario, la canonicalización fallará en el servidor de la DGII con *"DigestValue Inválido"*.
- **Algoritmo de Firma:** Obligatoriamente **RSA-SHA256**:
  ```csharp
  signedXml.SignedInfo.SignatureMethod = SignedXml.XmlDsigRSASHA256Url;
  signedXml.SignedInfo.CanonicalizationMethod = SignedXml.XmlDsigC14NTransformUrl;
  ```
- **Transformaciones de Referencia:**
  - `XmlDsigEnvelopedSignatureTransform`
  - `XmlDsigC14NTransform`
  - `DigestMethod = SignedXml.XmlDsigSHA256Url`
- **Compatibilidad Linux / Docker / Windows:**
  Cargar con flags `X509KeyStorageFlags.Exportable | X509KeyStorageFlags.PersistKeySet` con fallback a `X509KeyStorageFlags.MachineKeySet` para evitar fallos de almacenamiento de claves en entornos no interactivos.

### Paso 3: Validar Semilla y Obtener Token
- **Método:** `POST {UrlBase}autenticacion/api/autenticacion/validarsemilla`
- **Formato Requerido:** **`multipart/form-data`** (NUNCA `x-www-form-urlencoded`).
  - Nombre del campo: `"xml"`
  - Nombre de archivo: `"semilla.xml"`
  - Content-Type: `"text/xml"`
- **Respuesta Exitosa (JSON):**
  ```json
  {
    "token": "eyJhbGciOiJSUzI1NiIs...",
    "expira": "2026-09-09T20:46:10Z",
    "expedido": "2026-09-09T19:46:10Z"
  }
  ```
- **Vigencia:** El token tiene una vigencia exacta de 1 hora.

---

## 3. Verificación de Disponibilidad de Servicios (Health Check)

- **Antipatrón Común:** Consultar `https://statusecf.dgii.gov.do/api/estatusservicios/obtenerestatus`. Este dominio exige un `APIKEY` privado que no se otorga por defecto; sin él, devuelve `401 Unauthorized`, bloqueando erróneamente los envíos del sistema.
- **Patrón Recomendado:** Realizar una solicitud `GET` a `{UrlBase}autenticacion/api/autenticacion/semilla`. Si devuelve `200 OK` con un XML válido que contenga `<SemillaModel>`, confirma que la API de la DGII está online y lista para operar.

---

## 4. Tipos de Comprobantes Fiscales Electrónicos (e-CF)

| Tipo | Prefijo | Denominación | Uso / Destino |
|---|---|---|---|
| **31** | `E31` | Factura de Crédito Fiscal | Clientes con RNC para deducir ITBIS/Costos |
| **32** | `E32` | Factura de Consumo | Consumidores finales (si < 250k DOP se envía a `fc.dgii.gov.do`) |
| **33** | `E33` | Nota de Débito | Incremento del valor de una factura previa |
| **34** | `E34` | Nota de Crédito | Anulación o descuento sobre factura previa |
| **41** | `E41` | Comprobante de Compras | Compras a personas no registradas en DGII |
| **43** | `E43` | Gastos Menores | Pagos menores a proveedores informales |
| **44** | `E44` | Regímenes Especiales | Zonas Francas, Embajadas, Diplomáticos |
| **45** | `E45` | Comprobante Gubernamental | Ventas al Estado Dominicano |
| **46** | `E46` | Factura de Exportación | Ventas de bienes o servicios al exterior |
| **47** | `E47` | Pagos al Exterior | Pagos de renta a entidades no residentes |

---

## 5. Estructura de Código QR Oficial (Representación Impresa)

La URL contenida en el código QR del PDF o ticket impreso debe cumplir estrictamente con el formato oficial:

### Facturas Estándar (E31, E33, E34, etc.)
```text
https://ecf.dgii.gov.do/{ambiente}/ConsultaTimbre?RncEmisor={RNC}&RncComprador={RNC}&ENCF={eNCF}&FechaEmision={dd-MM-yyyy}&MontoTotal={0.00}&FechaFirma={dd-MM-yyyy%20HH:mm:ss}&CodigoSeguridad={Hash6}
```

### Facturas de Consumo (E32 < 250,000 DOP)
```text
https://fc.dgii.gov.do/{ambiente}/ConsultaTimbreFC?RncEmisor={RNC}&ENCF={eNCF}&MontoTotal={0.00}&CodigoSeguridad={Hash6}
```
*Donde `{ambiente}` es `testecf` en pruebas y `ecf` en producción.*
*`{Hash6}` son los primeros 6 caracteres del `SignatureValue` de la firma digital.*

---

## 6. Padrón Local de Contribuyentes (RNC / Cédulas)

Para optimizar rendimiento y garantizar disponibilidad sin depender de la red externa en cada venta:
1. El padrón oficial de la DGII (~110 MB / ~780k filas) se importa en la tabla local `RegistrosContribuyentes`.
2. Las consultas en el POS y creación de clientes buscan primero en la base de datos local por RNC/Cédula indexada (`IX_RegistrosContribuyentes_RNC`).
3. El catálogo se actualiza periódicamente mediante importación por lotes desde el archivo ZIP/TXT que publica la DGII.

---

## 7. Modo de Pruebas vs. Modo Producción

- **Modo Pruebas (TesteCF):**
  - Permite emitir e-CF, firmar con certificados reales y recibir `TrackId` oficial de la DGII.
  - **NO tiene validez fiscal:** No afecta el IT-1, formatos 606/607 ni cobro de impuestos.
  - Sirve para validar cumplimiento de esquemas XSD y firma electrónica.
- **Modo Producción (eCF):**
  - Requiere habilitación formal y autorización de rangos en la Oficina Virtual de la DGII.
  - Los comprobantes tienen plena validez tributaria y legal.
