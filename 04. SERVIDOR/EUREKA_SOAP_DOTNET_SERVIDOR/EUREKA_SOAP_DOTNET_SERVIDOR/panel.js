// Panel del servidor (index.html). Primero pide login (operación SOAP login con un empleado de la BD);
// después muestra las pestañas Servicio y Monitoreo. Habla con WSEureka.svc por SOAP, como cualquier
// cliente, con el header X-Cliente: PANEL. obtenerEstado no cuenta como petición.
const URL_SOAP = new URL("WSEureka.svc", location.href).href;
const NS = "http://espe.edu.ec/eureka/";
const OPERACIONES = {
  Deposito: ["Depósitos", "var(--verde)"], Retiro: ["Retiros", "var(--rojo)"], Transferencia: ["Transferencias", "var(--azul)"],
  Consulta: ["Consultas", "var(--cian)"], Movimientos: ["Movimientos", "var(--morado)"],
  PagoQR: ["Pagos QR", "var(--amarillo)"], CobroQR: ["Cobros QR generados", "#fb923c"], Agencias: ["Mapa de agencias", "#14b8a6"], Conversion: ["Conversión de moneda", "#f472b6"]
};
const COLOR_CLIENTE = { WEB: "var(--cian)", MOVIL: "var(--verde)", ESCRITORIO: "var(--morado)", CONSOLA: "var(--amarillo)", PANEL: "var(--azul)", OTRO: "#94a3b8" };
const CLAVE_SESION = "panel_eureka";
let vistos = new Set(), sesion = null, reloj = null;

const $ = id => document.getElementById(id);
const esc = t => String(t ?? "").replace(/[&<>"']/g, c => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&apos;" }[c]));
const dinero = n => Number(n).toLocaleString("en-US", { minimumFractionDigits: 2, maximumFractionDigits: 2 });
const hijos = (el, nombre) => el ? Array.from(el.children).filter(e => e.localName === nombre) : [];
const texto = (el, nombre) => (hijos(el, nombre)[0] || {}).textContent ?? "";
const conteos = el => hijos(el, "Conteo").map(c => [texto(c, "Nombre"), +texto(c, "Cantidad")]);

/** Envía la operación SOAP y devuelve el elemento <operacionResult>; si hay Fault lanza su <Mensaje>. */
async function soap(operacion, parametros = {}, token = null) {
  const cuerpo = Object.entries(parametros).map(([k, v]) => `<${k}>${esc(v)}</${k}>`).join("");
  const cabecera = token ? `<s:Header><Token xmlns="${NS}">${esc(token)}</Token></s:Header>` : "";
  const sobre = `<?xml version="1.0" encoding="utf-8"?><s:Envelope xmlns:s="http://schemas.xmlsoap.org/soap/envelope/">${cabecera}`
    + `<s:Body><${operacion} xmlns="${NS}">${cuerpo}</${operacion}></s:Body></s:Envelope>`;
  const r = await fetch(URL_SOAP, {
    method: "POST", cache: "no-store", body: sobre,
    headers: { "Content-Type": "text/xml; charset=utf-8", "SOAPAction": `"${NS}WSEureka/${operacion}"`, "X-Cliente": "PANEL" }
  });
  const doc = new DOMParser().parseFromString(await r.text(), "text/xml");
  const resultado = doc.getElementsByTagNameNS("*", operacion + "Result")[0];
  if (!resultado) {
    const mensaje = doc.getElementsByTagNameNS("*", "Mensaje")[0] || doc.getElementsByTagName("faultstring")[0];
    throw new Error(mensaje ? mensaje.textContent : `Respuesta inesperada (HTTP ${r.status})`);
  }
  return resultado;
}

// ===================== Login =====================

function pintarIntentos(mensaje) {
  const m = /Intentos restantes:\s*(\d+)/.exec(mensaje || "");
  const restantes = m ? +m[1] : /bloquead/i.test(mensaje || "") ? 0 : 3;
  document.querySelectorAll(".intentos .carita").forEach((c, i) => c.className = "carita " + (i < restantes ? "viva" : "apagada"));
}

async function comprobarServidor(id) {
  const el = $(id);
  try {
    await soap("obtenerEstado");
    el.classList.remove("caido"); el.querySelector(".txt, #txtEstado").textContent = "Servicio activo";
    return true;
  } catch {
    el.classList.add("caido"); el.querySelector(".txt, #txtEstado").textContent = "Sin respuesta";
    return false;
  }
}

