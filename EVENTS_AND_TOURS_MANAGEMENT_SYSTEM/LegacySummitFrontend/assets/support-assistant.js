(function () {
  if (document.getElementById("supportAssistant")) return;
  const root = document.createElement("div");
  root.id = "supportAssistant";
  root.innerHTML = `
    <button class="support-launcher" id="supportLauncher" type="button" aria-expanded="false">
      <i data-lucide="messages-square"></i><span>Concierge</span>
    </button>
    <aside class="support-drawer" id="supportDrawer" aria-hidden="true">
      <header><div><small>Scenery concierge</small><strong>Ask anything useful</strong></div><button class="icon-btn btn btn-secondary" id="supportClose" title="Close support"><i data-lucide="x"></i></button></header>
      <div class="support-presence"><span></span><div><strong>Live when the network is available</strong><small>Weather, travel, local orientation, tickets and access.</small></div></div>
      <div class="support-messages" id="supportMessages"><div class="support-message assistant">Ask about the weather and what to wear, travel into Lesotho, currency, local orientation, tourism, or tickets, payments, check-in and your access.</div></div>
      <div class="support-prompts">
        <button type="button" data-question="What is the weather in Maseru and what should I wear?">Weather &amp; clothing</button>
        <button type="button" data-question="How do I travel into Lesotho and reach Maseru?">Travel</button>
        <button type="button" data-question="What is the loti and how does it relate to the rand?">Currency</button>
        <button type="button" data-question="How does payment approval work?">Payments</button>
      </div>
      <form id="supportForm"><label for="supportQuestion">Ask a question</label><div><input id="supportQuestion" maxlength="2000" autocomplete="off" placeholder="Weather, travel, tickets, anything practical" required><button class="btn btn-success icon-btn" title="Send question"><i data-lucide="send"></i></button></div></form>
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
    waiting.textContent = "Checking live sources and the event workspace...";
    messages.appendChild(waiting);
    messages.scrollTop = messages.scrollHeight;
    try {
      const result = await LegacyApp.api("/Support/ask", { method: "POST", body: JSON.stringify({ question: value }) });
      waiting.textContent = result.answer;
      if (result.sources?.length) {
        const sources = document.createElement("small");
        sources.className = "support-contact";
        sources.textContent = "Sources: " + result.sources.join(", ");
        waiting.appendChild(sources);
      }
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
