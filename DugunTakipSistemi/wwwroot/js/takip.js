(() => {
    const form = document.getElementById('isAra');
    const result = document.getElementById('isSonuc');
    let timer, request;
    function update() {
        clearTimeout(timer);
        request?.abort();
        timer = setTimeout(async () => {
            request = new AbortController();
            const url = new URL(form.action);
            url.search = new URLSearchParams(new FormData(form));
            try {
                const response = await fetch(url, {signal: request.signal});
                if (!response.ok || response.redirected) throw new Error();
                const doc = new DOMParser().parseFromString(await response.text(), 'text/html');
                const next = doc.getElementById('isSonuc');
                if (!next) throw new Error();
                result.replaceChildren(...next.childNodes);
                history.replaceState(null, '', url);
            } catch (error) {
                if (error.name !== 'AbortError') result.textContent = 'Liste güncellenemedi. Göster ile tekrar deneyin.';
            }
        }, 280);
    }
    form.elements.ara.addEventListener('input', () => {
        form.elements.filtre.value = 'hepsi';
        update();
    });
    form.elements.filtre.addEventListener('change', update);
})();
