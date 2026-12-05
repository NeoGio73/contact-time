/* Contact Time: the page. It keeps the level (model.js): a click in the 3D room, or on one of the
 * page's own buttons, is passed to the model, the clock lets contact time pass, and at the door
 * the level is scored. The 3D room only reports clicks and hovers and draws what the page tells
 * it (ContactManager.RoomView). The camera view is kept in localStorage under 'contact-time:v1';
 * the level itself starts fresh on every load.
 *
 * Address options: ?intro=0 skips the opening look round the room, ?clock=0 starts with the clock
 * stopped (time then passes only with the Wait buttons and the timer), ?mock shows the page
 * without loading the 3D room.
 */
(function () {
  'use strict';
  var M = window.ContactModel;
  var params = new URLSearchParams(window.location.search);
  var STORE_KEY = 'contact-time:v1';
  var unity = null, configured = false;
  var state = { view: 'bench', level: 1 };
  var arrived = '';
  try {
    var saved = JSON.parse(window.localStorage.getItem(STORE_KEY) || 'null');
    if (saved && saved.view) state.view = saved.view;
  } catch (e) { /* not kept */ }

  var level = M.newLevel(state.level);      // the go in progress
  var result = null;                        // its score, once the door has been used
  var running = params.get('clock') !== '0';
  var lastTick = Date.now(), lastRoom = '';

  function $(id) { return document.getElementById(id); }
  function el(tag, text, className) { var e = document.createElement(tag); if (text != null) e.textContent = text; if (className) e.className = className; return e; }
  function save() { try { window.localStorage.setItem(STORE_KEY, JSON.stringify(state)); } catch (e) { /* not kept */ } }
  function calm() { return window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches; }
  function hint(text, kind) {
    var note = $('stage-note');
    note.textContent = text;
    if (kind) note.setAttribute('data-kind', kind); else note.removeAttribute('data-kind');
  }
  function figure(x) { return String(x).replace(/\B(?=(\d{3})+(?!\d))/g, ','); }

  function send(method, value) { if (unity) unity.SendMessage('Lab', method, value); }

  /** What the room should look like (ContactManager.RoomView): plain flags and numbers. */
  function roomView() { return M.roomView(level); }
  function showRoom(force) {
    var json = JSON.stringify(roomView());
    if (!force && json === lastRoom) return;
    lastRoom = json;
    if (configured) send('Show', json);
  }

  function configureRoom() {
    lastRoom = JSON.stringify(roomView());
    send('Configure', JSON.stringify({ calm: calm(), intro: params.get('intro') !== '0' && !introSeen(), view: state.view, room: roomView() }));
  }
  // the opening look round the room plays once per visit
  function introSeen() {
    try { var seen = window.sessionStorage.getItem(STORE_KEY + ':intro'); window.sessionStorage.setItem(STORE_KEY + ':intro', '1'); return !!seen; } catch (e) { return false; }
  }

  function showViews() {
    document.querySelectorAll('.view-button').forEach(function (b) { b.setAttribute('aria-pressed', b.getAttribute('data-view') === state.view ? 'true' : 'false'); });
  }

  // ---- The clock -----------------------------------------------------------------------------

  /** Lets the screen time since the last call pass on the level's clock. */
  function syncClock() {
    var now = Date.now(), seconds = (now - lastTick) / 1000;
    lastTick = now;
    if (!running || !level.started || level.over || document.hidden || seconds <= 0) return [];
    return M.advance(level, Math.min(seconds, 2) / M.NUMBERS.clock.value);      // a sleeping tab does not skip ahead
  }
  function dried(events) {
    events.forEach(function (e) { if (e.type === 'dried') hint(M.NAMES[e.site] + ' has dried.'); });
  }
  function tick() {
    var events = syncClock();
    if (events.length) { dried(events); render(); }
    else $('clock').textContent = M.clock(level.minutes);
  }
  function wait(minutes) {
    if (result) return;
    syncClock();
    level.started = true;
    var events = M.advance(level, minutes);
    hint('You let ' + minutes + ' min pass.');
    dried(events);
    render();
  }

  // ---- The level -----------------------------------------------------------------------------

  /** One click on something in the room, by its name there (model.js NAMES). */
  function click(item) {
    if (!M.NAMES[item]) return;
    if (result) { hint('The level is over. Start again to have another go.', 'blocked'); return; }
    var events = syncClock();
    var r = M.act(level, item);
    $('dilution-box').hidden = r.kind !== 'ask';
    hint(r.say, r.kind === 'blocked' ? 'blocked' : '');
    if (r.kind !== 'done' && r.kind !== 'over') dried(events);
    if (r.kind === 'over') finish();
    render();
  }
  function dilute(parts) {
    if (result) return;
    syncClock();
    var r = M.dilute(level, parts);
    $('dilution-box').hidden = true;
    hint(r.say, r.kind === 'blocked' ? 'blocked' : '');
    render();
  }

  /** The numbered procedure: a step done turns green, and the first one not yet done is marked as next. */
  function renderProcedure() {
    var list = $('procedure'), next = !level.over;
    list.textContent = '';
    M.steps(level).forEach(function (step) {
      var li = el('li', null, 'routine-step'), name = li.appendChild(el('span', step.name, 'routine-name'));
      if (step.done) { li.setAttribute('data-state', 'done'); name.appendChild(el('span', ' (done)', 'visually-hidden')); }
      else if (next) { li.setAttribute('data-state', 'next'); next = false; }
      li.appendChild(el('span', step.why, 'routine-why'));
      list.appendChild(li);
    });
  }

  function render() {
    var s = M.status(level);
    renderProcedure();
    $('clock').textContent = s.clock;
    $('held-note').textContent = 'In hand: ' + s.hand + '. Gloves: ' + s.gloves + '. Used towels waiting for a bin: ' + s.usedTowels + '.';
    var body = $('record-body');
    body.textContent = '';
    s.sites.forEach(function (site) {
      var row = el('tr');
      var head = row.appendChild(el('th', site.name));
      head.setAttribute('scope', 'row');
      head.appendChild(el('div', site.now, 'record-now'));
      var cell = row.appendChild(el('td'));
      if (!site.record.length) cell.textContent = 'Nothing yet.';
      site.record.forEach(function (line) { cell.appendChild(el('div', line)); });
      body.appendChild(row);
    });
    showRoom(false);
  }

  function finish() {
    result = M.score(level);
    $('result-title-text').textContent = result.passed ? 'Containment held' : (result.held ? 'Containment held, but the steel was damaged' : 'Containment did not hold');
    $('result-lede').textContent = (result.passed
      ? 'Both surfaces reached the pass mark, the waste went to heat treatment and you left with clean hands.'
      : 'Not every check passed. Read what happened below, then start again.')
      + ' Checks passed: ' + result.points + ' of ' + result.outOf + '. Time on the clock: ' + M.clock(result.minutes) + ' (min:s).';
    var body = $('result-sites');
    body.textContent = '';
    result.sites.forEach(function (site) {
      var row = el('tr');
      row.appendChild(el('th', site.name)).setAttribute('scope', 'row');
      row.appendChild(el('td', site.summary));
      row.appendChild(el('td', site.ok ? 'Passed' : 'Not passed'));
      body.appendChild(row);
    });
    var list = $('result-checks');
    list.textContent = '';
    result.checks.forEach(function (c) {
      var li = el('li');
      li.setAttribute('data-ok', c.state === 'pass' ? 'yes' : (c.state === 'fail' ? 'no' : 'note'));
      li.appendChild(el('b', c.name));
      li.appendChild(document.createTextNode(' (' + c.gloss + '). ' + c.text));
      list.appendChild(li);
    });
    result.practice.forEach(function (p) {
      var li = el('li');
      li.setAttribute('data-ok', p.ok ? 'yes' : 'no');
      li.appendChild(el('b', p.name));
      li.appendChild(document.createTextNode('. ' + p.text));
      list.appendChild(li);
    });
    $('part-result').hidden = false;
    $('part-result').scrollIntoView({ behavior: calm() ? 'auto' : 'smooth', block: 'start' });
  }

  function restart() {
    level = M.newLevel(state.level);
    result = null;
    lastTick = Date.now();
    $('part-result').hidden = true;
    $('dilution-box').hidden = true;
    hint('A fresh room: the practical has just ended.');
    render();
  }

  // ---- The page's own parts ------------------------------------------------------------------

  // the bleach dilutions, as buttons
  M.DILUTIONS.forEach(function (parts) {
    var b = el('button', (parts === 1 ? 'Undiluted' : '1 part in ' + figure(parts)) + ': about ' + figure(Math.round(M.ppm(parts))) + ' ppm', 'quiet-button');
    b.type = 'button';
    b.addEventListener('click', function () { dilute(parts); });
    $('dilution-buttons').appendChild(b);
  });

  // everything in the room by name, for the keyboard and for a page without the 3D room
  [['The sink', ['gloves', 'soap', 'tap', 'towels']],
   ['The shelf', ['detergent', 'ethanol70', 'ethanol95', 'bleach', 'cylinder', 'quat', 'peroxide', 'water']],
   ['The bench', ['worktop', 'tray', 'timer']],
   ['The waste', ['heatbin', 'trash']],
   ['The door', ['door']]].forEach(function (group) {
    var line = el('div', null, 'name-line');
    line.appendChild(el('span', group[0], 'name-group'));
    var buttons = line.appendChild(el('div', null, 'name-buttons'));      // its own box, so a second row starts under the first button
    group[1].forEach(function (item) {
      var b = el('button', M.NAMES[item], 'quiet-button');
      b.type = 'button';
      b.addEventListener('click', function () { click(item); });
      buttons.appendChild(b);
    });
    $('by-name').appendChild(line);
  });

  // the numbers behind the level, for review
  Object.keys(M.NUMBERS).forEach(function (key) {
    var x = M.NUMBERS[key], row = el('tr');
    row.appendChild(el('td', figure(x.value) + ' ' + x.unit));
    row.appendChild(el('td', x.source));
    row.appendChild(el('td', x.note));
    $('numbers-body').appendChild(row);
  });

  $('wait-1').addEventListener('click', function () { wait(1); });
  $('wait-5').addEventListener('click', function () { wait(5); });
  function showClockToggle() {
    $('clock-toggle').setAttribute('aria-pressed', running ? 'false' : 'true');
    $('clock-toggle').textContent = running ? 'Stop the clock' : 'Run the clock';
    $('clock-status').textContent = running ? '1 min passes in ' + M.NUMBERS.clock.value + ' s' : 'stopped: use the Wait buttons';
  }
  $('clock-toggle').addEventListener('click', function () { syncClock(); running = !running; showClockToggle(); });
  $('again').addEventListener('click', restart);
  $('again-top').addEventListener('click', restart);

  function onUnityEvent(json) {
    var e;
    try { e = JSON.parse(json); } catch (err) { return; }
    switch (e.type) {
      case 'ready': configureRoom(); break;
      case 'configured': configured = true; $('stage-cover').hidden = true; break;
      case 'view': state.view = e.view; save(); showViews(); break;
      case 'arrived': arrived = e.view; break;     // the camera has stopped at this view (tests wait for it)
      case 'click': click(e.item); break;
      case 'hover': $('stage-name').textContent = e.item && M.NAMES[e.item] ? M.NAMES[e.item] : ''; break;
    }
  }

  document.querySelectorAll('.view-button').forEach(function (b) {
    b.addEventListener('click', function () {
      state.view = b.getAttribute('data-view'); save(); showViews();
      send('SetView', state.view);
    });
  });
  if (window.matchMedia) {
    var mq = window.matchMedia('(prefers-reduced-motion: reduce)');
    if (mq.addEventListener) mq.addEventListener('change', function () { send('SetCalm', calm() ? '1' : '0'); });
  }
  showViews();
  showClockToggle();
  render();
  window.setInterval(tick, 100);

  window.ContactTime = {
    onUnityEvent: onUnityEvent,
    isMock: params.has('mock'),
    attachUnity: function (instance) { unity = instance; },
    unityProgress: function (p) { $('progress-fill').style.width = Math.round(p * 100) + '%'; },
    unityBanner: function (message, type) { if (type === 'error') hint(message, 'blocked'); },
    unityFailed: function (error) { $('stage-status').textContent = 'The room did not load (' + error + ').'; },
    state: function () { return state; },
    show: function () { showRoom(true); },
    call: function (method, value) { if (configured) send(method, value); },
    hint: hint,
    configured: function () { return configured; },
    arrived: function () { return arrived; },
    // the level, for tests and for the page's own buttons
    click: click, dilute: dilute, wait: wait, restart: restart,
    level: function () { return level; },
    result: function () { return result; },
    roomView: roomView
  };
  if (window.ContactTime.isMock) $('stage-status').textContent = 'The 3D room is not loaded on this page. The buttons under "Use the room by name" work without it.';
})();
