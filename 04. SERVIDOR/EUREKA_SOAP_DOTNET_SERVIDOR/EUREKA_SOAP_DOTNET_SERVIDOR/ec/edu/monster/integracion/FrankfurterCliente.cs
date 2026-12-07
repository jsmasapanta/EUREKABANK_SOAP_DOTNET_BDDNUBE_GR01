using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using ec.edu.monster.servicio;

namespace ec.edu.monster.integracion
{
    /// <summary>Tasa de cambio de referencia: 1 unidad de la moneda base = Valor unidades de la otra.</summary>
    public class TasaCambio
    {
        public decimal Valor { get; set; }
        public string Fecha { get; set; }
    }

    /// <summary>
    /// Cliente de la API REST externa Frankfurter (https://api.frankfurter.dev): tasas de referencia sin clave de API.
    /// GET /v2/rate/usd/eur  →  { "date": "2026-12-07", "base": "USD", "quote": "EUR", "rate": 0.92426 }
    /// Guarda cada tasa 30 minutos para no llamar a la API en cada consulta (las tasas se publican una vez al día).
    /// Patrón Singleton: un solo HttpClient para todo el servidor. El JSON se lee con DataContractJsonSerializer (.NET Framework).
    /// </summary>
    public sealed class FrankfurterCliente
    {
        private const string UrlBase = "https://api.frankfurter.dev/v2/rate/";
        private static readonly TimeSpan Vigencia = TimeSpan.FromMinutes(30);

        private static readonly Lazy<FrankfurterCliente> _instancia = new Lazy<FrankfurterCliente>(() => new FrankfurterCliente());
        public static FrankfurterCliente Instancia => _instancia.Value;

        private readonly HttpClient _http;
        private readonly ConcurrentDictionary<string, Tuple<TasaCambio, DateTime>> _cache = new ConcurrentDictionary<string, Tuple<TasaCambio, DateTime>>();

        /// <summary>Respuesta de Frankfurter (solo los campos que se usan).</summary>
        [DataContract]
        private class RespuestaTasa
        {
            [DataMember(Name = "date")] public string Fecha { get; set; }
            [DataMember(Name = "rate")] public decimal Tasa { get; set; }
        }

        private FrankfurterCliente()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; // la API solo acepta TLS 1.2 o superior
            _http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            _http.DefaultRequestHeaders.UserAgent.ParseAdd("EurekaBank-SOAP-ESPE/1.0");
        }

        public TasaCambio Tasa(string monedaBase, string monedaDestino)
        {
            string clave = (monedaBase + "/" + monedaDestino).ToLowerInvariant();
            if (_cache.TryGetValue(clave, out var guardada) && guardada.Item2 > DateTime.Now)
            {
                return guardada.Item1;
            }
            try
            {
                HttpResponseMessage respuesta = _http.GetAsync(UrlBase + clave).GetAwaiter().GetResult();
                byte[] cuerpo = respuesta.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult();
                if (!respuesta.IsSuccessStatusCode)
                {
                    throw new ReglaNegocioException("La API de tasas de cambio respondió " + (int)respuesta.StatusCode + " para " + monedaDestino + ".", "SERVICIO_EXTERNO");
                }
                RespuestaTasa json;
                using (var flujo = new MemoryStream(cuerpo))
                {
                    json = (RespuestaTasa)new DataContractJsonSerializer(typeof(RespuestaTasa)).ReadObject(flujo);
                }
                if (json == null || json.Tasa <= 0)
                {
                    throw new FormatException("Respuesta sin tasa.");
                }
                var tasa = new TasaCambio { Valor = json.Tasa, Fecha = json.Fecha };
                _cache[clave] = Tuple.Create(tasa, DateTime.Now.Add(Vigencia));
                return tasa;
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is System.Threading.Tasks.TaskCanceledException
                                       || ex is SerializationException || ex is FormatException)
            {
                throw new ReglaNegocioException("No se pudo consultar la tasa de cambio en Frankfurter. Verifique la conexión a internet del servidor.", "SERVICIO_EXTERNO");
            }
        }
    }
}
