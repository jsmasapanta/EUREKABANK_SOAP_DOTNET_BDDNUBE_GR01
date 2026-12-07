using System;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Web.Services;
using System.Web.Services.Protocols;
using System.Xml;
using System.Xml.Serialization;
using ec.edu.monster.modelo;
using ec.edu.monster.servicio;

namespace ec.edu.monster.ws
{
    /// <summary>Header SOAP &lt;Token xmlns="http://espe.edu.ec/eureka/"&gt;...&lt;/Token&gt;: el mismo que lee WSEureka.svc.</summary>
    [XmlRoot("Token", Namespace = Constantes.NamespaceServicio)]
    public class CabeceraToken : SoapHeader
    {
        [XmlText] public string Valor { get; set; }
    }

    /// <summary>
    /// Las mismas operaciones de WSEureka.svc publicadas también como servicio web ASMX (WSEureka.asmx).
    /// ASMX es la tecnología SOAP anterior a WCF; su página en el navegador lista las operaciones
    /// y permite probarlas con un formulario. Usa la misma lógica (EurekaServicio) y la misma base de datos.
    /// </summary>
    [WebService(Name = "WSEureka", Namespace = Constantes.NamespaceServicio,
        Description = "EurekaBank · SOAP .NET con SQL Server. Las operaciones del banco exigen el header SOAP Token que devuelve Login (por eso no se pueden probar con el formulario). Usuario de prueba: monster / monster69 (código de empleado 0012). Cuentas de ejemplo: 00100001, 00200001, 00200002.")]
    [WebServiceBinding(ConformsTo = WsiProfiles.BasicProfile1_1)]
    public class WSEurekaAsmx : WebService
    {
        /// <summary>Lo llena ASMX con el header SOAP &lt;Token&gt; de la petición.</summary>
        public CabeceraToken Token;

        [WebMethod(Description = "Devuelve el empleado y su Token (30 minutos). Si usuario o clave no coinciden responde un error con los intentos restantes (bloqueo de 2 minutos al tercero).")]
        public Empleado Login(string usuario, string clave) =>
            Ejecutar("Login", false, () => EurekaServicio.Instancia.Login(usuario, clave));

        [WebMethod(Description = "Invalida el token de la sesión. Devuelve false si ya no existía.")]
        public bool CerrarSesion(string token) =>
            Ejecutar("CerrarSesion", false, () => GestorSesiones.Instancia.Cerrar(token));

        [WebMethod(Description = "Métricas del monitor (peticiones, clientes, operaciones, últimos eventos y sesiones). No pide login.")]
        public EstadoServidor ObtenerEstado() =>
            MonitorServidor.Instancia.Estado(GestorSesiones.Instancia.ContarActivos());

        [SoapHeader(nameof(Token), Direction = SoapHeaderDirection.In)]
        [WebMethod(Description = "Datos de la cuenta: cliente, moneda, sucursal, saldo y estado.")]
        public Cuenta ConsultarCuenta(string cuenta) =>
            Ejecutar("Consulta", true, () => EurekaServicio.Instancia.ConsultarCuenta(cuenta));

        [SoapHeader(nameof(Token), Direction = SoapHeaderDirection.In)]
        [WebMethod(Description = "Movimientos de la cuenta, el más reciente primero.")]
        public Movimiento[] TraerMovimientos(string cuenta) =>
            Ejecutar("Movimientos", true, () => EurekaServicio.Instancia.TraerMovimientos(cuenta).ToArray());

        [SoapHeader(nameof(Token), Direction = SoapHeaderDirection.In)]
        [WebMethod(Description = "Suma el importe al saldo (movimiento 003). Devuelve el nuevo saldo.")]
        public decimal RegistrarDeposito(string cuenta, decimal importe, string codEmpleado) =>
            Ejecutar("Deposito", true, () => EurekaServicio.Instancia.RegistrarDeposito(cuenta, importe, codEmpleado));

        [SoapHeader(nameof(Token), Direction = SoapHeaderDirection.In)]
        [WebMethod(Description = "Resta el importe si alcanza el saldo (movimiento 004). Devuelve el nuevo saldo.")]
        public decimal RegistrarRetiro(string cuenta, decimal importe, string codEmpleado) =>
            Ejecutar("Retiro", true, () => EurekaServicio.Instancia.RegistrarRetiro(cuenta, importe, codEmpleado));

        [SoapHeader(nameof(Token), Direction = SoapHeaderDirection.In)]
        [WebMethod(Description = "Pasa el importe entre dos cuentas en dólares (movimientos 009 y 008). Devuelve el saldo de la cuenta de origen.")]
        public decimal RegistrarTransferencia(string cuentaOrigen, string cuentaDestino, decimal importe, string codEmpleado) =>
            Ejecutar("Transferencia", true, () => EurekaServicio.Instancia.RegistrarTransferencia(cuentaOrigen, cuentaDestino, importe, codEmpleado));

        // ---------- Mashup: agencias, pagos QR y conversión de moneda ----------

