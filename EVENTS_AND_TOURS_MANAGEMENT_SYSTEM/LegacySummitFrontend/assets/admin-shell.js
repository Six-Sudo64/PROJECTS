(function () {
  const page = document.body.dataset.page || "";
  const current = LegacyApp.requireAuth([
    "SystemAdmin", "EventsTeam", "Finance", "InternalAuditor",
    "GeneralManager", "ManagingDirector", "CheckInStaff"
  ]);
  if (!current) return;

  const nav = [
    ["dashboard", "admin-dashboard.html", "layout-dashboard", "Dashboard"],
    ["events", "admin-events.html", "calendar-days", "Events"],
    ["operations", "admin-operations.html", "briefcase-business", "Operations centre"],
    ["attendees", "admin-attendees.html", "users", "Attendees"],
    ["payments", "admin-payments.html", "credit-card", "Payments & approvals"],
    ["checkin", "admin-checkin.html", "scan-line", "Check-in"],
    ["reports", "admin-reports.html", "chart-no-axes-combined", "Revenue & records"],
    ["notifications", "admin-notifications.html", "send", "Guest communications"],
    ["audit", "admin-audit.html", "history", "Audit log"],
    ["roles", "admin-roles.html", "shield-check", "Users & roles"],
    ["settings", "admin-settings.html", "settings", "System configuration"]
  ];

  const role = current.user.role;
  const rolePages = {
    SystemAdmin: nav.map(([key]) => key),
    EventsTeam: ["dashboard", "events", "operations", "attendees", "payments", "checkin", "reports", "notifications"],
    Finance: ["dashboard", "events", "operations", "attendees", "payments", "reports", "notifications"],
    InternalAuditor: ["dashboard", "events", "operations", "attendees", "payments", "checkin", "reports", "notifications", "audit"],
    GeneralManager: ["dashboard", "events", "operations", "payments", "reports", "audit"],
    ManagingDirector: ["dashboard", "events", "operations", "payments", "reports", "audit"],
    CheckInStaff: ["operations", "checkin"]
  };
  const visible = nav.filter(([key]) => (rolePages[role] || []).includes(key));

  const sidebar = document.getElementById("sidebarMount");
  if (sidebar) {
    sidebar.innerHTML = `
      <aside class="sidebar" id="sidebar">
        <div class="brand">
          <img src="scenery-guesthouse-logo.png" alt="Scenery Guesthouse and Scenery Travel and Tours">
          <div><strong>Scenery Events and Tours</strong><span>Event operations</span></div>
        </div>
        <nav class="nav">
          ${visible.map(([key, href, icon, label]) => `<a class="${page === key ? "active" : ""}" href="${href}"><i data-lucide="${icon}"></i>${label}</a>`).join("")}
        </nav>
        <div class="sidebar-user">
          <strong>${LegacyApp.escapeHtml(current.user.fullName || current.user.username)}</strong>
          <span>${LegacyApp.escapeHtml(role)}</span>
          <button class="btn btn-secondary" type="button" onclick="LegacyApp.logout()"><i data-lucide="log-out"></i> Sign out</button>
        </div>
      </aside>`;
  }

  window.toggleSidebar = () => document.getElementById("sidebar")?.classList.toggle("open");
  if (window.lucide) window.lucide.createIcons();

  if (!document.querySelector('script[data-support-assistant]')) {
    const supportScript = document.createElement("script");
    supportScript.src = "assets/support-assistant.js";
    supportScript.dataset.supportAssistant = "true";
    document.body.appendChild(supportScript);
  }
})();
