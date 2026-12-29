/* SiaGlobe: параметры виджета. В srcdoc-встраивании (панель/HMI) widget.json
   запрашивать нельзя — относительный URL уходит в корень и даёт 404;
   параметры приходят сообщением из панели. */
function siaWidgetJsonFetch() {
  if (window.__siaEmbedded) {
    // Встроенный виджет: не ходим в сеть, отдаём пустой ответ — у всех
    // потребителей .then(...).catch(...) остаётся без unhandled rejection.
    return Promise.resolve({
      ok: false,
      json: function () { return Promise.resolve({}); }
    });
  }
  return fetch("widget.json", { cache: "no-store" });
}
/* MIT License · Copyright (c) 2026 Elena Me · SiaPLC-AiStudio (SiaGlobe, SiaPLC) · Source: https://siaplc.ru · MANIFEST-CODE-MIT */
(function () {
  function isOn(value) {
    if (value === true || value === 1) return true;
    if (value === false || value === 0 || value == null) return false;
    var text = String(value).toLowerCase();
    return text === "1" || text === "true" || text === "on" || text === "yes";
  }

  function apply(demo) {
    var on = isOn(demo.on);
    var card = document.getElementById("card");
    var dot = document.getElementById("dot");
    var title = document.getElementById("title");
    var state = document.getElementById("state");

    if (card) card.classList.toggle("on", on);
    if (title) title.textContent = demo.title || "Лампа";
    if (state) state.textContent = on ? (demo.onLabel || "ВКЛ") : (demo.offLabel || "ВЫКЛ");
    if (dot) {
      var color = on ? (demo.colorOn || "var(--sia-ok, #34d399)") : (demo.colorOff || "var(--sia-muted, #334155)");
      // Default colors follow the page theme; a custom color from settings is kept as is.
      if (color === "#34d399") color = "var(--sia-ok, #34d399)";
      if (color === "#334155") color = "var(--sia-muted, #334155)";
      dot.style.setProperty("--dot-color", color);
    }
  }

  function run() {
    var demo = { title: "Насос", on: false, colorOn: "#34d399", colorOff: "#334155" };
    var query = new URLSearchParams(window.location.search || "");
    var liveHas = {};
    var queryHas = {};

    function applyQuery() {
      ["title", "on", "colorOn", "colorOff"].forEach(function (k) {
        if (query.get(k) != null) { demo[k] = query.get(k); queryHas[k] = true; }
      });
    }
    applyQuery();

    window.addEventListener("message", function (event) {
      var message = event.data;
      if (!message || message.source !== "sia-scene" || message.type !== "values") return;
      var values = message.values || {};
      Object.keys(values).forEach(function (key) { demo[key] = values[key]; liveHas[key] = true; });
      apply(demo);
    });

    siaWidgetJsonFetch()
      .then(function (r) { return r.json(); })
      .then(function (widget) {
        var p = (widget && (widget.params || widget.demo)) || {};
        // Живые значения и параметры панели не затираем демо-настройками виджета:
        // иначе асинхронная загрузка widget.json «мигает» старым состоянием.
        Object.keys(p).forEach(function (k) { if (!queryHas[k] && !liveHas[k]) demo[k] = p[k]; });
        applyQuery();
        apply(demo);
      })
      .catch(function () { apply(demo); });
  }

  if (document.readyState !== "loading") run();
  else document.addEventListener("DOMContentLoaded", run);
})();
