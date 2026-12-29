/* MIT License · Copyright (c) 2026 Elena Me · SiaPLC-HMI-Mini (SiaGlobe, SiaPLC) · Source: https://siaplc.ru · MANIFEST-CODE-MIT */
// Понятные окна самого редактора вместо браузерных prompt/confirm.
// Школьник видит только вопрос по делу, без технического адреса встроенного сервера.

const backdrop = document.getElementById("editor-dialog");
const titleEl = document.getElementById("editor-dialog-title");
const messageEl = document.getElementById("editor-dialog-message");
const inputEl = document.getElementById("editor-dialog-input");
const errorEl = document.getElementById("editor-dialog-error");
const cancelBtn = document.getElementById("editor-dialog-cancel");
const okBtn = document.getElementById("editor-dialog-ok");

let active = null;

function focusables() {
  return [inputEl, cancelBtn, okBtn].filter((el) => el && !el.hidden && !el.disabled);
}

function finish(value) {
  if (!active) return;
  const current = active;
  active = null;
  backdrop.hidden = true;
  errorEl.hidden = true;
  inputEl.hidden = true;
  cancelBtn.hidden = false;
  const previous = current.previousFocus;
  if (previous && typeof previous.focus === "function" && document.contains(previous)) {
    try { previous.focus({ preventScroll: true }); } catch (_) { /* фокус вернуть необязательно */ }
  }
  current.resolve(value);
}

function cancel() {
  if (!active) return;
  finish(active.mode === "text" ? null : false);
}

function submit() {
  if (!active) return;
  if (active.mode === "text") {
    const value = inputEl.value.trim();
    if (!value) {
      errorEl.hidden = false;
      inputEl.focus();
      return;
    }
    finish(value);
    return;
  }
  finish(active.mode === "notice" ? undefined : true);
}

function openDialog(options) {
  if (!backdrop) return Promise.reject(new Error("Встроенное окно редактора не найдено"));
  if (active) finish(active.mode === "text" ? null : false);
  return new Promise((resolve) => {
    active = { resolve, mode: options.mode, previousFocus: document.activeElement };
    titleEl.textContent = options.title || "";
    messageEl.textContent = options.message || "";
    messageEl.hidden = !options.message;
    inputEl.hidden = options.mode !== "text";
    inputEl.value = options.mode === "text" ? (options.value || "") : "";
    inputEl.placeholder = options.placeholder || "";
    errorEl.hidden = true;
    cancelBtn.hidden = options.mode === "notice";
    cancelBtn.textContent = options.cancelLabel || "Отмена";
    okBtn.textContent = options.confirmLabel || (options.mode === "notice" ? "Понятно" : "OK");
    backdrop.hidden = false;
    requestAnimationFrame(() => {
      if (!active) return;
      if (options.mode === "text") {
        inputEl.focus();
        inputEl.select();
      } else if (options.mode === "notice" || options.focusConfirm) {
        okBtn.focus();
      } else {
        // Для удаления по умолчанию в фокусе безопасная кнопка «Отмена».
        cancelBtn.focus();
      }
    });
  });
}

export function askText(options) {
  return openDialog({ ...options, mode: "text" });
}

export function askConfirm(options) {
  return openDialog({ ...options, mode: "confirm" });
}

export function showNotice(options) {
  return openDialog({ ...options, mode: "notice" });
}

if (backdrop) {
  okBtn.addEventListener("click", submit);
  cancelBtn.addEventListener("click", cancel);
  inputEl.addEventListener("input", () => { errorEl.hidden = true; });
  backdrop.addEventListener("click", (event) => { if (event.target === backdrop) cancel(); });
  backdrop.addEventListener("keydown", (event) => {
    if (!active) return;
    if (event.key === "Escape") {
      event.preventDefault();
      event.stopPropagation();
      cancel();
      return;
    }
    if (event.key === "Tab") {
      const items = focusables();
      if (!items.length) return;
      event.preventDefault();
      const at = items.indexOf(document.activeElement);
      const step = event.shiftKey ? -1 : 1;
      items[(at + step + items.length) % items.length].focus();
      return;
    }
    if (event.key === "Enter" && active.mode === "text" && event.target === inputEl) {
      event.preventDefault();
      submit();
      return;
    }
    // Не даём Delete/Backspace и горячим клавишам редактора сработать под окном.
    event.stopPropagation();
  });
}
