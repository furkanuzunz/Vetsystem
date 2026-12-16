// Gerçek dosyayı küçük bir DOM taklidiyle çalıştırır; tarayıcı testi yerine geçmez.
const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const source = fs.readFileSync(path.resolve(__dirname, '../../../wwwroot/js/randevu-api.js'), 'utf8');

function setup(fetchImpl = async () => response(['09:00:00', '10:00:00'])) {
    const selected = {evcilHayvanId: {value:'2'}, hizmetId:{value:'3'},
        veterinerId:{value:'4'}, randevuTarihi:{value:'2030-06-05'}};
    const posted = Object.fromEntries(['EvcilHayvanId','HizmetId','VeterinerId','RandevuTarihi']
        .map(name => [name, {value:''}]));
    const events = {}, attributes = {};
    const slots = {children:[], replaceChildren(...items) {this.children = items;},
        appendChild(item) {this.children.push(item);}};
    const save = {disabled:false}, status = {textContent:''};
    const form = {dataset:{musaitlikUrl:'/api/v1/randevular/uygun-saatler'},
        elements:{namedItem:name => selected[name]}, addEventListener:(name, action) => {events[name] = action;},
        setAttribute:(name, value) => {attributes[name] = value;},
        removeAttribute:name => {delete attributes[name];}};
    const booking = {hidden:false, elements:{namedItem:name => posted[name]},
        querySelector:selector => selector.includes('BaslangicSaati') ? slots : save};
    const calls = [], fetch = (...args) => {calls.push(args); return fetchImpl(...args);};
    const context = {window:{fetch, URLSearchParams, AbortController}, fetch, URLSearchParams,
        document:{getElementById:id => ({'randevu-secim-formu':form,
            'randevu-talep-formu':booking, 'randevu-api-durum':status})[id],
        createElement:tag => ({tagName:tag, value:'', textContent:''})}};
    vm.runInNewContext(source, context);
    let prevented = false;
    return {selected, posted, slots, save, status, attributes, booking, calls, events,
        submit:submitter => events.submit({submitter, preventDefault:() => {prevented=true;}}),
        prevented:() => prevented};
}
const response = (slots, status=200) => ({ok:status===200, status,
    json:async () => ({baslangicSaatleri:slots})});
function deferred() {let resolve; const promise = new Promise(r => {resolve=r;}); return {promise, resolve};}

test('Loads the real API through a same-origin GET, then enables the protected MVC form', async () => {
    const pending = deferred(), page = setup(() => pending.promise);
    const work = page.submit();
    assert.equal(page.status.textContent, 'Uygun saatler getiriliyor…');
    assert.equal(page.attributes['aria-busy'], 'true');
    assert.equal(page.booking.hidden, true); assert.equal(page.save.disabled, true);
    const [url, options] = page.calls[0];
    const parsed = new URL(url, 'https://localhost');
    assert.equal(parsed.pathname, '/api/v1/randevular/uygun-saatler');
    assert.equal(parsed.searchParams.get('tarih'), '2030-06-05');
    assert.equal(parsed.searchParams.get('evcilHayvanId'), '2');
    assert.equal(options.method, 'GET'); assert.equal(options.credentials, 'same-origin');
    assert.equal(options.cache, 'no-store'); assert.equal(options.redirect, 'error');
    assert.equal(options.body, undefined);
    pending.resolve(response(['09:00:00', '10:00:00'])); await work;
    assert.equal(page.booking.hidden, false); assert.equal(page.save.disabled, false);
    assert.equal(page.posted.EvcilHayvanId.value, '2');
    assert.equal(page.posted.RandevuTarihi.value, '2030-06-05');
    assert.deepEqual(page.slots.children.map(x => x.value), ['', '09:00', '10:00']);
    assert.equal(page.attributes['aria-busy'], undefined);
});

test('An empty schedule keeps writing disabled and announces the reason', async () => {
    const page = setup(async () => response([])); await page.submit();
    assert.equal(page.booking.hidden, true); assert.equal(page.save.disabled, true);
    assert.match(page.status.textContent, /uygun boş saat bulunamadı/);
});

for (const [status, message] of [[400,/Seçimleri ve tarihi/], [401,/Yeniden giriş/],
    [403,/yetkiniz yok/], [404,/bulunamadı veya erişiminiz/], [500,/Biraz sonra/]]) {
    test(`HTTP ${status} is announced without enabling a booking or rendering server HTML`, async () => {
        const page = setup(async () => response(['<script>fixture</script>'], status));
        await page.submit(); assert.match(page.status.textContent, message);
        assert.equal(page.booking.hidden, true); assert.equal(page.save.disabled, true);
        assert.equal(page.slots.children.length, 0);
    });
}

test('An untrusted slot value is rejected before it can become an HTML option', async () => {
    const page = setup(async () => response(['<img src=x onerror=fixture>']));
    await page.submit(); assert.match(page.status.textContent, /yanıtı doğrulanamadı/);
    assert.equal(page.slots.children.length, 0); assert.equal(page.save.disabled, true);
});

test('Network and malformed JSON errors use safe local text', async () => {
    for (const fetch of [async () => {throw new Error('<secret-fixture>');},
        async () => ({ok:true, json:async () => {throw new Error('<parser-fixture>');}})]) {
        const page = setup(fetch); await page.submit();
        assert.match(page.status.textContent, /Bağlantı kurulamadı/);
        assert.doesNotMatch(page.status.textContent, /fixture/);
        assert.equal(page.save.disabled, true);
    }
});

test('An old response cannot overwrite a newer selection, even if abort is ignored', async () => {
    const pending = deferred(), page = setup(() => pending.promise);
    const work = page.submit(); page.selected.veterinerId.value = '8'; page.events.change();
    assert.equal(page.calls[0][1].signal.aborted, true);
    pending.resolve(response(['09:00:00'])); await work;
    assert.equal(page.booking.hidden, true); assert.equal(page.slots.children.length, 0);
    assert.match(page.status.textContent, /Seçimler değişti/);
});

test('Incomplete steps and the explicit Razor refresh preserve native GET submission', async () => {
    const incomplete = setup(); incomplete.selected.hizmetId.value = '';
    await incomplete.submit(); assert.equal(incomplete.prevented(), false);
    assert.equal(incomplete.calls.length, 0);
    const fallback = setup(); await fallback.submit({dataset:{normalSubmit:'true'}});
    assert.equal(fallback.prevented(), false); assert.equal(fallback.calls.length, 0);
});
