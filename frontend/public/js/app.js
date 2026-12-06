// Plain JavaScript (no framework).
//
// Every page is a complete HTML document: the header and nav, the tables with their
// header rows, the forms with all their fields, the filters, the buttons and the
// loading / empty / error slots are all written in the .html file. This file only
// asks the API for data, fills the elements that already exist on the page, and
// wires up clicks and form submits. The page is picked by <body data-page="...">,
// and each page has exactly one function inside the `pages` object.

var me = { signedIn: false };

/* ------------------------------------------------------------------ */
/* Small helpers                                                       */
/* ------------------------------------------------------------------ */
function $(s, r) { return (r || document).querySelector(s); }
function $$(s, r) { return Array.prototype.slice.call((r || document).querySelectorAll(s)); }
function byId(id) { return document.getElementById(id); }
function esc(s) { return String(s == null ? '' : s).replace(/[&<>"']/g, function (c) { return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]; }); }
function fmtDate(d) { return new Date(d).toLocaleString('en-GB', { weekday: 'short', day: 'numeric', month: 'short', year: 'numeric', hour: '2-digit', minute: '2-digit' }); }
function qs(name) { return new URLSearchParams(location.search).get(name); }

/* ------------------------------------------------------------------ */
/* Talking to the backend                                              */
/* ------------------------------------------------------------------ */
async function api(method, url, body) {
  var opt = { method: method, headers: {}, credentials: 'same-origin' };
  if (body !== undefined) { opt.headers['Content-Type'] = 'application/json'; opt.body = JSON.stringify(body); }
  var res = await fetch(url, opt), data = null;
  try { data = await res.json(); } catch (e) {}
  return { ok: res.ok, status: res.status, data: data };
}
function errText(r) { return (r.data && r.data.error) || 'Something went wrong. Try again.'; }

// Toast: a small message at the bottom right that removes itself after 4 seconds.
function toast(msg, isError) {
  var box = byId('toast');
  if (!box) { box = document.createElement('div'); box.id = 'toast'; document.body.appendChild(box); }
  var t = document.createElement('div'); t.textContent = msg; if (isError) t.className = 'error'; box.appendChild(t);
  setTimeout(function () { t.remove(); }, 4000);
}

// Puts the server's per-field messages under the matching inputs (data-err="Name")
// and the general message in the form's .alert box.
function showFieldErrors(form, r) {
  $$('.err', form).forEach(function (e) { e.textContent = ''; });
  var fe = (r.data && r.data.fieldErrors) || {};
  Object.keys(fe).forEach(function (k) { var e = form.querySelector('[data-err="' + k + '"]'); if (e) e.textContent = fe[k]; });
  var top = form.querySelector('.alert'); if (top) { top.textContent = errText(r); top.hidden = false; }
}

/* ------------------------------------------------------------------ */
/* Page state helpers                                                  */
/* ------------------------------------------------------------------ */

// Each data page has a "Loading..." line (#pageLoading) and the block that holds the
// real content (#pageBody or a table). This switches between the two.
function showLoading(on) {
  var l = byId('pageLoading'), b = byId('pageBody');
  if (l) l.hidden = !on;
  if (b) b.hidden = on;
}

// The seat bar in a card is drawn by CSS; the width comes from the data, so it is
// set here once the card is in the page.
function fillBars(root) {
  $$('.bar i[data-pct]', root).forEach(function (el) { el.style.width = el.dataset.pct + '%'; });
}

// Redirects to the login page when signed out, and shows "Access denied" when the
// signed-in user does not have one of the allowed roles.
function needRole(roles) {
  if (!me.signedIn) { location.href = '/login.html?next=' + encodeURIComponent(location.pathname + location.search); return false; }
  if (roles && roles.indexOf(me.role) < 0) {
    byId('content').innerHTML = '<div class="empty"><h2>Access denied</h2><p>Your account (' + me.role + ') cannot open this page.</p></div>';
    return false;
  }
  return true;
}

/* ------------------------------------------------------------------ */
/* Shared UI pieces                                                    */
/* ------------------------------------------------------------------ */

// The nav already holds Home and Events in the HTML. Only the links that depend on
// who is signed in are added here, inside #navAuth.
function renderNav() {
  var p = location.pathname.split('/').pop() || 'index.html';
  var links = [];
  if (me.signedIn && me.role === 'Student') links.push(['my-registrations.html', 'My registrations']);
  if (me.signedIn && (me.role === 'Organizer' || me.role === 'Admin')) links.push(['organizer.html', 'Manage events']);
  if (me.signedIn && me.role === 'Admin') links.push(['admin.html', 'Dashboard'], ['admin-users.html', 'Users']);

  var h = links.map(function (l) { return '<a href="/' + l[0] + '"' + (p === l[0] ? ' class="active"' : '') + '>' + l[1] + '</a>'; }).join('');
  if (me.signedIn) h += '<span class="muted nav-user">' + esc(me.name) + ' (' + me.role + ')</span><button class="link" id="logout">Log out</button>';
  else h += '<a href="/login.html">Log in</a><a class="btn small nav-signup" href="/register.html">Sign up</a>';
  byId('navAuth').innerHTML = h;

  // active link for the two links that are written in the HTML
  $$('#nav a.nav-main').forEach(function (a) {
    a.classList.toggle('active', a.getAttribute('href').replace(/^\//, '') === p);
  });

  var lo = byId('logout');
  if (lo) lo.onclick = async function () { await api('POST', '/api/auth/logout'); location.href = '/'; };
}

// One event card. The markup is fixed; only the values change.
function eventCard(e) {
  var ended = new Date(e.endDate) < new Date();
  var full = e.remainingSeats === 0;
  var pct = e.capacity ? Math.round(100 * e.activeRegistrations / e.capacity) : 0;
  var badge = ended ? '<span class="badge">Ended</span>' : full ? '<span class="badge red">Full</span>' : '<span class="badge green">' + e.remainingSeats + ' seats left</span>';
  return '<a class="card" href="/event.html?id=' + e.id + '">' +
    '<div class="cover"><img src="' + esc(e.coverImage) + '" alt=""><span class="cat">' + esc(e.category) + '</span></div>' +
    '<div class="body"><h3>' + esc(e.title) + '</h3>' +
    '<div class="muted">' + fmtDate(e.startDate) + '</div>' +
    '<div class="muted">' + esc(e.venue) + '</div>' +
    '<div class="bar"><i data-pct="' + pct + '"></i></div>' + badge + '</div></a>';
}
function statusBadge(s) { return '<span class="badge ' + (s === 'Published' || s === 'Registered' ? 'green' : s === 'Cancelled' ? 'red' : 'amber') + '">' + s + '</span>'; }

/* ------------------------------------------------------------------ */
/* One function per page (the name matches <body data-page="...">)     */
/* ------------------------------------------------------------------ */
var pages = {

  // index.html - six upcoming events + the category shortcuts
  home: async function () {
    var r = await api('GET', '/api/events?availableOnly=true&pageSize=6');
    var featured = byId('featured');
    featured.innerHTML = r.ok && r.data.items.length ? r.data.items.map(eventCard).join('') : '<div class="empty">No upcoming events yet.</div>';
    fillBars(featured);

    var c = await api('GET', '/api/categories');
    if (c.ok) byId('cats').innerHTML = c.data.map(function (x) { return '<a class="badge" href="/events.html?categoryId=' + x.id + '">' + esc(x.name) + '</a>'; }).join('');
  },

  // events.html - the filter form is in the HTML; this fills the category list,
  // reads the filters back from the URL, and draws the cards and the pager.
  events: async function () {
    var c = await api('GET', '/api/categories');
    byId('categoryId').innerHTML = '<option value="">All categories</option>' + c.data.map(function (x) { return '<option value="' + x.id + '">' + esc(x.name) + '</option>'; }).join('');

    var p = new URLSearchParams(location.search);
    ['search', 'categoryId', 'from', 'to'].forEach(function (k) { var v = p.get(k); if (v) byId(k).value = v; });
    byId('availableOnly').checked = p.get('availableOnly') === 'true';
    var page = parseInt(p.get('page') || '1', 10);

    var list = byId('list');
    list.innerHTML = '<div class="loading">Loading events...</div>';
    var r = await api('GET', '/api/events?' + p.toString());
    if (!r.ok) { list.innerHTML = '<div class="alert error">' + esc(errText(r)) + '</div>'; byId('pager').innerHTML = ''; return; }
    list.innerHTML = r.data.items.length ? '<div class="grid">' + r.data.items.map(eventCard).join('') + '</div>' : '<div class="empty">No events match your filters.</div>';
    fillBars(list);

    var pg = '';
    for (var i = 1; i <= r.data.totalPages; i++) { p.set('page', i); pg += '<a class="btn small ' + (i === page ? '' : 'secondary') + '" href="?' + p.toString() + '">' + i + '</a>'; }
    byId('pager').innerHTML = pg;
  },

  // event.html - the details block is in the HTML; this fills the values and picks
  // which of the action slots (log in / register / cancel / full / ended / closed)
  // applies to the signed-in visitor.
  event: async function () {
    var id = qs('id');
    showLoading(true);
    var r = await api('GET', '/api/events/' + id);
    if (!r.ok || !r.data || !r.data.ev) { showLoading(false); byId('evNotFound').hidden = false; return; }
    var e = r.data.ev, reg = r.data.myRegistration, ended = r.data.ended;

    byId('evCover').src = e.coverImage;
    byId('evCover').alt = e.title;
    byId('evTitle').textContent = e.title;
    byId('evBadges').innerHTML = statusBadge(e.status) + ' <span class="badge">' + esc(e.category) + '</span>';
    byId('evDesc').textContent = e.description;
    byId('evStart').textContent = fmtDate(e.startDate);
    byId('evEnd').textContent = fmtDate(e.endDate);
    byId('evVenue').textContent = e.venue;
    byId('seats').textContent = e.remainingSeats;
    byId('evCapacity').textContent = e.capacity;

    // Edit / Attendees links, only for the organizer who owns the event (or an admin)
    var manage = byId('evManage');
    manage.hidden = !r.data.canManage;
    if (r.data.canManage) {
      byId('evEdit').href = '/event-form.html?id=' + e.id;
      byId('evAttendees').href = '/registrations.html?id=' + e.id;
    }

    // Reset every action slot, then show the one that applies.
    var actLogin = byId('actLogin'), actNote = byId('actNote'), actBadge = byId('actBadge'), act = byId('act');
    [actLogin, actNote, actBadge, act].forEach(function (el) { el.hidden = true; });
    actNote.textContent = '';
    actBadge.innerHTML = '';
    act.onclick = null;

    if (!me.signedIn) {
      actLogin.href = '/login.html?next=' + encodeURIComponent(location.pathname + location.search);
      actLogin.hidden = false;
    } else if (me.role !== 'Student') {
      actNote.textContent = 'Only students can register.';
      actNote.hidden = false;
    } else if (reg && reg.status === 'Registered') {
      actBadge.innerHTML = '<span class="badge green">You are registered</span>';
      actBadge.hidden = false;
      act.textContent = 'Cancel registration';
      act.className = 'btn danger';
      act.dataset.m = 'DELETE';
      act.hidden = false;
    } else if (e.status !== 'Published') {
      actNote.textContent = 'Registration is closed (' + e.status + ').';
      actNote.hidden = false;
    } else if (ended) {
      actNote.textContent = 'This event has ended.';
      actNote.hidden = false;
    } else if (e.remainingSeats === 0) {
      actBadge.innerHTML = '<span class="badge red">Event is full</span>';
      actBadge.hidden = false;
    } else {
      act.textContent = 'Register';
      act.className = 'btn';
      act.dataset.m = 'POST';
      act.hidden = false;
    }

    if (!act.hidden) act.onclick = async function () {
      act.disabled = true;
      var res = await api(act.dataset.m, '/api/events/' + id + '/registration');
      if (res.ok) { toast(res.data.message); pages.event(); }
      else { toast(errText(res), true); act.disabled = false; }
    };

    showLoading(false);
    byId('evDetail').hidden = false;
  },

  // login.html
  login: function () {
    var f = byId('form');
    f.onsubmit = async function (ev) {
      ev.preventDefault();
      var btn = f.querySelector('button');
      btn.disabled = true;
      var r = await api('POST', '/api/auth/login', { email: f.email.value, password: f.password.value });
      if (r.ok) {
        // `next` is where the user wanted to go before the login redirect. Only a
        // path on this site is accepted (starts with "/" and not "//").
        var n = qs('next');
        location.href = n && n.charAt(0) === '/' && n.charAt(1) !== '/' ? n : '/';
      } else {
        showFieldErrors(f, r);
        btn.disabled = false;
      }
    };
  },

  // register.html
  register: function () {
    var f = byId('form');
    f.onsubmit = async function (ev) {
      ev.preventDefault();
      var alertBox = f.querySelector('.alert');
      alertBox.hidden = true;

      // The confirmation field is checked here, not on the server.
      if (f.password.value !== f.confirm.value) {
        alertBox.textContent = 'Passwords do not match.';
        alertBox.hidden = false;
        return;
      }

      var btn = f.querySelector('button');
      btn.disabled = true;
      var r = await api('POST', '/api/auth/register', { fullName: f.fullName.value, email: f.email.value, password: f.password.value, accountType: f.accountType.value });
      if (r.ok) location.href = '/events.html';
      else { showFieldErrors(f, r); btn.disabled = false; }
    };
  },

  // my-registrations.html - fills the table body, or shows the empty message
  myregs: async function () {
    if (!needRole(['Student'])) return;
    showLoading(true);
    var r = await api('GET', '/api/my-registrations');
    showLoading(false);
    if (!r.data || !r.data.length) { byId('regsEmpty').hidden = false; return; }

    byId('regsBody').innerHTML = r.data.map(function (x) {
      var can = x.status === 'Registered' && !x.ended && x.ev.status === 'Published';
      return '<tr><td><a href="/event.html?id=' + x.eventId + '">' + esc(x.ev.title) + '</a></td>' +
        '<td>' + fmtDate(x.ev.startDate) + '</td>' +
        '<td>' + statusBadge(x.status) + (x.ended ? ' <span class="badge">Ended</span>' : '') + '</td>' +
        '<td>' + (can ? '<button class="btn danger small" data-id="' + x.eventId + '">Cancel</button>' : '') + '</td></tr>';
    }).join('');
    byId('regsTable').hidden = false;

    $$('#regsBody button[data-id]').forEach(function (b) {
      b.onclick = async function () {
        if (!confirm('Cancel this registration?')) return;
        var res = await api('DELETE', '/api/events/' + b.dataset.id + '/registration');
        toast(res.ok ? res.data.message : errText(res), !res.ok);
        pages.myregs();
      };
    });
  },

  // organizer.html - fills the table body with the organizer's events and their
  // publish / cancel / edit / attendees buttons
  organizer: async function () {
    if (!needRole(['Organizer', 'Admin'])) return;
    showLoading(true);
    var r = await api('GET', '/api/manage/events');
    showLoading(false);
    if (!r.data || !r.data.length) { byId('orgEmpty').hidden = false; return; }

    byId('orgBody').innerHTML = r.data.map(function (e) {
      return '<tr><td><a href="/event.html?id=' + e.id + '">' + esc(e.title) + '</a></td>' +
        '<td>' + fmtDate(e.startDate) + '</td>' +
        '<td>' + e.activeRegistrations + ' / ' + e.capacity + '</td>' +
        '<td>' + statusBadge(e.status) + '</td>' +
        '<td class="row">' +
          (e.status !== 'Cancelled' ? '<a class="btn secondary small" href="/event-form.html?id=' + e.id + '">Edit</a>' : '') +
          (e.status === 'Draft' ? '<button class="btn small" data-a="publish" data-id="' + e.id + '">Publish</button>' : '') +
          (e.status !== 'Cancelled' ? '<button class="btn danger small" data-a="cancel" data-id="' + e.id + '">Cancel event</button>' : '') +
          '<a class="btn secondary small" href="/registrations.html?id=' + e.id + '">Attendees</a>' +
        '</td></tr>';
    }).join('');
    byId('orgTable').hidden = false;

    $$('#orgBody button[data-a]').forEach(function (b) {
      b.onclick = async function () {
        if (b.dataset.a === 'cancel' && !confirm('Cancel this event?')) return;
        var res = await api('POST', '/api/manage/events/' + b.dataset.id + '/' + b.dataset.a);
        toast(res.ok ? res.data.message : errText(res), !res.ok);
        pages.organizer();
      };
    });
  },

  // event-form.html - the same form is used to create and to edit.
  // With ?id= it loads the event into the fields; without it, it sets a date a week ahead.
  eventform: async function () {
    if (!needRole(['Organizer', 'Admin'])) return;
    var id = qs('id'), f = byId('form');

    var c = await api('GET', '/api/categories');
    f.categoryId.innerHTML = '<option value="">Choose...</option>' + c.data.map(function (x) { return '<option value="' + x.id + '">' + esc(x.name) + '</option>'; }).join('');

    // <input type="datetime-local"> wants a local "yyyy-mm-ddThh:mm" string
    function local(d) { var x = new Date(d); x.setMinutes(x.getMinutes() - x.getTimezoneOffset()); return x.toISOString().slice(0, 16); }

    if (id) {
      byId('pageTitle').textContent = 'Edit event';
      var r = await api('GET', '/api/events/' + id);
      if (!r.ok || !r.data.canManage) { byId('content').innerHTML = '<div class="empty"><h2>You cannot edit this event</h2></div>'; return; }
      var e = r.data.ev;
      f.elements.title.value = e.title;
      f.description.value = e.description;
      f.venue.value = e.venue;
      f.startDate.value = local(e.startDate);
      f.endDate.value = local(e.endDate);
      f.capacity.value = e.capacity;
      f.categoryId.value = e.categoryId;
    } else {
      var s = new Date();
      s.setDate(s.getDate() + 7);
      s.setHours(10, 0, 0, 0);
      f.startDate.value = local(s);
      s.setHours(12);
      f.endDate.value = local(s);
    }

    f.onsubmit = async function (ev) {
      ev.preventDefault();
      var btn = f.querySelector('button');
      btn.disabled = true;
      var body = {
        title: f.elements.title.value,
        description: f.description.value,
        venue: f.venue.value,
        startDate: f.startDate.value || null,
        endDate: f.endDate.value || null,
        capacity: parseInt(f.capacity.value || '0', 10),
        categoryId: parseInt(f.categoryId.value || '0', 10)
      };
      var res = id ? await api('PUT', '/api/manage/events/' + id, body) : await api('POST', '/api/manage/events', body);
      if (res.ok) location.href = '/organizer.html';
      else { showFieldErrors(f, res); btn.disabled = false; }
    };
  },

  // registrations.html - the attendee list of one event
  registrations: async function () {
    if (!needRole(['Organizer', 'Admin'])) return;
    showLoading(true);
    var id = qs('id');
    var e = await api('GET', '/api/events/' + id);
    var r = await api('GET', '/api/manage/events/' + id + '/registrations');
    showLoading(false);

    if (e.ok) byId('regEventTitle').textContent = e.data.ev.title;
    if (!r.ok) { byId('attErrorText').textContent = errText(r); byId('attError').hidden = false; return; }
    if (!r.data.length) { byId('attEmpty').hidden = false; return; }

    byId('attBody').innerHTML = r.data.map(function (x) {
      return '<tr><td>' + esc(x.student) + '</td><td>' + esc(x.email) + '</td><td>' + statusBadge(x.status) + '</td><td>' + fmtDate(x.registeredAt) + '</td></tr>';
    }).join('');
    byId('attTable').hidden = false;
  },

  // admin.html - the dashboard numbers, the two tables and the add-category form
  admin: async function () {
    if (!needRole(['Admin'])) return;
    showLoading(true);
    var r = await api('GET', '/api/admin/dashboard'), d = r.data;
    showLoading(false);

    byId('statUsers').textContent = d.totalUsers;
    byId('statStudents').textContent = d.students;
    byId('statOrganizers').textContent = d.organizers;
    byId('statEvents').textContent = d.totalEvents;
    byId('statPublished').textContent = d.publishedEvents;
    byId('statDrafts').textContent = d.draftEvents;
    byId('statCancelled').textContent = d.cancelledEvents;
    byId('statUpcoming').textContent = d.upcomingEvents;
    byId('statRegistrations').textContent = d.activeRegistrations;

    byId('topBody').innerHTML = d.topEvents.map(function (x) { return '<tr><td>' + esc(x.title) + '</td><td>' + x.count + '</td></tr>'; }).join('');
    byId('catBody').innerHTML = d.eventsByCategory.map(function (x) { return '<tr><td>' + esc(x.category) + '</td><td>' + x.count + '</td></tr>'; }).join('');

    byId('catForm').onsubmit = async function (ev) {
      ev.preventDefault();
      var res = await api('POST', '/api/admin/categories', { name: byId('catName').value });
      toast(res.ok ? res.data.message : errText(res), !res.ok);
      if (res.ok) pages.admin();
    };
  },

  // admin-users.html - the user table, the role dropdown and the activate/deactivate button
  adminusers: async function () {
    if (!needRole(['Admin'])) return;
    showLoading(true);
    var r = await api('GET', '/api/admin/users');
    showLoading(false);

    byId('usersBody').innerHTML = r.data.map(function (u) {
      var options = ['Student', 'Organizer', 'Admin'].map(function (x) { return '<option' + (x === u.role ? ' selected' : '') + '>' + x + '</option>'; }).join('');
      return '<tr><td>' + esc(u.fullName) + '</td>' +
        '<td>' + esc(u.email) + '</td>' +
        '<td><select data-role="' + u.id + '">' + options + '</select></td>' +
        '<td><button class="btn small ' + (u.isActive ? 'secondary' : 'danger') + '" data-active="' + u.id + '" data-now="' + u.isActive + '">' + (u.isActive ? 'Active (deactivate)' : 'Disabled (activate)') + '</button></td></tr>';
    }).join('');
    byId('usersTable').hidden = false;

    $$('#usersBody select[data-role]').forEach(function (s) {
      s.onchange = async function () {
        var res = await api('PUT', '/api/admin/users/' + s.dataset.role + '/role', { role: s.value });
        toast(res.ok ? res.data.message : errText(res), !res.ok);
        pages.adminusers();
      };
    });
    $$('#usersBody button[data-active]').forEach(function (b) {
      b.onclick = async function () {
        var res = await api('PUT', '/api/admin/users/' + b.dataset.active + '/active', { active: b.dataset.now !== 'true' });
        toast(res.ok ? res.data.message : errText(res), !res.ok);
        pages.adminusers();
      };
    });
  }
};

/* ------------------------------------------------------------------ */
/* Boot: who am I, draw the nav, run this page's function              */
/* ------------------------------------------------------------------ */
(async function () {
  var r = await api('GET', '/api/auth/me');
  if (r.ok && r.data) me = r.data;
  renderNav();
  var fn = pages[document.body.dataset.page];
  if (fn) fn();
})();
