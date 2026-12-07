using System.Data.SqlClient;
using System.Web;
using ec.edu.monster.servicio;

namespace ec.edu.monster.ws
{
    /// <summary>
    /// GET QrImagen.ashx?comercio=E001  →  imagen PNG del QR del comercio (para imprimirla en la caja).
    /// SOAP no devuelve imágenes, por eso va en este handler aparte. No pide token: el QR es público
    /// (va pegado en el local) y solo contiene EUREKABANK|PAY|token, sin datos bancarios.
    /// </summary>
    public class QrImagen : IHttpHandler
    {
        public bool IsReusable => true;

        public void ProcessRequest(HttpContext context)
        {
            try
            {
                // ?cobro=token: QR del cobro (solo mientras está pendiente); ?comercio=E001: QR fijo del comercio.
                string cobro = context.Request.QueryString["cobro"];
                string contenido = string.IsNullOrEmpty(cobro)
                    ? EurekaServicio.Instancia.ContenidoQrComercio(context.Request.QueryString["comercio"])
                    : EurekaServicio.Instancia.ContenidoQrCobro(cobro);
                byte[] png = new QRCoder.PngByteQRCode(new QRCoder.QRCodeGenerator()
                    .CreateQrCode(contenido, QRCoder.QRCodeGenerator.ECCLevel.M)).GetGraphic(10);
                context.Response.ContentType = "image/png";
                context.Response.BinaryWrite(png);
            }
            catch (ReglaNegocioException ex)
            {
                Error(context, 404, ex.Message);
            }
            catch (System.ArgumentException ex)
            {
                Error(context, 400, ex.Message);
            }
            catch (SqlException)
            {
                Error(context, 503, "No se pudo acceder a la base de datos EUREKABANK en AWS RDS.");
            }
        }

        private static void Error(HttpContext context, int estado, string mensaje)
        {
            context.Response.StatusCode = estado;
            context.Response.ContentType = "text/plain; charset=utf-8";
            context.Response.Write(mensaje);
        }
    }
}
