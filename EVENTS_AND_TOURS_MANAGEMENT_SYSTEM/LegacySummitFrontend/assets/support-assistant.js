(function () {
  if (document.getElementById("supportAssistant")) return;
  const root = document.createElement("div");
  root.id = "supportAssistant";
  root.innerHTML = `
    <button class="support-launcher" id="supportLauncher" type="button" aria-expanded="false">
      <i data-lucide="messages-square"></i><span>Support</span>
    </button>
    <aside class="support-drawer" id="supportDrawer" aria-hidden="true">
      <header><div><small>Scenery concierge</small><strong>Event support</strong></div><button class="icon-btn btn btn-secondary" id="supportClose" title="Close support"><i data-lucide="x"></i></button></header>
      <div class="support-presence"><span></span><div><strong>Here when you need a hand</strong><small>Role-aware guidance with human escalation.</small></div></div>
      <div class="support-messages" id="supportMessages"><div class="support-message assistant">Ask about an event, payment approval, QR tickets, venue directions, check-in, evaluations, or your access.</div></div>
      <div class="support-prompts">
        <button type="button" data-question="How does payment approval work?">Payment approval</button>
        <button type="button" data-question="How do I get directions to the venue?">Venue directions</button>
        <button type="button" data-question="How does one-time QR check-in work?">QR check-in</button>
      </div>
      <form id="supportForm"><label for="supportQuestion">Ask a question</label><div><input id="supportQuestion" maxlength="1000" autocomplete="off" placeholder="Type your question" required><button class="btn btn-success icon-btn" title="Send question"><i data-lucide="send"></i></button></div></form>
    </aside>`;
  document.body.appendChild(root);
  const launcher = document.getElementById("supportLauncher");
  const drawer = document.getElementById("supportDrawer");
  const question = document.getElementById("supportQuestion");
  const messages = document.getElementById("supportMessages");

  function setOpen(open) {
    drawer.classList.toggle("open", open);
    drawer.setAttribute("aria-hidden", String(!open));
    launcher.setAttribute("aria-expanded", String(open));
    if (open) question.focus();
  }
  launcher.onclick = () => setOpen(!drawer.classList.contains("open"));
  document.getElementById("supportClose").onclick = () => setOpen(false);

  async function ask(value) {
    const user = document.createElement("div");
    user.className = "support-message user";
    user.textContent = value;
    messages.appendChild(user);
    const waiting = document.createElement("div");
    waiting.className = "support-message assistant waiting";
    waiting.textContent = "Checking the event workspace...";
    messages.appendChild(waiting);
    messages.scrollTop = messages.scrollHeight;
    try {
      const result = await LegacyApp.api("/Support/ask", { method: "POST", body: JSON.stringify({ question: value }) });
      waiting.textContent = result.answer;
      const contacts = document.createElement("small");
      contacts.className = "support-contact";
      contacts.textContent = `${result.escalationLabel}: ${result.escalationPhone} · ${result.escalationEmail}`;
      waiting.appendChild(contacts);
    } catch (error) {
      waiting.textContent = error.message || "Support is temporarily unavailable. Event enquiries: events@scenery.co.ls.";
    }
    waiting.classList.remove("waiting");
    messages.scrollTop = messages.scrollHeight;
  }

  document.getElementById("supportForm").addEventListener("submit", event => {
    event.preventDefault();
    const value = question.value.trim();
    if (!value) return;
    question.value = "";
    ask(value);
  });
  root.querySelectorAll("[data-question]").forEach(button => button.onclick = () => ask(button.dataset.question));
  if (window.lucide) lucide.createIcons();
})();
