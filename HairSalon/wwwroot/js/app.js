const state = {
  service: null,
  stylist: null,
  date: null,
  time: null,
  services: [],
  stylists: [],
};

const $ = (id) => document.getElementById(id);

const money = (n) => `₹${Number(n).toLocaleString("en-IN")}`;

function todayIso() {
  const d = new Date();
  d.setMinutes(d.getMinutes() - d.getTimezoneOffset());
  return d.toISOString().slice(0, 10);
}

async function api(path, options = {}) {
  const res = await fetch(path, {
    headers: { "Content-Type": "application/json" },
    ...options,
  });
  if (res.status === 204) return null;
  const data = await res.json().catch(() => ({}));
  if (!res.ok) throw new Error(data.error || `Request failed (${res.status})`);
  return data;
}

function toast(text) {
  const el = $("toast");
  el.textContent = text;
  el.classList.add("show");
  clearTimeout(toast.timer);
  toast.timer = setTimeout(() => el.classList.remove("show"), 2600);
}

function renderServices() {
  $("services").innerHTML = state.services.map((s) => `
    <button type="button" class="choice ${state.service === s.id ? "selected" : ""}" data-id="${s.id}">
      <strong>${s.name}</strong>
      <small>${s.description}</small>
      <span class="price">${money(s.price)} · ${s.durationMinutes} min</span>
    </button>`).join("");
}

function renderStylists() {
  $("stylists").innerHTML = state.stylists.map((s) => `
    <button type="button" class="choice ${state.stylist === s.id ? "selected" : ""}" data-id="${s.id}">
      <strong>${s.name}</strong>
      <small>${s.specialty}</small>
    </button>`).join("");
}

function updateSummary() {
  const service = state.services.find((s) => s.id === state.service);
  const stylist = state.stylists.find((s) => s.id === state.stylist);
  $("sum-service").textContent = service ? service.name : "—";
  $("sum-stylist").textContent = stylist ? stylist.name : "—";
  $("sum-when").textContent = state.date && state.time ? `${state.date} at ${state.time}` : "—";
  $("sum-price").textContent = service ? money(service.price) : "—";
  $("submit-btn").disabled = !(service && stylist && state.date && state.time);
}

async function loadSlots() {
  state.time = null;
  updateSummary();
  const slotsEl = $("slots");
  slotsEl.innerHTML = "";

  if (!state.service || !state.stylist || !state.date) {
    $("slot-hint").textContent = "Select a service, stylist and date to see open times.";
    return;
  }

  $("slot-hint").textContent = "Checking availability…";
  try {
    const q = new URLSearchParams({ serviceId: state.service, stylistId: state.stylist, date: state.date });
    const slots = await api(`/api/availability?${q}`);
    if (slots.length === 0) {
      $("slot-hint").textContent = "No free slots on this day. Try another date or stylist.";
      return;
    }
    $("slot-hint").textContent = `${slots.length} open slot(s). Pick a time.`;
    slotsEl.innerHTML = slots.map((t) => `<button type="button" class="slot" data-time="${t}">${t}</button>`).join("");
  } catch (err) {
    $("slot-hint").textContent = err.message;
  }
}

function setMessage(text, kind) {
  const el = $("form-message");
  el.textContent = text;
  el.className = `message ${kind || ""}`;
}

async function loadBookings() {
  const list = $("bookings-list");
  try {
    const bookings = await api("/api/bookings");
    if (bookings.length === 0) {
      list.innerHTML = `<div class="empty">No appointments yet. Book one from the Book tab.</div>`;
      return;
    }
    list.innerHTML = bookings.map((b) => `
      <div class="booking">
        <div>
          <h3>${b.serviceName} with ${b.stylistName}</h3>
          <p>${b.customerName} · ${b.phone} · ${b.durationMinutes} min · ${money(b.price)}</p>
        </div>
        <div class="when">${b.date}<small>${b.time}</small></div>
        <button class="btn danger" data-cancel="${b.id}">Cancel</button>
      </div>`).join("");
  } catch (err) {
    list.innerHTML = `<div class="empty">${err.message}</div>`;
  }
}

function showTab(name) {
  document.querySelectorAll(".tab").forEach((t) => t.classList.toggle("active", t.dataset.tab === name));
  document.querySelectorAll(".view").forEach((v) => v.classList.toggle("active", v.id === `view-${name}`));
  if (name === "mine") loadBookings();
}

async function init() {
  $("date").min = todayIso();
  $("date").value = todayIso();
  state.date = todayIso();

  [state.services, state.stylists] = await Promise.all([api("/api/services"), api("/api/stylists")]);
  state.service = state.services[0].id;
  state.stylist = state.stylists[0].id;
  renderServices();
  renderStylists();
  updateSummary();
  loadSlots();
}

$("services").addEventListener("click", (e) => {
  const btn = e.target.closest("[data-id]");
  if (!btn) return;
  state.service = btn.dataset.id;
  renderServices();
  loadSlots();
});

$("stylists").addEventListener("click", (e) => {
  const btn = e.target.closest("[data-id]");
  if (!btn) return;
  state.stylist = btn.dataset.id;
  renderStylists();
  loadSlots();
});

$("date").addEventListener("change", (e) => {
  state.date = e.target.value;
  loadSlots();
});

$("slots").addEventListener("click", (e) => {
  const btn = e.target.closest("[data-time]");
  if (!btn) return;
  state.time = btn.dataset.time;
  document.querySelectorAll(".slot").forEach((s) => s.classList.toggle("selected", s === btn));
  updateSummary();
});

$("booking-form").addEventListener("submit", async (e) => {
  e.preventDefault();
  setMessage("");

  const body = {
    customerName: $("name").value,
    phone: $("phone").value,
    serviceId: state.service,
    stylistId: state.stylist,
    date: state.date,
    time: state.time,
  };

  $("submit-btn").disabled = true;
  try {
    const booking = await api("/api/bookings", { method: "POST", body: JSON.stringify(body) });
    setMessage(`Booked! ${booking.serviceName} with ${booking.stylistName} on ${booking.date} at ${booking.time}.`, "ok");
    toast("Appointment confirmed ✂");
    $("name").value = "";
    $("phone").value = "";
    state.time = null;
    loadSlots();
  } catch (err) {
    setMessage(err.message, "error");
    loadSlots();
  } finally {
    updateSummary();
  }
});

document.querySelectorAll(".tab").forEach((t) => t.addEventListener("click", () => showTab(t.dataset.tab)));

$("refresh-btn").addEventListener("click", loadBookings);

$("bookings-list").addEventListener("click", async (e) => {
  const btn = e.target.closest("[data-cancel]");
  if (!btn) return;
  btn.disabled = true;
  try {
    await api(`/api/bookings/${btn.dataset.cancel}`, { method: "DELETE" });
    toast("Appointment cancelled");
    loadBookings();
  } catch (err) {
    toast(err.message);
    btn.disabled = false;
  }
});

init().catch((err) => {
  setMessage(`Could not load salon data: ${err.message}`, "error");
});
