const statusEl = document.getElementById("status");
const tableBody = document.querySelector("#weatherTable tbody");
const minTempFilterEl = document.getElementById("minTempFilter");
const refreshBtn = document.getElementById("refreshBtn");
const details = document.getElementById("details");
const detailsPre = document.getElementById("detailsPre");

let allRows = [];
let sortKey = "date";
let sortDir = "asc";

function setStatus(text, kind) {
  statusEl.textContent = text || "";
  statusEl.className = "status" + (kind ? " " + kind : "");
}

function formatNumber(value) {
  if (value === null || value === undefined) return "";
  if (Number.isFinite(value)) return value.toFixed(2);
  return String(value);
}

function compare(a, b) {
  const dir = sortDir === "asc" ? 1 : -1;

  const av = a[sortKey];
  const bv = b[sortKey];

  if (sortKey === "date") {
    return (av > bv ? 1 : av < bv ? -1 : 0) * dir;
  }

  const an = (av === null || av === undefined) ? Number.NEGATIVE_INFINITY : av;
  const bn = (bv === null || bv === undefined) ? Number.NEGATIVE_INFINITY : bv;
  return (an - bn) * dir;
}

function applyFilterAndRender() {
  const minTemp = minTempFilterEl.value === "" ? null : Number(minTempFilterEl.value);

  const filtered = allRows.filter(r => {
    if (minTemp === null) return true;
    if (r.min === null || r.min === undefined) return false;
    return r.min >= minTemp;
  });

  filtered.sort(compare);
  renderRows(filtered);
}

function renderRows(rows) {
  tableBody.innerHTML = "";
  for (const row of rows) {
    const tr = document.createElement("tr");
    tr.innerHTML = `
      <td>${row.date}</td>
      <td>${formatNumber(row.min)}</td>
      <td>${formatNumber(row.max)}</td>
      <td>${formatNumber(row.precip)}</td>
      <td>${row.status}${row.error ? `<div class="error">${row.error}</div>` : ""}</td>
    `;

    tr.addEventListener("click", () => {
      details.hidden = false;
      detailsPre.textContent = JSON.stringify(row.raw, null, 2);
    });

    tableBody.appendChild(tr);
  }
}

async function load() {
  details.hidden = true;
  setStatus("Loading weather data...", "loading");

  try {
    const res = await fetch("/api/weather", { headers: { "Accept": "application/json" } });
    if (!res.ok) {
      throw new Error(`Backend error: HTTP ${res.status}`);
    }
    const data = await res.json();

    allRows = (data || []).map(x => ({
      date: x.date || "",
      min: x.minTemperatureC ?? null,
      max: x.maxTemperatureC ?? null,
      precip: x.precipitationMm ?? null,
      status: x.status || "",
      error: x.errorMessage || "",
      raw: x
    }));

    setStatus(`Loaded ${allRows.length} entries. Click a row to see details.`, "");
    applyFilterAndRender();
  } catch (err) {
    setStatus(`Failed to load data: ${err.message}`, "error");
    tableBody.innerHTML = "";
  }
}

document.querySelectorAll("button.sort").forEach(btn => {
  btn.addEventListener("click", () => {
    const key = btn.getAttribute("data-sort");
    if (!key) return;

    if (sortKey === key) {
      sortDir = sortDir === "asc" ? "desc" : "asc";
    } else {
      sortKey = key;
      sortDir = "asc";
    }
    applyFilterAndRender();
  });
});

minTempFilterEl.addEventListener("input", () => applyFilterAndRender());
refreshBtn.addEventListener("click", () => load());

load();
