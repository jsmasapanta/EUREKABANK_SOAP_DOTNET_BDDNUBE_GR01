using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Diagnostics;
using System.ServiceModel;
using ec.edu.monster.modelo;
using ec.edu.monster.servicio;

namespace ec.edu.monster.ws
{
    /// <summary>
    /// Implementación del servicio SOAP. Solo delega en EurekaServicio, exige el token de sesión en las
    /// operaciones del banco, anota cada petición en el monitor (cliente según X-Cliente) y
    /// traduce los errores a un SOAP Fault con un mensaje claro para el usuario.
    /// </summary>
    // Mismo namespace que el contrato: así el WSDL sale en un solo documento (más fácil para los clientes).
    [ServiceBehavior(Namespace = Constantes.NamespaceServicio)]
    public class WSEureka : IWSEureka
    {
        public Empleado Login(string usuario, string clave) =>
            Ejecutar("Login", false, () => EurekaServicio.Instancia.Login(usuario, clave));

        public bool CerrarSesion(string token) =>
            Ejecutar("CerrarSesion", false, () => GestorSesiones.Instancia.Cerrar(token));

        // El panel consulta cada 3 segundos: no se anota en el monitor para no inflar las peticiones.
        public EstadoServidor ObtenerEstado() =>
            MonitorServidor.Instancia.Estado(GestorSesiones.Instancia.ContarActivos());

        public Cuenta ConsultarCuenta(string cuenta) =>
            Ejecutar("Consulta", true, () => EurekaServicio.Instancia.ConsultarCuenta(cuenta));

        public List<Movimiento> TraerMovimientos(string cuenta) =>
            Ejecutar("Movimientos", true, () => EurekaServicio.Instancia.TraerMovimientos(cuenta));

        public decimal RegistrarDeposito(string cuenta, decimal importe, string codEmpleado) =>
            Ejecutar("Deposito", true, () => EurekaServicio.Instancia.RegistrarDeposito(cuenta, importe, codEmpleado));

        public decimal RegistrarRetiro(string cuenta, decimal importe, string codEmpleado) =>
            Ejecutar("Retiro", true, () => EurekaServicio.Instancia.RegistrarRetiro(cuenta, importe, codEmpleado));

        public decimal RegistrarTransferencia(string cuentaOrigen, string cuentaDestino, decimal importe, string codEmpleado) =>
            Ejecutar("Transferencia", true, () => EurekaServicio.Instancia.RegistrarTransferencia(cuentaOrigen, cuentaDestino, importe, codEmpleado));

        // ---------- Mashup: agencias, pagos QR y conversión de moneda ----------

        public List<Agencia> ListarAgencias() =>
            Ejecutar("Agencias", true, () => EurekaServicio.Instancia.ListarAgencias());

        public List<Comercio> ListarComercios() =>
            Ejecutar("Comercios", true, () => EurekaServicio.Instancia.ListarComercios());

        public Comercio IdentificarComercio(string codigoQr) =>
            Ejecutar("IdentificarQR", true, () => EurekaServicio.Instancia.IdentificarComercio(codigoQr));

        public CobroQr GenerarCobroQr(string codigoComercio, decimal importe, string codEmpleado) =>
            Ejecutar("CobroQR", true, () => EurekaServicio.Instancia.GenerarCobroQr(codigoComercio, importe, codEmpleado));

        public CobroQr ConsultarCobroQr(string codigoQr) =>
            Ejecutar("EstadoCobroQR", true, () => EurekaServicio.Instancia.ConsultarCobroQr(codigoQr));

        public Pago RegistrarPagoQr(string codigoQr, string cuenta, string claveCuenta, decimal importe, string codEmpleado, string claveIdempotencia) =>
            Ejecutar("PagoQR", true, () => EurekaServicio.Instancia.RegistrarPagoQr(new SolicitudPagoQr
            {
                CodigoQr = codigoQr, Cuenta = cuenta, ClaveCuenta = claveCuenta, Importe = importe,
                CodEmpleado = codEmpleado, ClaveIdempotencia = claveIdempotencia
            }));

        public List<Pago> TraerPagos(string cuenta) =>
            Ejecutar("HistorialPagos", true, () => EurekaServicio.Instancia.TraerPagos(cuenta));

        public Conversion ConvertirSaldo(string cuenta, string moneda) =>
            Ejecutar("Conversion", true, () => EurekaServicio.Instancia.ConvertirSaldo(cuenta, moneda));

        public List<string> Monedas() => new List<string>(EurekaServicio.MonedasConversion);

        private static T Ejecutar<T>(string operacion, bool requiereToken, Func<T> accion)
        {
            bool exito = false;
            try
            {
                if (requiereToken)
                {
                    GestorSesiones.Instancia.Validar(ContextoPeticion.TokenWcf());
                }
                T resultado = accion();
                exito = true;
                return resultado;
            }
            catch (ArgumentException ex)
            {
                throw Falla("VALOR_INVALIDO", ex.Message);
            }
            catch (ReglaNegocioException ex)
            {
                throw Falla(ex.Codigo, ex.Message);
            }
            catch (SqlException ex)
            {
                // El detalle técnico queda en la salida de depuración; al cliente le llega un mensaje entendible.
                Trace.TraceError("SQL Server: " + ex.Message);
                throw Falla("ERROR_BD", "No se pudo acceder a la base de datos EUREKABANK en AWS RDS. Verifique la conexión a internet y que la IP pública del servidor esté permitida en el grupo de seguridad (puerto 1433).");
            }
            catch (InvalidOperationException ex)
            {
                throw Falla("ERROR_SERVIDOR", ex.Message);
            }
            finally
            {
                MonitorServidor.Instancia.Registrar(ContextoPeticion.Cliente(), operacion, exito);
            }
        }

        private static FaultException<ErrorServicio> Falla(string codigo, string mensaje)
        {
            // ArgumentException agrega "Nombre del parámetro: ..." al mensaje; nos quedamos con la primera línea.
            string limpio = mensaje.Split(new[] { Environment.NewLine }, StringSplitOptions.None)[0];
            return new FaultException<ErrorServicio>(new ErrorServicio(codigo, limpio), new FaultReason(limpio));
        }
    }
}
