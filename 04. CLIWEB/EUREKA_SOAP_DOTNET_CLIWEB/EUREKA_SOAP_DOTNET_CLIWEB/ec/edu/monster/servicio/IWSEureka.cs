using System.ServiceModel;
using ec.edu.monster.modelo;

namespace ec.edu.monster.servicio;

/// <summary>
/// Operaciones que publica el servidor (mismo Name y Namespace que su contrato), en versión asíncrona.
/// Con esta interfaz el cliente llama al servicio mediante ChannelFactory.
/// </summary>
[ServiceContract(Name = "WSEureka", Namespace = "http://espe.edu.ec/eureka/")]
public interface IWSEureka
{
    [OperationContract(Name = "login")]
    [FaultContract(typeof(ErrorServicio))]
    Task<Empleado> LoginAsync(string usuario, string clave);

    [OperationContract(Name = "cerrarSesion")]
    [FaultContract(typeof(ErrorServicio))]
    Task<bool> CerrarSesionAsync(string token);

    [OperationContract(Name = "consultarCuenta")]
    [FaultContract(typeof(ErrorServicio))]
    Task<Cuenta> ConsultarCuentaAsync(string cuenta);

    [OperationContract(Name = "traerMovimientos")]
    [FaultContract(typeof(ErrorServicio))]
    Task<Movimiento[]> TraerMovimientosAsync(string cuenta);

    [OperationContract(Name = "registrarDeposito")]
    [FaultContract(typeof(ErrorServicio))]
    Task<decimal> RegistrarDepositoAsync(string cuenta, decimal importe, string codEmpleado);

    [OperationContract(Name = "registrarRetiro")]
    [FaultContract(typeof(ErrorServicio))]
    Task<decimal> RegistrarRetiroAsync(string cuenta, decimal importe, string codEmpleado);

    [OperationContract(Name = "registrarTransferencia")]
    [FaultContract(typeof(ErrorServicio))]
    Task<decimal> RegistrarTransferenciaAsync(string cuentaOrigen, string cuentaDestino, decimal importe, string codEmpleado);

    // ---------- Mashup: agencias, pagos QR y conversión de moneda ----------

    [OperationContract(Name = "listarAgencias")]
    [FaultContract(typeof(ErrorServicio))]
    Task<Agencia[]> ListarAgenciasAsync();

    [OperationContract(Name = "identificarComercio")]
    [FaultContract(typeof(ErrorServicio))]
    Task<Comercio> IdentificarComercioAsync(string codigoQr);

    [OperationContract(Name = "listarComercios")]
    [FaultContract(typeof(ErrorServicio))]
    Task<Comercio[]> ListarComerciosAsync();

    [OperationContract(Name = "generarCobroQr")]
    [FaultContract(typeof(ErrorServicio))]
    Task<CobroQr> GenerarCobroQrAsync(string codigoComercio, decimal importe, string codEmpleado);

    [OperationContract(Name = "consultarCobroQr")]
    [FaultContract(typeof(ErrorServicio))]
    Task<CobroQr> ConsultarCobroQrAsync(string codigoQr);

    [OperationContract(Name = "registrarPagoQr")]
    [FaultContract(typeof(ErrorServicio))]
    Task<Pago> RegistrarPagoQrAsync(string codigoQr, string cuenta, string claveCuenta, decimal importe, string codEmpleado, string claveIdempotencia);

    [OperationContract(Name = "traerPagos")]
    [FaultContract(typeof(ErrorServicio))]
    Task<Pago[]> TraerPagosAsync(string cuenta);

    [OperationContract(Name = "convertirSaldo")]
    [FaultContract(typeof(ErrorServicio))]
    Task<Conversion> ConvertirSaldoAsync(string cuenta, string moneda);

    [OperationContract(Name = "monedas")]
    [FaultContract(typeof(ErrorServicio))]
    Task<string[]> MonedasAsync();
}
