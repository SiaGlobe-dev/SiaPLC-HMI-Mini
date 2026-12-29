/* SiaGlobe: параметры виджета. В srcdoc-встраивании (панель/HMI) widget.json
   запрашивать нельзя — относительный URL уходит в корень и даёт 404;
   параметры приходят сообщением из панели. */
function siaWidgetJsonFetch() {
  if (window.__siaEmbedded || window.parent !== window) {
    return Promise.resolve({
      ok: false,
      json: function () { return Promise.resolve({}); }
    });
  }
  return fetch("widget.json", { cache: "no-store" });
}
/* MIT License · Copyright (c) 2026 Elena Me · SiaPLC-AiStudio (SiaGlobe, SiaPLC) · Source: https://siaplc.ru · MANIFEST-CODE-MIT */
(function () {
  "use strict";

  // Команды 1…14. У каждого состояния два облика: контур из SiaPogoda (12 штатных
  // контуров + 2 добавленных в том же стиле) и эмодзи из черновика Капитана
  // (10 авторских + 4 добавленных). Количество и нумерация в наборах совпадают.
  var ICONS = [
    { code: "clear", name: "Ясно", emoji: "☀️", line:
      "M12,7.6 A4.4,4.4 0 1,1 11.99,7.6 Z " +
      "M12,2.6 L12,5 M12,19 L12,21.4 M2.6,12 L5,12 M19,12 L21.4,12 " +
      "M5.4,5.4 L7.1,7.1 M16.9,16.9 L18.6,18.6 M18.6,5.4 L16.9,7.1 M7.1,16.9 L5.4,18.6" },
    { code: "light-cloudy", name: "Малооблачно", emoji: "🌤️", line:
      "M7.2,4.4 A2.6,2.6 0 1,1 7.19,4.4 Z M7.2,1.1 L7.2,2.3 M2.5,4.4 L3.7,4.4 " +
      "M3.9,1.7 L4.8,2.6 M10.5,1.7 L9.6,2.6 M3.9,7.1 L4.8,6.2 M10.5,7.1 L9.6,6.2 " +
      "M10.8,20 L18,20 A3.2,3.2 0 0,0 18.2,13.8 A4.8,4.8 0 0,0 9.2,14.9 A2.5,2.5 0 0,0 10.8,20 Z" },
    { code: "partly-cloudy", name: "Переменная облачность", emoji: "⛅", line:
      "M8.4,4.9 A3.1,3.1 0 1,1 8.39,4.9 Z " +
      "M8.4,2.6 L8.4,4.2 M2.9,8 L4.5,8 M4.5,4.1 L5.6,5.2 M12.3,4.1 L11.2,5.2 " +
      "M9.6,19 L17.6,19 A3.4,3.4 0 0,0 17.6,12.2 A5.2,5.2 0 0,0 8,13.8 A2.6,2.6 0 0,0 9.6,19 Z" },
    { code: "cloudy", name: "Пасмурно", emoji: "☁️", line:
      "M7,18.5 L17.2,18.5 A3.7,3.7 0 0,0 17.4,11.1 A5.6,5.6 0 0,0 6.8,12.3 A3.1,3.1 0 0,0 7,18.5 Z" },
    { code: "overcast", name: "Облачно", emoji: "🌥️", line:
      "M9,15.5 L17,15.5 A3,3 0 0,0 17,9.5 A4.6,4.6 0 0,0 8.3,10.5 A2.6,2.6 0 0,0 9,15.5 Z " +
      "M4,19.5 L17.5,19.5" },
    { code: "rain-light", name: "Небольшой дождь", emoji: "🌦️", line:
      "M6.5,14.5 L16.5,14.5 A3.4,3.4 0 0,0 16.7,7.7 A5.3,5.3 0 0,0 6.7,8.8 A2.9,2.9 0 0,0 6.5,14.5 Z " +
      "M9,17.4 L8,19.6 M12.4,17.4 L11.4,19.6 M15.8,17.4 L14.8,19.6" },
    { code: "rain", name: "Дождь", emoji: "🌧️", line:
      "M6.5,13.5 L16.5,13.5 A3.4,3.4 0 0,0 16.7,6.7 A5.3,5.3 0 0,0 6.7,7.8 A2.9,2.9 0 0,0 6.5,13.5 Z " +
      "M8.2,16.2 L6.8,19.6 M11.4,16.2 L10,19.6 M14.6,16.2 L13.2,19.6 M17.8,16.2 L16.4,19.6" },
    { code: "rain-heavy", name: "Сильный дождь", emoji: "☔", line:
      "M6.5,12.5 L16.5,12.5 A3.4,3.4 0 0,0 16.7,5.7 A5.3,5.3 0 0,0 6.7,6.8 A2.9,2.9 0 0,0 6.5,12.5 Z " +
      "M7.4,14.6 L5.5,19.2 M10.6,14.6 L8.7,19.2 M13.8,14.6 L11.9,19.2 M17,14.6 L15.1,19.2 M20,14.6 L18.4,18.4" },
    { code: "drizzle", name: "Морось", emoji: "💧", line:
      "M6.5,13.5 L16.5,13.5 A3.4,3.4 0 0,0 16.7,6.7 A5.3,5.3 0 0,0 6.7,7.8 A2.9,2.9 0 0,0 6.5,13.5 Z " +
      "M9.4,15.8 L8.7,18.8 M12,15.8 L11.3,18.8 M14.6,15.8 L13.9,18.8 " +
      "M8.6,19.6 L9.1,20.8 M12,19.6 L12.5,20.8 M15.4,19.6 L15.9,20.8" },
    { code: "thunder", name: "Гроза", emoji: "⛈️", line:
      "M6.5,13.5 L16.5,13.5 A3.4,3.4 0 0,0 16.7,6.7 A5.3,5.3 0 0,0 6.7,7.8 A2.9,2.9 0 0,0 6.5,13.5 Z " +
      "M12.6,15.4 L9.6,20 L12,20 L10.6,23.4" },
    { code: "snow", name: "Снег", emoji: "❄️", line:
      "M6.5,13.5 L16.5,13.5 A3.4,3.4 0 0,0 16.7,6.7 A5.3,5.3 0 0,0 6.7,7.8 A2.9,2.9 0 0,0 6.5,13.5 Z " +
      "M9,16.6 L9,19 M7.8,17.8 L10.2,17.8 M7.8,16.6 L10.2,19 M10.2,16.6 L7.8,19 " +
      "M15,16.6 L15,19 M13.8,17.8 L16.2,17.8 M13.8,16.6 L16.2,19 M16.2,16.6 L13.8,19" },
    { code: "fog", name: "Туман", emoji: "🌫️", line:
      "M5,10 L19,10 M4,13.6 L17,13.6 M7,17.2 L19,17.2" },
    { code: "wind", name: "Ветер", emoji: "🌬️", line:
      "M3.5,9.5 L14.5,9.5 A3,3 0 1,0 11.9,5 " +
      "M3.5,14 L18,14 A2.8,2.8 0 1,1 15.6,18.3" },
    { code: "rainbow", name: "Радуга", emoji: "🌈", line:
      "M3,19 A9,9 0 0,1 21,19 M6.4,19 A5.6,5.6 0 0,1 17.6,19 M9.8,19 A2.2,2.2 0 0,1 14.2,19" }
  ];

  function yes(value, fallback) {
    if (value === undefined || value === null || value === "") return fallback;
    if (typeof value === "boolean") return value;
    var text = String(value).toLowerCase();
    return !(text === "0" || text === "false" || text === "off" || text === "no" || text === "нет");
  }

  function integer(value) {
    if (value === undefined || value === null || value === "") return null;
    var number = Number(String(value).replace(",", "."));
    if (!isFinite(number)) return null;
    return Math.trunc(number);
  }

  function setOf(demo) {
    var raw = String(demo.iconSet || "pogoda").trim().toLowerCase();
    return raw === "my" || raw === "mine" || raw === "author" || raw === "emoji"
      || raw === "мои" || raw === "эмодзи" ? "my" : "pogoda";
  }

  function apply(demo, query) {
    var card = document.getElementById("card");
    var title = document.getElementById("title");
    var badge = document.getElementById("command");
    var shape = document.getElementById("shape");
    var emoji = document.getElementById("emoji");
    var name = document.getElementById("name");
    if (!card || !shape || !title || !badge || !emoji || !name) return;

    // Два живых контракта панели. Пульт FBD кладёт число под ключом привязки
    // (weather_code), а редактор HMI — ещё и в value. Сначала читаем ключ привязки:
    // так виджет работает и в редакторе, и в настоящем пульте FBD/HMI.
    var bindKey = demo.bind ? String(demo.bind) : "";
    var raw = bindKey && demo[bindKey] !== undefined && demo[bindKey] !== null && demo[bindKey] !== ""
      ? demo[bindKey]
      : demo.value;
    if (raw === undefined || raw === null || raw === "") raw = demo.command;
    var command = integer(raw);
    var item = command !== null && command >= 1 && command <= ICONS.length ? ICONS[command - 1] : null;
    var style = setOf(demo);
    var titleText = demo.title == null ? "ПОГОДА" : String(demo.title).trim();

    title.textContent = titleText;
    card.classList.toggle("no-title", !titleText);
    card.classList.toggle("no-name", !yes(demo.showName, true));
    card.classList.toggle("no-card", !yes(demo.card, true));
    card.classList.toggle("use-emoji", style === "my");
    card.classList.toggle("is-empty", !item);
    card.dataset.command = command === null ? "" : String(command);
    card.dataset.iconset = style;
    badge.textContent = item ? "№ " + command : "—";

    if (item) {
      shape.setAttribute("d", item.line);
      emoji.textContent = item.emoji;
      name.textContent = item.name;
      var setName = style === "my" ? "мои иконки" : "SiaPogoda";
      card.setAttribute("aria-label", item.name + " · команда " + command + " · " + setName);
    } else {
      shape.removeAttribute("d");
      emoji.textContent = "";
      name.textContent = "Нет команды";
      card.setAttribute("aria-label", "Погода не выбрана");
    }
    if (query && query.get("debug") === "1") card.dataset.debug = raw == null ? "" : String(raw);
  }

  function readQuery(demo, query) {
    ["title", "command", "iconSet"].forEach(function (key) {
      var value = query.get(key);
      if (value != null) demo[key] = value;
    });
    ["showName", "card"].forEach(function (key) {
      var value = query.get(key);
      if (value != null) demo[key] = yes(value, true);
    });
  }

  function run() {
    var embedded = !!(window.__siaEmbedded || window.parent !== window);
    var demo = { type: "weather_icon", title: "ПОГОДА", command: 10, iconSet: "pogoda", showName: true, card: true };
    var query = new URLSearchParams(window.location.search || "");
    readQuery(demo, query);
    var card = document.getElementById("card");
    if (embedded && card) card.style.visibility = "hidden";

    window.addEventListener("message", function (event) {
      var message = event.data;
      if (!message || message.source !== "sia-scene" || message.type !== "values") return;
      var values = message.values || {};
      demo.__live = demo.__live || {};
      Object.keys(values).forEach(function (key) {
        demo[key] = values[key];
        demo.__live[key] = values[key];
      });
      if (card) card.style.visibility = "";
      apply(demo, query);
    });

    if (embedded) {
      try { window.parent.postMessage({ source: "sia-widget", type: "ready" }, "*"); } catch (e) {}
      return;
    }

    siaWidgetJsonFetch()
      .then(function (response) { return response.json(); })
      .then(function (widget) {
        var fromFile = (widget && (widget.params || widget.demo)) || {};
        Object.keys(fromFile).forEach(function (key) {
          if (!(demo.__live && Object.prototype.hasOwnProperty.call(demo.__live, key))) demo[key] = fromFile[key];
        });
        readQuery(demo, query);
        apply(demo, query);
      })
      .catch(function () { apply(demo, query); });
  }

  if (document.readyState !== "loading") run();
  else document.addEventListener("DOMContentLoaded", run);
})();
