// Display page: polls the current state every 2 seconds. When a new ticket
// is called, the big panel flashes and a beep sounds.

let lastCallKey = null;

async function refresh() {
  try {
    const res = await fetch('/api/display/state');
    const state = await res.json();

    document.getElementById('waiting-total').textContent =
      'المنتظرون: ' + state.waitingTotal;

    const row = document.getElementById('counters');
    row.innerHTML = '';
    for (const c of state.counters) {
      const card = document.createElement('div');
      card.className = 'counter-card';
      card.innerHTML =
        '<div class="cc-name"></div>' +
        '<div class="cc-code"></div>' +
        '<div class="cc-service"></div>';
      card.querySelector('.cc-name').textContent = c.counterName;
      card.querySelector('.cc-code').textContent = c.ticketCode || '—';
      card.querySelector('.cc-service').textContent = c.serviceName || '';
      row.appendChild(card);
    }

    if (state.latestCall) {
      document.getElementById('now-code').textContent = state.latestCall.ticketCode;
      document.getElementById('now-counter').textContent = state.latestCall.counterName;

      const key = state.latestCall.ticketCode + '|' + state.latestCall.calledAt;
      if (lastCallKey !== null && key !== lastCallKey) {
        const panel = document.getElementById('now-serving');
        panel.classList.remove('flash');
        void panel.offsetWidth; // restart animation
        panel.classList.add('flash');
        beep();
      }
      lastCallKey = key;
    }
  } catch (e) {
    console.error(e);
  }
}

function beep() {
  try {
    const ctx = new (window.AudioContext || window.webkitAudioContext)();
    const osc = ctx.createOscillator();
    const gain = ctx.createGain();
    osc.connect(gain);
    gain.connect(ctx.destination);
    osc.frequency.value = 880;
    gain.gain.setValueAtTime(0.3, ctx.currentTime);
    gain.gain.exponentialRampToValueAtTime(0.001, ctx.currentTime + 0.8);
    osc.start();
    osc.stop(ctx.currentTime + 0.8);
  } catch (e) { /* sound is best-effort */ }
}

refresh();
setInterval(refresh, 2000);
