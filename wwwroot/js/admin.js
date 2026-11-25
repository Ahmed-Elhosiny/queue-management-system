// Admin page: manage services and counters, view the daily report.

const el = id => document.getElementById(id);
let allServices = [];

async function loadAll() {
  allServices = await fetch('/api/admin/services').then(r => r.json());
  const counters = await fetch('/api/admin/counters').then(r => r.json());
  renderServices(allServices);
  renderCounters(counters);
}

function renderServices(services) {
  const tbody = document.querySelector('#services-table tbody');
  tbody.innerHTML = '';
  for (const s of services) {
    const tr = document.createElement('tr');

    const nameTd = document.createElement('td');
    const nameIn = document.createElement('input');
    nameIn.type = 'text'; nameIn.value = s.name;
    nameTd.appendChild(nameIn);

    const prefixTd = document.createElement('td');
    const prefixIn = document.createElement('input');
    prefixIn.type = 'text'; prefixIn.value = s.prefix; prefixIn.maxLength = 3; prefixIn.style.width = '60px';
    prefixTd.appendChild(prefixIn);

    const activeTd = document.createElement('td');
    const activeIn = document.createElement('input');
    activeIn.type = 'checkbox'; activeIn.checked = s.isActive;
    activeTd.appendChild(activeIn);

    const btnTd = document.createElement('td');
    const saveBtn = document.createElement('button');
    saveBtn.className = 'btn'; saveBtn.textContent = 'حفظ';
    saveBtn.onclick = () => saveService(s.id, nameIn.value, prefixIn.value, activeIn.checked);
    btnTd.appendChild(saveBtn);

    tr.append(nameTd, prefixTd, activeTd, btnTd);
    tbody.appendChild(tr);
  }
}

function renderCounters(counters) {
  const tbody = document.querySelector('#counters-table tbody');
  tbody.innerHTML = '';
  for (const c of counters) {
    const tr = document.createElement('tr');

    const nameTd = document.createElement('td');
    const nameIn = document.createElement('input');
    nameIn.type = 'text'; nameIn.value = c.name;
    nameTd.appendChild(nameIn);

    // One checkbox per service; none checked = counter serves everything.
    const svcTd = document.createElement('td');
    for (const s of allServices) {
      const label = document.createElement('label');
      label.style.marginLeft = '12px';
      const cb = document.createElement('input');
      cb.type = 'checkbox';
      cb.value = s.id;
      cb.checked = c.serviceIds.includes(s.id);
      label.appendChild(cb);
      label.appendChild(document.createTextNode(' ' + s.name));
      svcTd.appendChild(label);
    }

    const activeTd = document.createElement('td');
    const activeIn = document.createElement('input');
    activeIn.type = 'checkbox'; activeIn.checked = c.isActive;
    activeTd.appendChild(activeIn);

    const btnTd = document.createElement('td');
    const saveBtn = document.createElement('button');
    saveBtn.className = 'btn'; saveBtn.textContent = 'حفظ';
    saveBtn.onclick = () => {
      const ids = Array.from(svcTd.querySelectorAll('input:checked')).map(i => Number(i.value));
      saveCounter(c.id, nameIn.value, activeIn.checked, ids);
    };
    btnTd.appendChild(saveBtn);

    tr.append(nameTd, svcTd, activeTd, btnTd);
    tbody.appendChild(tr);
  }
}

async function saveService(id, name, prefix, isActive) {
  await request('/api/admin/services/' + id, 'PUT', { name, prefix, isActive });
  loadAll();
}

async function saveCounter(id, name, isActive, serviceIds) {
  await request('/api/admin/counters/' + id, 'PUT', { name, isActive, serviceIds });
  loadAll();
}

el('btn-add-service').onclick = async () => {
  const name = el('new-service-name').value.trim();
  const prefix = el('new-service-prefix').value.trim() || 'A';
  if (!name) return;
  await request('/api/admin/services', 'POST', { name, prefix, isActive: true });
  el('new-service-name').value = '';
  loadAll();
};

el('btn-add-counter').onclick = async () => {
  const name = el('new-counter-name').value.trim();
  if (!name) return;
  await request('/api/admin/counters', 'POST', { name, isActive: true, serviceIds: [] });
  el('new-counter-name').value = '';
  loadAll();
};

async function request(url, method, body) {
  el('admin-error').textContent = '';
  const res = await fetch(url, {
    method,
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body)
  });
  if (!res.ok) el('admin-error').textContent = 'حصل خطأ أثناء الحفظ';
}

el('btn-report').onclick = loadReport;

async function loadReport() {
  const date = el('report-date').value;
  const url = '/api/reports/daily' + (date ? '?date=' + date : '');
  const data = await fetch(url).then(r => r.json());

  el('report-summary').textContent =
    'تقرير يوم ' + data.date + ' — إجمالي التذاكر: ' + data.totalIssued;

  const tbody = document.querySelector('#report-table tbody');
  tbody.innerHTML = '';
  for (const r of data.services) {
    const tr = document.createElement('tr');
    for (const v of [r.serviceName, r.issued, r.completed, r.noShow, r.stillWaiting,
                     r.avgWaitMinutes ?? '—', r.avgServiceMinutes ?? '—']) {
      const td = document.createElement('td');
      td.textContent = v;
      tr.appendChild(td);
    }
    tbody.appendChild(tr);
  }
}

el('report-date').value = new Date().toISOString().slice(0, 10);
loadAll();
loadReport();
