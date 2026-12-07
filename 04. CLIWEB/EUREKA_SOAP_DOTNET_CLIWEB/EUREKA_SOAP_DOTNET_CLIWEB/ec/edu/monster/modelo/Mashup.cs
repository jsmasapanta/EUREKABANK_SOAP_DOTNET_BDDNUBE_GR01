using System.Runtime.Serialization;

namespace ec.edu.monster.modelo;

// Mashup: datos que devuelve el servicio SOAP (agencias, comercios QR, pagos y conversión de moneda). Solo get/set.

/// <summary>Agencia del banco con sus coordenadas: el mapa la ubica y OSRM calcula la ruta.</summary>
[DataContract(Namespace = "http://espe.edu.ec/eureka/")]
public class Agencia
{
    [DataMember(Order = 1)] public string Codigo { get; set; } = "";
    [DataMember(Order = 2)] public string Nombre { get; set; } = "";
    [DataMember(Order = 3)] public string Direccion { get; set; } = "";
    [DataMember(Order = 4)] public string Ciudad { get; set; } = "";
    [DataMember(Order = 5)] public string Provincia { get; set; } = "";
    [DataMember(Order = 6)] public string Telefono { get; set; } = "";
    [DataMember(Order = 7)] public string Correo { get; set; } = "";
    [DataMember(Order = 8)] public decimal Latitud { get; set; }
    [DataMember(Order = 9)] public decimal Longitud { get; set; }
    [DataMember(Order = 10)] public string Horario { get; set; } = "";
    [DataMember(Order = 11)] public string Servicios { get; set; } = "";
}

/// <summary>Comercio identificado por su código QR.</summary>
[DataContract(Namespace = "http://espe.edu.ec/eureka/")]
public class Comercio
{
    [DataMember(Order = 1)] public string Codigo { get; set; } = "";
    [DataMember(Order = 2)] public string Nombre { get; set; } = "";
    [DataMember(Order = 3)] public string Ruc { get; set; } = "";
    [DataMember(Order = 4)] public string Direccion { get; set; } = "";
    [DataMember(Order = 5)] public string Telefono { get; set; } = "";
    [DataMember(Order = 6)] public string ContenidoQr { get; set; } = "";
    /// <summary>Importe fijo si el QR es un cobro (0 = QR fijo del comercio: el cliente escribe el importe).</summary>
    [DataMember(Order = 7)] public decimal ImporteCobro { get; set; }
    [DataMember(Order = 8)] public DateTime? VenceCobro { get; set; }
}

/// <summary>Cobro QR que genera el comercio: importe fijo, vence en 10 minutos y se paga una sola vez.</summary>
[DataContract(Namespace = "http://espe.edu.ec/eureka/")]
public class CobroQr
{
    [DataMember(Order = 1)] public string Token { get; set; } = "";
    [DataMember(Order = 2)] public string ContenidoQr { get; set; } = "";
    [DataMember(Order = 3)] public string CodigoComercio { get; set; } = "";
    [DataMember(Order = 4)] public string Comercio { get; set; } = "";
    [DataMember(Order = 5)] public decimal Importe { get; set; }
    [DataMember(Order = 6)] public string Moneda { get; set; } = "USD";
    [DataMember(Order = 7)] public DateTime Creado { get; set; }
    [DataMember(Order = 8)] public DateTime Vence { get; set; }
    /// <summary>PENDIENTE, PAGADA, VENCIDA o ANULADA.</summary>
    [DataMember(Order = 9)] public string Estado { get; set; } = "";
    [DataMember(Order = 10)] public string ReferenciaPago { get; set; } = "";
}

/// <summary>Pantalla Cobrar con QR (lado del comercio).</summary>
public class CobroQrViewModel
{
    public IList<Comercio> Comercios { get; set; } = new List<Comercio>();
    public string? CodigoComercio { get; set; }
    public string? Importe { get; set; }
    public CobroQr? Cobro { get; set; }
    public string? Error { get; set; }
}

/// <summary>Pago QR (comprobante e historial).</summary>
[DataContract(Namespace = "http://espe.edu.ec/eureka/")]
public class Pago
{
    [DataMember(Order = 1)] public string Referencia { get; set; } = "";
    [DataMember(Order = 2)] public DateTime Fecha { get; set; }
    [DataMember(Order = 3)] public string Cuenta { get; set; } = "";
    [DataMember(Order = 4)] public string Cliente { get; set; } = "";
    [DataMember(Order = 5)] public string Comercio { get; set; } = "";
    [DataMember(Order = 6)] public string Ruc { get; set; } = "";
    [DataMember(Order = 7)] public decimal Importe { get; set; }
    [DataMember(Order = 8)] public string Moneda { get; set; } = "USD";
    [DataMember(Order = 9)] public string Estado { get; set; } = "";
    [DataMember(Order = 10)] public int Movimiento { get; set; }
    [DataMember(Order = 11)] public string Empleado { get; set; } = "";
    [DataMember(Order = 12)] public decimal? SaldoCuenta { get; set; }
}

/// <summary>Datos de la operación SOAP registrarPagoQr.</summary>
public class SolicitudPagoQr
{
    public string CodigoQr { get; set; } = "";
    public string Cuenta { get; set; } = "";
    public string ClaveCuenta { get; set; } = "";
    public decimal Importe { get; set; }
    public string CodEmpleado { get; set; } = "";
    public string ClaveIdempotencia { get; set; } = "";
}

/// <summary>Saldo convertido a otra moneda con la tasa de la API Frankfurter.</summary>
[DataContract(Namespace = "http://espe.edu.ec/eureka/")]
public class Conversion
{
    [DataMember(Order = 1)] public string Cuenta { get; set; } = "";
    [DataMember(Order = 2)] public decimal SaldoUsd { get; set; }
    [DataMember(Order = 3)] public string Moneda { get; set; } = "";
    [DataMember(Order = 4)] public decimal Tasa { get; set; }
    [DataMember(Order = 5)] public decimal SaldoConvertido { get; set; }
    [DataMember(Order = 6)] public string FechaTasa { get; set; } = "";
    [DataMember(Order = 7)] public string Fuente { get; set; } = "";
}

// ---------- Modelos de las vistas del mashup ----------

/// <summary>Pantalla Pagar con QR: escaneo, datos del pago y comprobante.</summary>
public class PagoQrViewModel
{
    /// <summary>Lo leído del QR (EUREKABANK|PAY|token) o escrito a mano.</summary>
    public string? Codigo { get; set; }
    public Comercio? Comercio { get; set; }
    public string? Cuenta { get; set; }
    /// <summary>Clave de 6 dígitos de la cuenta; nunca se vuelve a mostrar en la página.</summary>
    public string? ClaveCuenta { get; set; }
    public string? Importe { get; set; }
    /// <summary>Identificador de este intento de pago: si se reenvía el formulario el servidor no cobra dos veces.</summary>
    public string? ClaveIdempotencia { get; set; }
    public Pago? Comprobante { get; set; }
    public string? Error { get; set; }
}

/// <summary>Historial de pagos QR de una cuenta.</summary>
public class PagosViewModel
{
    public string? Cuenta { get; set; }
    public IList<Pago> Pagos { get; set; } = new List<Pago>();
    public string? Error { get; set; }
}

/// <summary>Mapa de agencias: la lista va como JSON a la página (Leaflet + OSRM trabajan en el navegador).</summary>
public class AgenciasViewModel
{
    public IList<Agencia> Agencias { get; set; } = new List<Agencia>();
    public string? Error { get; set; }
}
