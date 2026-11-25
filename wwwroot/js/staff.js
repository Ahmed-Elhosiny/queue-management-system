// Staff page: pick your counter once, then call / recall / complete /
// no-show / transfer. Waiting counts refresh every 3 seconds.

let counterId = null;
let currentTicket = null;

const el = id => document.getElementById(id);

async function init() {
  const [counters, services] = await Promise.all([
    fetch('/api/counters').then(r => r.json()),
    fetch('/api/services').then(r => r.json())
  ]);

  const counterSelect = el('counter-select');
  for (const c of counters) {
    const opt = document.createElement('option');
    opt.value = c.id;
    opt.textContent = c.name;
    counterSelect.appendChild(opt);
  }
  counterId = counters.length ? counters[0].id : null;
  counterSelect.onchange = () => { counterId = Number(counterSelect.value); loadCurrent(); };

  const transferSelect = el('transfer-service');
  for (const s of services) {
    const opt = document.createElement('option');
    opt.value = s.id;
    opt.textContent = s.name;
    transferSelect.appendChild(opt);
  }

  el('btn-next').onclick = callNext;
  el('btn-recall').onclick = () => action('/api/staff/recall');
  el('btn-complete').onclick = () => action('/api/staff/complete');
  el('btn-noshow').onclick = () => action('/api/staff/no-show');
  el('btn-transfer').onclick = transfer;

  loadCurrent();
  refreshWaiting();
  setInterval(refreshWaiting, 3000);
}

async function callNext() {
  el('staff-error').textContent = '';
  const res = await fetch('/api/staff/call-next', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ counterId, serviceId: null })
  });
  const data = await res.json();
  if (!res.ok) { el('staff-error').textContent = data.error || 'خطأ'; return; }
  if (!data.ticket) { el('staff-error').textContent = 'لا يوجد منتظرون'; return; }
  setCurrent(data.ticket);
  refreshWaiting();
}

async function action(url) {
  if (!currentTicket) return;
  el('staff-error').textContent = '';
  const res = await fetch(url, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ ticketId: currentTicket.id })
  });
  const data = await res.json();
  if (!res.ok) { el('staff-error').textContent = data.error || 'خطأ'; return; }
  if (url.endsWith('complete') || url.endsWith('no-show')) setCurrent(null);
  else setCurrent(data.ticket);
  refreshWaiting();
}

async function transfer() {
  if (!currentTicket) return;
  el('staff-error').textContent = '';
  const res = await fetch('/api/staff/transfer', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ ticketId: currentTicket.id, newServiceId: Number(el('transfer-service').value) })
  });
  const data = await res.json();
  if (!res.ok) { el('staff-error').textContent = data.error || 'خطأ'; return; }
  setCurrent(null);
  refreshWaiting();
}

async function loadCurrent() {
  if (!counterId) return;
  const res = await fetch('/api/staff/current?counterId=' + counterId);
  const data = await res.json();
  setCurrent(data.ticket);
}

function setCurrent(ticket) {
  currentTicket = ticket;
  const div = el('current-ticket');
  const has = !!ticket;
  div.className = 'current-ticket' + (has ? '' : ' empty');
  div.textContent = has ? ticket.code + ' — ' + ticket.serviceName : 'لا يوجد عميل حالياً';
  el('btn-recall').disabled = !has;
  el('btn-complete').disabled = !has;
  el('btn-noshow').disabled = !has;
  el('btn-transfer').disabled = !has;
}

async function refreshWaiting() {
  try {
    const rows = await fetch('/api/staff/waiting').then(r => r.json());
    const tbody = document.querySelector('#waiting-table tbody');
    tbody.innerHTML = '';
    for (const r of rows) {
      const tr = document.createElement('tr');
      const td1 = document.createElement('td');
      const td2 = document.createElement('td');
      td1.textContent = r.serviceName;
      td2.textContent = r.waiting;
      tr.appendChild(td1);
      tr.appendChild(td2);
      tbody.appendChild(tr);
    }
  } catch (e) { console.error(e); }
}

init();