        [SoapHeader(nameof(Token), Direction = SoapHeaderDirection.In)]
        [WebMethod(Description = "Agencias activas con latitud y longitud (mapa y rutas OSRM).")]
        public Agencia[] ListarAgencias() =>
            Ejecutar("Agencias", true, () => EurekaServicio.Instancia.ListarAgencias().ToArray());

        [SoapHeader(nameof(Token), Direction = SoapHeaderDirection.In)]
        [WebMethod(Description = "Comercios con el contenido de su código QR.")]
        public Comercio[] ListarComercios() =>
            Ejecutar("Comercios", true, () => EurekaServicio.Instancia.ListarComercios().ToArray());

        [SoapHeader(nameof(Token), Direction = SoapHeaderDirection.In)]
        [WebMethod(Description = "Identifica al comercio a partir de lo leído del QR (EUREKABANK|PAY|token).")]
        public Comercio IdentificarComercio(string codigoQr) =>
            Ejecutar("IdentificarQR", true, () => EurekaServicio.Instancia.IdentificarComercio(codigoQr));

        [SoapHeader(nameof(Token), Direction = SoapHeaderDirection.In)]
        [WebMethod(Description = "El comercio genera un cobro QR: importe fijo, vence en 10 minutos y se paga una sola vez.")]
        public CobroQr GenerarCobroQr(string codigoComercio, decimal importe, string codEmpleado) =>
            Ejecutar("CobroQR", true, () => EurekaServicio.Instancia.GenerarCobroQr(codigoComercio, importe, codEmpleado));

        [SoapHeader(nameof(Token), Direction = SoapHeaderDirection.In)]
        [WebMethod(Description = "Estado del cobro QR (PENDIENTE, PAGADA, VENCIDA o ANULADA).")]
        public CobroQr ConsultarCobroQr(string codigoQr) =>
            Ejecutar("EstadoCobroQR", true, () => EurekaServicio.Instancia.ConsultarCobroQr(codigoQr));

        [SoapHeader(nameof(Token), Direction = SoapHeaderDirection.In)]
        [WebMethod(Description = "Paga al comercio del QR con la clave de 6 dígitos de la cuenta (movimientos 011 y 012). Un reenvío con la misma claveIdempotencia no cobra dos veces.")]
        public Pago RegistrarPagoQr(string codigoQr, string cuenta, string claveCuenta, decimal importe, string codEmpleado, string claveIdempotencia) =>
            Ejecutar("PagoQR", true, () => EurekaServicio.Instancia.RegistrarPagoQr(new SolicitudPagoQr
            {
                CodigoQr = codigoQr, Cuenta = cuenta, ClaveCuenta = claveCuenta, Importe = importe,
                CodEmpleado = codEmpleado, ClaveIdempotencia = claveIdempotencia
            }));

        [SoapHeader(nameof(Token), Direction = SoapHeaderDirection.In)]
        [WebMethod(Description = "Historial de pagos QR de la cuenta, el más reciente primero.")]
        public Pago[] TraerPagos(string cuenta) =>
            Ejecutar("HistorialPagos", true, () => EurekaServicio.Instancia.TraerPagos(cuenta).ToArray());

        [SoapHeader(nameof(Token), Direction = SoapHeaderDirection.In)]
        [WebMethod(Description = "Saldo de la cuenta convertido a otra moneda con la API Frankfurter (solo informativo).")]
        public Conversion ConvertirSaldo(string cuenta, string moneda) =>
            Ejecutar("Conversion", true, () => EurekaServicio.Instancia.ConvertirSaldo(cuenta, moneda));

        [WebMethod(Description = "Monedas a las que se puede convertir el saldo.")]
        public string[] Monedas() => EurekaServicio.MonedasConversion;

        // Mismos códigos de error que WSEureka.svc: el detalle del Fault lleva <ErrorServicio><Codigo/><Mensaje/>.
        private T Ejecutar<T>(string operacion, bool requiereToken, Func<T> accion)
        {
            bool exito = false;
            try
            {
                if (requiereToken)
                {
                    GestorSesiones.Instancia.Validar(Token?.Valor);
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

        private SoapException Falla(string codigo, string mensaje)
        {
            // ArgumentException agrega "Nombre del parámetro: ..." al mensaje; nos quedamos con la primera línea.
            string limpio = mensaje.Split(new[] { Environment.NewLine }, StringSplitOptions.None)[0];

            var documento = new XmlDocument();
            XmlNode detalle = documento.CreateNode(XmlNodeType.Element,
                SoapException.DetailElementName.Name, SoapException.DetailElementName.Namespace);
            XmlElement error = documento.CreateElement("ErrorServicio", Constantes.NamespaceServicio);
            XmlElement nodoCodigo = documento.CreateElement("Codigo", Constantes.NamespaceServicio);
            nodoCodigo.InnerText = codigo;
            XmlElement nodoMensaje = documento.CreateElement("Mensaje", Constantes.NamespaceServicio);
            nodoMensaje.InnerText = limpio;
            error.AppendChild(nodoCodigo);
            error.AppendChild(nodoMensaje);
            detalle.AppendChild(error);

            return new SoapException(limpio, SoapException.ClientFaultCode, Context.Request.Url.AbsoluteUri, detalle);
        }
    }
}
