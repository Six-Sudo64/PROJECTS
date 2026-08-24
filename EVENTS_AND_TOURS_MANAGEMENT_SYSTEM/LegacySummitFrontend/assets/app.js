(function () {
  const productionApi = "https://legacysummitapi20260618104759-ehg7g0edfggdcyhf.southafricanorth-01.azurewebsites.net/api";
  const productionHosts = ["legacyleadershipsummit.scenery.co.ls", "scenery-legacy-summit.netlify.app"];
  const isLocal = ["localhost", "127.0.0.1"].includes(location.hostname);
  const API = localStorage.getItem("legacyApiBase") || (
    isLocal ? "http://localhost:5146/api" :
    productionHosts.includes(location.hostname) ? productionApi :
    (location.origin + "/api")
  );
  const sessionKey = "legacySession";

  function readStore(storage) {
    try { return JSON.parse(storage.getItem(sessionKey) || "null"); }
    catch { return null; }
  }

  function session() {
    return readStore(localStorage) || readStore(sessionStorage);
  }

  function setSession(value) {
    const raw = JSON.stringify(value);
    try { localStorage.setItem(sessionKey, raw); } catch { /* ignore quota / private mode */ }
    try { sessionStorage.setItem(sessionKey, raw); } catch { /* ignore */ }
  }

  function clearSession() {
    try { localStorage.removeItem(sessionKey); } catch { /* ignore */ }
    try { sessionStorage.removeItem(sessionKey); } catch { /* ignore */ }
  }

  async function api(path, options = {}) {
    const current = session();
    const headers = new Headers(options.headers || {});
    if (!(options.body instanceof FormData) && options.body !== undefined && !headers.has("Content-Type")) {
      headers.set("Content-Type", "application/json");
    }
    if (current?.token) headers.set("Authorization", `Bearer ${current.token}`);

    let response;
    try {
      response = await fetch(`${API}${path}`, { ...options, headers, credentials: "same-origin" });
    } catch {
      throw new Error("The service is currently unreachable. Confirm that the API is running and try again.");
    }
    const contentType = response.headers.get("content-type") || "";
    let data = null;
    if (contentType.includes("application/json")) data = await response.json();
    else if (contentType.startsWith("image/") || contentType.includes("pdf")) data = await response.blob();
    else data = await response.text();

    if (!response.ok) {
      if (response.status === 401 && !path.startsWith("/Auth/login") && !path.startsWith("/Auth/setup-status")) {
        clearSession();
      }
      const error = new Error(data?.message || data?.title || `Request failed (${response.status})`);
      error.status = response.status;
      error.data = data;
      throw error;
    }
    return data;
  }

  function homeForRole(role) {
    if (role === "Client") return "client-portal.html";
    if (role === "CheckInStaff") return "admin-checkin.html";
    return "admin-dashboard.html";
  }

  function requireAuth(roles) {
    const current = session();
    if (!current?.token || !current?.user) {
      location.replace(roles?.includes("Client") ? "client-register.html" : "admin-login.html");
      return null;
    }
    if (roles?.length && !roles.includes(current.user.role)) {
      location.replace(homeForRole(current.user.role));
      return null;
    }
    return current;
  }

  function logout() {
    const role = session()?.user?.role;
    clearSession();
    location.replace(role === "Client" ? "client-register.html" : "admin-login.html");
  }

  function escapeHtml(value) {
    return String(value ?? "").replace(/[&<>'"]/g, char => ({
      "&": "&amp;", "<": "&lt;", ">": "&gt;", "'": "&#39;", '"': "&quot;"
    })[char]);
  }

  function money(amount, currency = "LSL") {
    try { return new Intl.NumberFormat(undefined, { style: "currency", currency }).format(Number(amount || 0)); }
    catch { return `${currency} ${Number(amount || 0).toFixed(2)}`; }
  }

  function date(value, includeTime = true) {
    if (!value) return "Not set";
    const parsed = new Date(value);
    if (Number.isNaN(parsed.getTime())) return String(value);
    return parsed.toLocaleString(undefined, includeTime
      ? { dateStyle: "medium", timeStyle: "short" }
      : { dateStyle: "medium" });
  }

  function inputDate(value) {
    if (!value) return "";
    const d = new Date(value);
    const local = new Date(d.getTime() - d.getTimezoneOffset() * 60000);
    return local.toISOString().slice(0, 16);
  }

  function badge(status) {
    const safeStatus = escapeHtml(status || "unknown");
    const label = safeStatus.replaceAll("_", " ");
    return `<span class="badge ${safeStatus}">${label}</span>`;
  }

  function notify(message, type = "info") {
    let region = document.querySelector(".toast-region");
    if (!region) {
      region = document.createElement("div");
      region.className = "toast-region";
      document.body.appendChild(region);
    }
    const toast = document.createElement("div");
    toast.className = `toast ${type}`;
    toast.textContent = message;
    region.appendChild(toast);
    setTimeout(() => toast.remove(), 4500);
  }

  function openModal(id) { document.getElementById(id)?.classList.add("open"); }
  function closeModal(id) { document.getElementById(id)?.classList.remove("open"); }

  const eyeOpen = '<svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true"><path d="M2 12s3.5-7 10-7 10 7 10 7-3.5 7-10 7S2 12 2 12Z"/><circle cx="12" cy="12" r="3"/></svg>';
  const eyeOff = '<svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true"><path d="M3 3l18 18"/><path d="M10.6 10.6a2 2 0 0 0 2.8 2.8"/><path d="M9.9 5.1A11 11 0 0 1 12 5c6.5 0 10 7 10 7a18 18 0 0 1-4.2 5.2"/><path d="M6.1 6.1C3.8 7.8 2 12 2 12s3.5 7 10 7a10 10 0 0 0 4.2-.9"/></svg>';

  function bindPasswordToggles(root) {
    (root || document).querySelectorAll("input[type=password]").forEach(input => {
      if (input.closest(".password-wrap")) return;
      const wrap = document.createElement("div");
      wrap.className = "password-wrap";
      input.parentNode.insertBefore(wrap, input);
      wrap.appendChild(input);
      const button = document.createElement("button");
      button.type = "button";
      button.className = "password-toggle";
      button.setAttribute("aria-label", "Show password");
      button.innerHTML = eyeOpen;
      button.addEventListener("click", () => {
        const hidden = input.type === "password";
        input.type = hidden ? "text" : "password";
        button.setAttribute("aria-label", hidden ? "Hide password" : "Show password");
        button.innerHTML = hidden ? eyeOff : eyeOpen;
      });
      wrap.appendChild(button);
    });
  }

  if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", () => bindPasswordToggles(document));
  } else {
    bindPasswordToggles(document);
  }

  window.LegacyApp = {
    API, api, session, setSession, clearSession, requireAuth, logout, homeForRole,
    escapeHtml, money, date, inputDate, badge, notify, openModal, closeModal, bindPasswordToggles
  };
})();
