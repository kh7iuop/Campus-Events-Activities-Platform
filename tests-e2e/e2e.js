// Browser end-to-end checks (Puppeteer + Chrome) for the plain HTML/CSS/JS frontend. Usage: node e2e.js [baseUrl] [screenshotDir]
// Needs the app running on a fresh database with sample data. See ../docs/TESTING.md.
const puppeteer = require('puppeteer-core');
const BASE = process.argv[2] || 'http://localhost:5199';
const SHOTS = process.argv[3] || null;
const CHROME = process.env.CHROME_PATH || '/usr/bin/google-chrome';
const results = []; const consoleErrors = [];
const sleep = ms => new Promise(r => setTimeout(r, ms));
async function check(name, fn) { try { results.push((await fn() ? 'PASS ' : 'FAIL ') + name); } catch (e) { results.push('FAIL ' + name + ' :: ' + e.message.split('\n')[0]); } }
(async () => {
  const browser = await puppeteer.launch({ executablePath: CHROME, args: ['--no-sandbox'] });
  const newPage = async () => { const p = await browser.newPage(); await p.setViewport({ width: 1366, height: 850 }); p.on('console', m => { if (m.type() === 'error' && !/Failed to load resource/.test(m.text())) consoleErrors.push(m.text()); }); return p; };
  const go = async (p, url, wait = '#content, #featured, #list, #form') => { await p.goto(BASE + url, { waitUntil: 'networkidle0' }); await sleep(300); };
  const shot = async (p, name, full = false) => { if (SHOTS) await p.screenshot({ path: SHOTS + '/' + name + '.png', fullPage: full }); };
  const text = p => p.evaluate(() => document.body.innerText);
  const login = async (p, email, pw) => { await go(p, '/login.html'); await p.type('#email', email); await p.type('#password', pw); await Promise.all([p.waitForNavigation({ waitUntil: 'networkidle0' }), p.click('#form button')]); await sleep(300); };
  const anon = await newPage();

  await go(anon, '/'); await shot(anon, '01-home');
  await check('home is plain static HTML5 (no framework, scripts are /js/app.js only)', async () => anon.evaluate(() => [...document.scripts].map(s => s.getAttribute('src')).join() === '/js/app.js' && document.doctype.name === 'html'));
  await check('home lists upcoming events from the API', async () => (await anon.$$('#featured .card')).length >= 3);
  await check('every image loaded', async () => anon.evaluate(async () => { const i = [...document.images]; return i.length === 0 || i.every(x => x.complete); }));
  await go(anon, '/events.html?pageSize=6'); await shot(anon, '02-events');
  await check('events page shows cards + pager', async () => (await anon.$$('#list .card')).length >= 3 && (await anon.$$('#pager a')).length >= 2);
  await check('search with no match shows empty state', async () => { await go(anon, '/events.html?search=zzzzqq'); return /No events match/.test(await text(anon)); });
  await check('category filter works', async () => { await go(anon, '/events.html?categoryId=1'); return (await anon.$$('#list .card')).length >= 1 && (await anon.$$eval('.cat', e => e.every(x => x.textContent.trim() === 'Workshop'))); });
  await check('available-only hides full event', async () => { await go(anon, '/events.html?availableOnly=true'); return !/SQL Server Performance Tuning/.test(await text(anon)); });
  await go(anon, '/event.html?id=1'); await shot(anon, '03-event-details');
  await check('anonymous sees "Log in to register"', async () => /Log in to register/.test(await text(anon)));
  await check('draft event is hidden from anonymous', async () => { await go(anon, '/event.html?id=9'); return /Event not found/.test(await text(anon)); });
  await check('protected page sends anonymous user to login', async () => { await go(anon, '/my-registrations.html'); return anon.url().includes('/login.html'); });
  await check('API: protected endpoint returns 401 JSON status', async () => (await anon.evaluate(() => fetch('/api/manage/events').then(r => r.status))) === 401);
  await go(anon, '/register.html'); await shot(anon, '04-signup');
  await check('sign-up shows server-side field errors', async () => { await anon.evaluate(() => { document.querySelector('#form').noValidate = true; }); await anon.type('#fullName', 'E2E Student'); await anon.type('#email', 'bad'); await anon.type('#password', 'abc'); await anon.type('#confirm', 'abc'); await anon.click('#form button'); await sleep(700); return /valid email/.test(await text(anon)) && /8\+ characters/.test(await text(anon)); });
  await check('sign-up creates account and signs in', async () => { await anon.$eval('#email', e => e.value = ''); await anon.type('#email', 'e2e.student@campus.test'); await anon.$eval('#password', e => e.value = ''); await anon.$eval('#confirm', e => e.value = ''); await anon.type('#password', 'Student123'); await anon.type('#confirm', 'Student123'); await Promise.all([anon.waitForNavigation({ waitUntil: 'networkidle0' }), anon.click('#form button')]); await sleep(300); return /E2E Student \(Student\)/.test(await text(anon)); });
  await check('student registers for an event (seat count drops)', async () => { await go(anon, '/event.html?id=1'); const before = +(await anon.$eval('#seats', e => e.textContent)); await anon.click('#act'); await sleep(900); const after = +(await anon.$eval('#seats', e => e.textContent)); await shot(anon, '05-registered'); return after === before - 1 && /You are registered/.test(await text(anon)); });
  await check('student cannot register twice (API 409)', async () => (await anon.evaluate(() => fetch('/api/events/1/registration', { method: 'POST' }).then(r => r.status))) === 409);
  await check('my registrations lists it', async () => { await go(anon, '/my-registrations.html'); await shot(anon, '06-my-registrations'); return /Registered/.test(await text(anon)); });
  await check('student cancels registration (confirm dialog)', async () => { anon.once('dialog', d => d.accept()); await anon.click('button[data-id]'); await sleep(900); return /Cancelled/.test(await text(anon)); });
  await check('full event blocks registration', async () => { await go(anon, '/event.html?id=7'); return /Event is full/.test(await text(anon)); });
  await check('student blocked from organizer + admin pages (denied)', async () => { await go(anon, '/organizer.html'); const a = /Access denied/.test(await text(anon)); await go(anon, '/admin.html'); return a && /Access denied/.test(await text(anon)); });
  await check('student API on manage endpoint is 403', async () => (await anon.evaluate(() => fetch('/api/manage/events').then(r => r.status))) === 403);

  const org = await newPage();
  await check('wrong password shows a message', async () => { await go(org, '/login.html'); await org.type('#email', 'nour@campus.test'); await org.type('#password', 'wrong'); await org.click('#form button'); await sleep(700); return /Invalid email or password/.test(await text(org)); });
  await check('organizer logs in', async () => { await org.$eval('#password', e => e.value = ''); await org.type('#password', 'Organizer123'); await Promise.all([org.waitForNavigation({ waitUntil: 'networkidle0' }), org.click('#form button')]); await sleep(300); return /Nour Hassan \(Organizer\)/.test(await text(org)); });
  await check('organizer creates an event (validation then success)', async () => {
    await go(org, '/event-form.html'); await shot(org, '07-event-form');
    await org.$eval('[name=capacity]', e => e.value = '0'); await org.evaluate(() => { document.querySelector('#form').noValidate = true; }); await org.type('[name=title]', 'E2E Workshop'); await org.type('[name=venue]', 'Hall 1'); await org.click('#form button'); await sleep(700);
    const err = /Description is required/.test(await text(org)) && /Capacity must be a positive/.test(await text(org));
    await org.type('[name=description]', 'Created by the end-to-end test.'); await org.$eval('[name=capacity]', e => e.value = '25'); await org.select('[name=categoryId]', '1');
    await Promise.all([org.waitForNavigation({ waitUntil: 'networkidle0' }), org.click('#form button')]); await sleep(500);
    return err && /E2E Workshop/.test(await text(org)) && org.url().includes('/organizer.html');
  });
  await shot(org, '08-organizer');
  await check('organizer publishes it', async () => { const btn = await org.evaluateHandle(() => [...document.querySelectorAll('tr')].find(r => r.innerText.includes('E2E Workshop')).querySelector('button[data-a=publish]')); await btn.click(); await sleep(900); return await org.evaluate(() => [...document.querySelectorAll('tr')].find(r => r.innerText.includes('E2E Workshop')).innerText.includes('Published')); });
  await check('attendee list page works', async () => { await go(org, '/registrations.html?id=1'); await shot(org, '09-attendees'); return /Attendees/.test(await text(org)); });
  await check("other organizer's event cannot be edited (403)", async () => (await org.evaluate(() => fetch('/api/manage/events/3/cancel', { method: 'POST' }).then(r => r.status))) === 403);

  const adm = await newPage();
  await login(adm, 'admin@campus.test', 'Admin12345');
  await check('admin dashboard shows counts', async () => { await go(adm, '/admin.html'); await shot(adm, '10-admin'); const t = await text(adm); return /Admin dashboard/.test(t) && /Most popular events/.test(t); });
  await check('admin adds a category', async () => { await adm.type('#catName', 'E2E Category'); await adm.click('#catForm button'); await sleep(900); return /E2E Category/.test(await text(adm)); });
  await check('admin users page lists users', async () => { await go(adm, '/admin-users.html'); await shot(adm, '11-admin-users'); return (await adm.$$('select[data-role]')).length >= 5; });
  await check('logout works', async () => { await adm.click('#logout'); await sleep(900); return /Log in/.test(await text(adm)); });
  await check('no console errors in any page', async () => consoleErrors.length === 0);
  await browser.close();
  console.log(results.join('\n')); console.log(`\n${results.filter(r => r.startsWith('PASS')).length} passed, ${results.filter(r => r.startsWith('FAIL')).length} failed`);
  if (consoleErrors.length) console.log('Console errors:', consoleErrors);
})();