$("fLogin").onsubmit = async ev => {
  ev.preventDefault();
  $("btnLogin").disabled = true; $("errLogin").hidden = true;
  try {
    const r = await soap("login", { usuario: $("usr").value, clave: $("clv").value });
    sesion = { token: texto(r, "Token"), codigo: texto(r, "Codigo"), nombre: texto(r, "Nombre") };
    try { sessionStorage.setItem(CLAVE_SESION, JSON.stringify(sesion)); } catch { }
    $("clv").value = "";
    pintarIntentos("");
    mostrarPanel();
  } catch (err) {
    $("errLogin").textContent = "✖ " + err.message; $("errLogin").hidden = false;
    pintarIntentos(err.message);
  } finally { $("btnLogin").disabled = false; }
};

$("btnSalir").onclick = async () => {
  if (sesion) { try { await soap("cerrarSesion", { token: sesion.token }); } catch { } }
  salir("Sesión cerrada: el token ya no sirve.");
};

/** Vuelve al login (al cerrar sesión o si el servidor dice que el token venció). */
function salir(aviso) {
  sesion = null;
  try { sessionStorage.removeItem(CLAVE_SESION); } catch { }
  clearInterval(reloj);
  $("vistaApp").hidden = true; $("vistaLogin").hidden = false;
  if (aviso) { $("errLogin").textContent = aviso; $("errLogin").hidden = false; }
  comprobarServidor("estadoLogin");
}

// ===================== Panel =====================

function mostrarPanel() {
  $("vistaLogin").hidden = true; $("vistaApp").hidden = false;
  $("lblUsuario").textContent = `${sesion.nombre} (${sesion.codigo})`;
  $("base").textContent = URL_SOAP;
  const enlace = (id, url) => { $(id).href = url; $(id).textContent = url; };
  enlace("lnkSvc", URL_SOAP);
  enlace("lnkWsdl", URL_SOAP + "?wsdl");
  enlace("lnkAsmx", new URL("WSEureka.asmx", location.href).href);
  enlace("lnkWeb", `${location.protocol}//${location.hostname}:5087`);
  refrescar(); clearInterval(reloj); reloj = setInterval(refrescar, 3000);
  cargarComercios();
}

/** Pestaña Comercios QR: cada comercio (listarComercios) con la imagen PNG de su QR que genera QrImagen.ashx. */
async function cargarComercios() {
  try {
    const lista = hijos(await soap("listarComercios", {}, sesion.token), "Comercio");
    $("listaComercios").innerHTML = lista.map(c => `
      <article class="comercio">
        <img src="QrImagen.ashx?comercio=${encodeURIComponent(texto(c, "Codigo"))}" alt="Código QR de ${esc(texto(c, "Nombre"))}" width="200" height="200">
        <h3>${esc(texto(c, "Nombre"))}</h3>
        <p>RUC ${esc(texto(c, "Ruc"))}<br>${esc(texto(c, "Direccion"))}</p>
        <code>${esc(texto(c, "ContenidoQr"))}</code>
      </article>`).join("") || `<p class="tenue">No hay comercios activos.</p>`;
  } catch (err) {
    if (!revisarSesion(err)) $("listaComercios").innerHTML = `<p class="mal">✖ ${esc(err.message)}</p>`;
  }
}

document.querySelectorAll(".pestana").forEach(b => b.onclick = () => {
  document.querySelectorAll(".pestana").forEach(x => x.classList.toggle("activa", x === b));
  document.querySelectorAll(".contenido-pestana").forEach(p => p.hidden = p.id !== b.dataset.pestana);
  try { sessionStorage.setItem("panel_pestana", b.dataset.pestana); } catch { }
});

function contar(id, fin) {
  const el = $(id), ini = parseInt(el.textContent) || 0;
  if (ini === fin) return;
  const t0 = performance.now();
  (function paso(t) { const k = Math.min((t - t0) / 600, 1); el.textContent = Math.round(ini + (fin - ini) * k); if (k < 1) requestAnimationFrame(paso); })(t0);
}
function duracion(s) { const h = Math.floor(s / 3600), m = Math.floor(s % 3600 / 60); return h ? `${h} h ${m} min` : m ? `${m} min ${s % 60} s` : `${s} s`; }

function barras(id, datos, color) {
  const max = Math.max(1, ...datos.map(d => d[1]));
  $(id).innerHTML = datos.map(([k, v]) =>
    `<div class="barra"><div class="fila"><span>${esc(color(k)[0])}</span><b>${v}</b></div><div class="pista"><div class="relleno" data-w="${v / max * 100}" style="background:${color(k)[1]}"></div></div></div>`).join("");
  requestAnimationFrame(() => document.querySelectorAll(`#${id} .relleno`).forEach(b => b.style.width = b.dataset.w + "%"));
}

