// Kiosk page: big service buttons, one tap issues a ticket and prints it.

async function loadServices() {
  const res = await fetch('/api/services');
  const services = await res.json();
  const grid = document.getElementById('services');
  grid.innerHTML = '';
  for (const s of services) {
    const btn = document.createElement('button');
    btn.className = 'service-btn';
    btn.textContent = s.name;
    btn.onclick = () => issueTicket(s.id);
    grid.appendChild(btn);
  }
}

async function issueTicket(serviceId) {
  try {
    const res = await fetch('/api/tickets', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ serviceId })
    });
    if (!res.ok) return;
    const t = await res.json();

    document.getElementById('ticket-service').textContent = t.serviceName;
    document.getElementById('ticket-code').textContent = t.code;
    document.getElementById('ticket-time').textContent =
      new Date(t.createdAt).toLocaleString('ar-EG');

    const modal = document.getElementById('ticket-modal');
    modal.classList.remove('hidden');

    // Auto-print to the default (thermal) printer, then reset for the next customer.
    setTimeout(() => window.print(), 400);
    setTimeout(() => modal.classList.add('hidden'), 6000);
  } catch (e) {
    console.error(e);
  }
}

loadServices();
