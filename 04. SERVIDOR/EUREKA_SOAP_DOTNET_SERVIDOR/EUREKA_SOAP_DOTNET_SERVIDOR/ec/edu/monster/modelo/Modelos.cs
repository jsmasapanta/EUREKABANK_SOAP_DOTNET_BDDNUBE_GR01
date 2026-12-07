using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace ec.edu.monster.modelo
{
    public static class Constantes
    {
        /// <summary>
        /// Namespace XML del servicio. Los clientes deben usar exactamente este valor
        /// (por ejemplo en el sobre SOAP que arma el cliente móvil).
        /// </summary>
        public const string NamespaceServicio = "http://espe.edu.ec/eureka/";

        /// <summary>Códigos de TipoMovimiento usados por el servicio.</summary>
        public const string TipoDeposito = "003";
        public const string TipoRetiro = "004";
        public const string TipoTransferenciaIngreso = "008";
        public const string TipoTransferenciaSalida = "009";
        public const string TipoPagoQr = "011";
        public const string TipoCobroQr = "012";
    }

    // ---------- Mashup: agencias, pagos QR y conversión de moneda ----------

    /// <summary>Agencia del banco con sus coordenadas (tabla Agencia). El mapa la ubica y OSRM calcula la ruta hacia ella.</summary>
    [DataContract(Namespace = Constantes.NamespaceServicio)]
    public class Agencia
    {
        [DataMember(Order = 1)] public string Codigo { get; set; }
        [DataMember(Order = 2)] public string Nombre { get; set; }
        [DataMember(Order = 3)] public string Direccion { get; set; }
        [DataMember(Order = 4)] public string Ciudad { get; set; }
        [DataMember(Order = 5)] public string Provincia { get; set; }
        [DataMember(Order = 6)] public string Telefono { get; set; }
        [DataMember(Order = 7)] public string Correo { get; set; }
        [DataMember(Order = 8)] public decimal Latitud { get; set; }
        [DataMember(Order = 9)] public decimal Longitud { get; set; }
        [DataMember(Order = 10)] public string Horario { get; set; }
        [DataMember(Order = 11)] public string Servicios { get; set; }
    }

    /// <summary>Comercio identificado por un código QR. No incluye la cuenta receptora: el cliente no la necesita ver.</summary>
    [DataContract(Namespace = Constantes.NamespaceServicio)]
    public class Comercio
    {
        [DataMember(Order = 1)] public string Codigo { get; set; }
        [DataMember(Order = 2)] public string Nombre { get; set; }
        [DataMember(Order = 3)] public string Ruc { get; set; }
        [DataMember(Order = 4)] public string Direccion { get; set; }
        [DataMember(Order = 5)] public string Telefono { get; set; }
        /// <summary>Texto que va dentro del QR: EUREKABANK|PAY|token (fijo) o EUREKABANK|COBRO|token (cobro).</summary>
        [DataMember(Order = 6)] public string ContenidoQr { get; set; }
        /// <summary>Importe fijo si el QR es un cobro; 0 si es el QR fijo del comercio (el cliente escribe el importe).</summary>
        [DataMember(Order = 7)] public decimal ImporteCobro { get; set; }
        /// <summary>Hasta cuándo vale el cobro (solo en cobros QR).</summary>
        [DataMember(Order = 8)] public DateTime? VenceCobro { get; set; }
    }

    /// <summary>Cobro QR que genera el comercio (tabla SolicitudPagoQR): importe fijo, vence y se paga una sola vez.</summary>
    [DataContract(Namespace = Constantes.NamespaceServicio)]
    public class CobroQr
    {
        [DataMember(Order = 1)] public string Token { get; set; }
        /// <summary>Texto del QR: EUREKABANK|COBRO|token.</summary>
        [DataMember(Order = 2)] public string ContenidoQr { get; set; }
        [DataMember(Order = 3)] public string CodigoComercio { get; set; }
        [DataMember(Order = 4)] public string Comercio { get; set; }
        [DataMember(Order = 5)] public decimal Importe { get; set; }
        [DataMember(Order = 6)] public string Moneda { get; set; }
        [DataMember(Order = 7)] public DateTime Creado { get; set; }
        [DataMember(Order = 8)] public DateTime Vence { get; set; }
        /// <summary>PENDIENTE, PAGADA, VENCIDA o ANULADA.</summary>
        [DataMember(Order = 9)] public string Estado { get; set; }
        /// <summary>Referencia del pago cuando ya fue pagado.</summary>
        [DataMember(Order = 10)] public string ReferenciaPago { get; set; }
    }

    /// <summary>Pago QR registrado (tabla Pago). Es también el comprobante.</summary>
    [DataContract(Namespace = Constantes.NamespaceServicio)]
    public class Pago
    {
        [DataMember(Order = 1)] public string Referencia { get; set; }
        [DataMember(Order = 2)] public DateTime Fecha { get; set; }
        [DataMember(Order = 3)] public string Cuenta { get; set; }
        [DataMember(Order = 4)] public string Cliente { get; set; }
        [DataMember(Order = 5)] public string Comercio { get; set; }
        [DataMember(Order = 6)] public string Ruc { get; set; }
        [DataMember(Order = 7)] public decimal Importe { get; set; }
        [DataMember(Order = 8)] public string Moneda { get; set; }
        [DataMember(Order = 9)] public string Estado { get; set; }
        [DataMember(Order = 10)] public int Movimiento { get; set; }
        [DataMember(Order = 11)] public string Empleado { get; set; }
        /// <summary>Saldo de la cuenta de origen después del pago (solo en la respuesta del pago; 0 en el historial).</summary>
        [DataMember(Order = 12)] public decimal SaldoCuenta { get; set; }
    }

    /// <summary>Datos de registrarPagoQr (lo arma el servicio SOAP con los parámetros de la operación).</summary>
    public class SolicitudPagoQr
    {
        /// <summary>Lo leído del QR (EUREKABANK|PAY|token) o el token solo.</summary>
        public string CodigoQr { get; set; }
        public string Cuenta { get; set; }
        /// <summary>Clave de 6 dígitos de la cuenta: es la autorización del cliente dueño de la cuenta.</summary>
        public string ClaveCuenta { get; set; }
        public decimal Importe { get; set; }
        public string CodEmpleado { get; set; }
        /// <summary>Identificador único que genera el cliente por cada intento de pago: un reenvío no cobra dos veces.</summary>
        public string ClaveIdempotencia { get; set; }
    }

    /// <summary>Respuesta de convertirSaldo: saldo de la cuenta en otra moneda con la tasa de Frankfurter.</summary>
    [DataContract(Namespace = Constantes.NamespaceServicio)]
    public class Conversion
    {
        [DataMember(Order = 1)] public string Cuenta { get; set; }
        [DataMember(Order = 2)] public decimal SaldoUsd { get; set; }
        [DataMember(Order = 3)] public string Moneda { get; set; }
        [DataMember(Order = 4)] public decimal Tasa { get; set; }
        [DataMember(Order = 5)] public decimal SaldoConvertido { get; set; }
        /// <summary>Fecha de la tasa que publica la fuente (no es cotización en tiempo real).</summary>
        [DataMember(Order = 6)] public string FechaTasa { get; set; }
        [DataMember(Order = 7)] public string Fuente { get; set; }
    }

    /// <summary>Empleado que inició sesión (tabla Empleado). Su código queda en cada movimiento.</summary>
    [DataContract(Namespace = Constantes.NamespaceServicio)]
    public class Empleado
    {
        [DataMember(Order = 1)] public string Codigo { get; set; }
        [DataMember(Order = 2)] public string Usuario { get; set; }
        [DataMember(Order = 3)] public string Nombre { get; set; }
        /// <summary>Token de la sesión: los clientes lo envían en el header SOAP &lt;Token&gt; de las demás operaciones.</summary>
        [DataMember(Order = 4)] public string Token { get; set; }
    }

    /// <summary>Datos de una cuenta con su cliente, moneda y sucursal (tablas Cuenta, Cliente, Moneda, Sucursal).</summary>
    [DataContract(Namespace = Constantes.NamespaceServicio)]
    public class Cuenta
    {
        [DataMember(Order = 1)] public string Codigo { get; set; }
        [DataMember(Order = 2)] public string Cliente { get; set; }
        [DataMember(Order = 3)] public string Moneda { get; set; }
        [DataMember(Order = 4)] public string Sucursal { get; set; }
        [DataMember(Order = 5)] public decimal Saldo { get; set; }
        [DataMember(Order = 6)] public string Estado { get; set; }
        [DataMember(Order = 7)] public DateTime FechaCreacion { get; set; }
        [DataMember(Order = 8)] public int NumeroMovimientos { get; set; }
    }

    /// <summary>Un movimiento de la cuenta (tabla Movimiento + TipoMovimiento).</summary>
    [DataContract(Namespace = Constantes.NamespaceServicio)]
    public class Movimiento
    {
        [DataMember(Order = 1)] public int Numero { get; set; }
        [DataMember(Order = 2)] public DateTime Fecha { get; set; }
        [DataMember(Order = 3)] public string Tipo { get; set; }
        /// <summary>INGRESO o SALIDA.</summary>
        [DataMember(Order = 4)] public string Accion { get; set; }
        [DataMember(Order = 5)] public decimal Importe { get; set; }
        [DataMember(Order = 6)] public string Empleado { get; set; }
        /// <summary>En transferencias, la otra cuenta; vacío en los demás.</summary>
        [DataMember(Order = 7)] public string CuentaReferencia { get; set; }
    }

    /// <summary>
    /// Detalle que viaja dentro del SOAP Fault cuando una petición no se puede atender.
    /// Los clientes muestran "Mensaje" al usuario.
    /// </summary>
    [DataContract(Namespace = Constantes.NamespaceServicio)]
    public class ErrorServicio
    {
        [DataMember(Order = 1)] public string Codigo { get; set; }
        [DataMember(Order = 2)] public string Mensaje { get; set; }

        public ErrorServicio(string codigo, string mensaje)
        {
            Codigo = codigo;
            Mensaje = mensaje;
        }
    }

    /// <summary>Respuesta de obtenerEstado: métricas del monitor (sin claves, tokens ni montos) y sesiones vigentes.</summary>
    [DataContract(Namespace = Constantes.NamespaceServicio)]
    public class EstadoServidor
    {
        [DataMember(Order = 1)] public DateTime Inicio { get; set; }
        [DataMember(Order = 2)] public long SegundosActivo { get; set; }
        [DataMember(Order = 3)] public long TotalPeticiones { get; set; }
        [DataMember(Order = 4)] public long TotalExitosas { get; set; }
        [DataMember(Order = 5)] public int SesionesActivas { get; set; }
        /// <summary>WEB, MOVIL, ESCRITORIO, CONSOLA, PANEL, OTRO.</summary>
        [DataMember(Order = 6)] public List<Conteo> PorCliente { get; set; }
        /// <summary>Deposito, Retiro, Transferencia, Consulta, Movimientos.</summary>
        [DataMember(Order = 7)] public List<Conteo> PorOperacion { get; set; }
        /// <summary>Últimos 60 eventos, el más reciente primero.</summary>
        [DataMember(Order = 8)] public List<EventoMonitor> Eventos { get; set; }
    }

    [DataContract(Namespace = Constantes.NamespaceServicio)]
    public class Conteo
    {
        [DataMember(Order = 1)] public string Nombre { get; set; }
        [DataMember(Order = 2)] public int Cantidad { get; set; }
    }

    /// <summary>Una petición atendida: hora, cliente (X-Cliente), operación y si salió bien.</summary>
    [DataContract(Namespace = Constantes.NamespaceServicio)]
    public class EventoMonitor
    {
        [DataMember(Order = 1)] public DateTime Hora { get; set; }
        [DataMember(Order = 2)] public string Cliente { get; set; }
        [DataMember(Order = 3)] public string Operacion { get; set; }
        [DataMember(Order = 4)] public bool Exito { get; set; }
    }
}
