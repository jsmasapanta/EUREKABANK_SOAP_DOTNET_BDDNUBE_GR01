using System.Collections.Generic;
using System.ServiceModel;
using ec.edu.monster.modelo;

namespace ec.edu.monster.ws
{
    /// <summary>
    /// Contrato SOAP de EurekaBank. Los importes y saldos viajan como xs:decimal.
    /// Si algo falla (cuenta inexistente, saldo insuficiente, base de datos caída...)
    /// la operación responde un SOAP Fault con ErrorServicio (Codigo, Mensaje).
    /// login devuelve un token; consultarCuenta, traerMovimientos y registrar* lo exigen en el
    /// header SOAP &lt;Token xmlns="http://espe.edu.ec/eureka/"&gt;. obtenerEstado no pide login.
    /// </summary>
    [ServiceContract(Name = "WSEureka", Namespace = Constantes.NamespaceServicio)]
    public interface IWSEureka
    {
        /// <summary>Devuelve el empleado; si usuario o clave no coinciden responde un Fault con los intentos restantes.</summary>
        [OperationContract(Name = "login")]
        [FaultContract(typeof(ErrorServicio))]
        Empleado Login(string usuario, string clave);

        /// <summary>Invalida el token de la sesión. Devuelve false si ya no existía.</summary>
        [OperationContract(Name = "cerrarSesion")]
        [FaultContract(typeof(ErrorServicio))]
        bool CerrarSesion(string token);

        /// <summary>Métricas del monitor para el panel. No pide login ni cuenta como petición.</summary>
        [OperationContract(Name = "obtenerEstado")]
        EstadoServidor ObtenerEstado();

        [OperationContract(Name = "consultarCuenta")]
        [FaultContract(typeof(ErrorServicio))]
        Cuenta ConsultarCuenta(string cuenta);

        [OperationContract(Name = "traerMovimientos")]
        [FaultContract(typeof(ErrorServicio))]
        List<Movimiento> TraerMovimientos(string cuenta);

        /// <summary>Devuelve el nuevo saldo de la cuenta.</summary>
        [OperationContract(Name = "registrarDeposito")]
        [FaultContract(typeof(ErrorServicio))]
        decimal RegistrarDeposito(string cuenta, decimal importe, string codEmpleado);

        /// <summary>Devuelve el nuevo saldo de la cuenta.</summary>
        [OperationContract(Name = "registrarRetiro")]
        [FaultContract(typeof(ErrorServicio))]
        decimal RegistrarRetiro(string cuenta, decimal importe, string codEmpleado);

        /// <summary>Devuelve el nuevo saldo de la cuenta de origen.</summary>
        [OperationContract(Name = "registrarTransferencia")]
        [FaultContract(typeof(ErrorServicio))]
        decimal RegistrarTransferencia(string cuentaOrigen, string cuentaDestino, decimal importe, string codEmpleado);

        // ---------- Mashup: agencias (mapa y rutas), pagos QR y conversión de moneda ----------

        /// <summary>Agencias activas con latitud y longitud (el cliente calcula la ruta con OSRM).</summary>
        [OperationContract(Name = "listarAgencias")]
        [FaultContract(typeof(ErrorServicio))]
        List<Agencia> ListarAgencias();

        /// <summary>Comercios con el contenido de su QR (pestaña Comercios QR del panel).</summary>
        [OperationContract(Name = "listarComercios")]
        [FaultContract(typeof(ErrorServicio))]
        List<Comercio> ListarComercios();

        /// <summary>Identifica al comercio a partir de lo leído del QR (EUREKABANK|PAY|token) o del token solo.</summary>
        [OperationContract(Name = "identificarComercio")]
        [FaultContract(typeof(ErrorServicio))]
        Comercio IdentificarComercio(string codigoQr);

        /// <summary>El comercio genera un cobro QR: importe fijo, vence en 10 minutos y se paga una sola vez.</summary>
        [OperationContract(Name = "generarCobroQr")]
        [FaultContract(typeof(ErrorServicio))]
        CobroQr GenerarCobroQr(string codigoComercio, decimal importe, string codEmpleado);

        /// <summary>Estado del cobro QR (PENDIENTE, PAGADA, VENCIDA o ANULADA).</summary>
        [OperationContract(Name = "consultarCobroQr")]
        [FaultContract(typeof(ErrorServicio))]
        CobroQr ConsultarCobroQr(string codigoQr);

        /// <summary>
        /// Paga al comercio del QR: debita la cuenta (011 Pago QR) y acredita al comercio (012 Cobro QR) en una transacción.
        /// claveCuenta = clave de 6 dígitos de la cuenta. Un reenvío con la misma claveIdempotencia devuelve el mismo pago.
        /// </summary>
        [OperationContract(Name = "registrarPagoQr")]
        [FaultContract(typeof(ErrorServicio))]
        Pago RegistrarPagoQr(string codigoQr, string cuenta, string claveCuenta, decimal importe, string codEmpleado, string claveIdempotencia);

        /// <summary>Historial de pagos QR de la cuenta, el más reciente primero.</summary>
        [OperationContract(Name = "traerPagos")]
        [FaultContract(typeof(ErrorServicio))]
        List<Pago> TraerPagos(string cuenta);

        /// <summary>Saldo de la cuenta (en dólares) convertido con la tasa de la API Frankfurter. Solo informativo.</summary>
        [OperationContract(Name = "convertirSaldo")]
        [FaultContract(typeof(ErrorServicio))]
        Conversion ConvertirSaldo(string cuenta, string moneda);

        /// <summary>Monedas a las que se puede convertir el saldo.</summary>
        [OperationContract(Name = "monedas")]
        [FaultContract(typeof(ErrorServicio))]
        List<string> Monedas();
    }
}
