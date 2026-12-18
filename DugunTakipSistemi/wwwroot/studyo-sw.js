// No customer data is stored on the device by this worker.
self.addEventListener('fetch', event => {
    if (event.request.mode !== 'navigate' || event.request.method !== 'GET') return;
    event.respondWith(fetch(event.request).catch(() => new Response(
        '<!doctype html><html lang="tr"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Bağlantı yok</title><main style="font:18px system-ui;padding:32px;color:#103441"><h2>Sunucuya ulaşılamıyor</h2><p>İnternet bağlantınızı kontrol edin. Son işlemden emin değilseniz tekrar kaydetmeden önce kayıtları kontrol edin.</p><a href="/">Tekrar bağlan</a></main></html>',
        {status:503,headers:{'Content-Type':'text/html; charset=utf-8','Cache-Control':'no-store'}})));
});