async function refrescar() {
  try {
    const e = await soap("obtenerEstado");
    $("estado").classList.remove("caido");
    $("txtEstado").textContent = "Servicio activo";
    $("uptime").textContent = duracion(+texto(e, "SegundosActivo"));
    $("inicio").textContent = "Inicio: " + texto(e, "Inicio").substring(0, 19).replace("T", " ");
    const porOperacion = conteos(hijos(e, "PorOperacion")[0]);
    contar("sesiones", +texto(e, "SesionesActivas"));
    contar("operaciones", porOperacion.reduce((s, d) => s + d[1], 0));
    contar("peticiones", +texto(e, "TotalPeticiones"));
    $("exitosas").textContent = `${texto(e, "TotalExitosas")} exitosas`;
    barras("barras", porOperacion, k => OPERACIONES[k] || [k, "var(--azul)"]);
    barras("clientes", conteos(hijos(e, "PorCliente")[0]), k => [k, COLOR_CLIENTE[k] || "#94a3b8"]);

    const eventos = hijos(hijos(e, "Eventos")[0], "EventoMonitor");
    if (eventos.length) {
      $("eventos").innerHTML = eventos.map(ev => {
        const h = texto(ev, "Hora"), cli = texto(ev, "Cliente"), op = texto(ev, "Operacion"), ok = texto(ev, "Exito") === "true";
        const id = h + cli + op, nuevo = !vistos.has(id); vistos.add(id);
        return `<li class="evento ${ok ? "" : "error"}" style="${nuevo ? "" : "animation:none"}"><span class="hora">${esc(h.substring(11, 19))}</span>`
          + `<span class="badge b-${esc(cli)}">${esc(cli)}</span><span><b>${esc(op)}</b> · ${ok ? "éxito" : "error"}</span></li>`;
      }).join("");
    }
  } catch {
    $("estado").classList.add("caido");
    $("txtEstado").textContent = "Sin respuesta";
  }
}

// ===================== Prueba rápida (pestaña Servicio) =====================

function mostrar(html, ok) { const r = $("res"); r.className = "resultado"; void r.offsetWidth; r.className = "resultado " + (ok ? "ok" : "mal"); r.innerHTML = html; }

/** Si el token venció en el servidor, vuelve al login. */
function revisarSesion(err) {
  if (/Token inválido o expirado/i.test(err.message)) { salir(err.message); return true; }
  mostrar("❌ " + esc(err.message), false); return false;
}

$("fCuenta").onsubmit = async ev => {
  ev.preventDefault();
  const cuenta = $("cta").value.trim();
  try {
    const c = await soap("consultarCuenta", { cuenta }, sesion.token);
    const m = hijos(await soap("traerMovimientos", { cuenta }, sesion.token), "Movimiento").slice(0, 5);
    const filas = m.map(x => { const ing = texto(x, "Accion") === "INGRESO";
      return `<tr><td>${esc(texto(x, "Numero"))}</td><td>${esc(texto(x, "Fecha").substring(0, 10))}</td><td>${esc(texto(x, "Tipo"))}</td><td class="${ing ? "ing" : "sal"}">${ing ? "+" : "−"}${dinero(texto(x, "Importe"))}</td></tr>`; }).join("");
    mostrar(`✅ Cuenta <b>${esc(cuenta)}</b> · ${esc(texto(c, "Cliente"))} (${esc(texto(c, "Estado"))})<br>Saldo: <b style="font-size:20px">${dinero(texto(c, "Saldo"))}</b> ${esc(texto(c, "Moneda"))}`
      + (filas ? `<table class="movs"><tr><th>#</th><th>Fecha</th><th>Tipo</th><th>Importe</th></tr>${filas}</table>` : ""), true);
  } catch (err) { revisarSesion(err); }
};

$("btnDepositar").onclick = async () => {
  const cuenta = $("cta").value.trim(), importe = $("imp").value.trim().replace(",", ".");
  try {
    const saldo = (await soap("registrarDeposito", { cuenta, importe, codEmpleado: sesion.codigo }, sesion.token)).textContent;
    mostrar(`✅ Depósito de <b>${dinero(importe)}</b> en ${esc(cuenta)}. Nuevo saldo: <b style="font-size:20px">${dinero(saldo)}</b>`, true);
  } catch (err) { revisarSesion(err); }
};

// ===================== Inicio =====================
// Si en esta pestaña del navegador ya había sesión, se reanuda (el servidor dirá si el token sigue vigente).
try { sesion = JSON.parse(sessionStorage.getItem(CLAVE_SESION) || "null"); } catch { sesion = null; }
if (sesion) {
  mostrarPanel();
  const guardada = (() => { try { return sessionStorage.getItem("panel_pestana"); } catch { return null; } })();
  if (guardada) document.querySelector(`.pestana[data-pestana="${guardada}"]`)?.click();
} else {
  comprobarServidor("estadoLogin");
}
