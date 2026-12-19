(() => {
    const notice=document.getElementById('canliUyari');
    let version=document.querySelector('meta[name="canli-kod"]')?.content;
    if(!notice || !version) return;
    const message=notice.querySelector('span'), button=notice.querySelector('button');
    const changed=new Set();
    let pending=false, active=null, timer, refreshTimer, retry=1000, expired=false;
    const editing=()=>changed.size>0 || !!document.querySelector('#paketTv[open],#rezTv[open],.modal.show,[contenteditable="true"]:focus');
    function track(e) {
        const el=e.target;
        if(el.closest('#rezTv'))return;
        if(!el.matches('input,textarea,select,[contenteditable="true"]'))return;
        if(el.closest('#isAra'))return;
        changed.add(el);
    }
    document.addEventListener('input',track,true);
    document.addEventListener('change',track,true);
    function show(text) {
        message.textContent=text;
        notice.hidden=false;
    }
    function refresh() {
        if(document.querySelector('meta[name="sayfa-yontemi"]')?.content==='GET')location.reload();
        else location.replace(location.href.split('#')[0]);
    }
    function apply() {
        if(!pending || document.hidden || expired)return;
        for(const el of changed) {
            if(el.isConnected===false || (el.id==='quickNoteInput'&&!el.value))changed.delete(el);
        }
        if(editing()){
            show('Kayıtlar değişti. Yazdıklarınız korunuyor. Yenilemeden önce işleminizi kontrol edin.');
            return;
        }
        if(document.getElementById('calendar') && window.takvim?.refetchEvents){
            window.takvim.refetchEvents();
            pending=false;
            notice.hidden=true;
            return;
        }
        if(document.getElementById('isAra')?.contains(document.activeElement)){
            document.getElementById('isAra').elements.filtre.dispatchEvent(new Event('change'));
            pending=false;
            return;
        }
        // Navigate with GET, never resubmit a previous POST.
        refresh();
    }
    document.addEventListener('hidden.bs.modal',e=>{
        for(const el of changed)if(e.target.contains(el))changed.delete(el);
        if(pending)setTimeout(apply,300);
    });
    button.onclick=()=>{
        if(editing()&&!confirm('Kaydedilmemiş değişiklikler kaybolabilir. Devam edilsin mi?'))return;
        if(expired)location.assign('/Account/Login');
        else refresh();
    };
    function schedule(ms) {
        clearTimeout(timer);
        if(!document.hidden&&!expired)timer=setTimeout(listen,ms);
    }
    async function listen() {
        if(document.hidden||expired||active)return;
        const controller=new AbortController();
        active=controller;
        const timeout=setTimeout(()=>controller.abort(),32000);
        let delay=250;
        try {
            const res=await fetch('/canli/kayit?kod='+encodeURIComponent(version),{
                cache:'no-store',signal:controller.signal,headers:{Accept:'application/json'}
            });
            if(res.redirected||res.status===401||res.status===403){
                expired=true;button.textContent='Giriş yap';show('Oturumunuz sona erdi.');return;
            }
            if(!res.ok)throw new Error();
            const next=(await res.json()).kod;
            if(!next)throw new Error();
            retry=1000;
            if(!pending)notice.hidden=true;
            else if(next===version && editing())show('Kayıtlar değişti. Düzenlediğiniz bilgileri kontrol edin.');
            if(next!==version){
                version=next;
                pending=true;
                clearTimeout(refreshTimer);
                refreshTimer=setTimeout(apply,450);
            }
        } catch {
            if(!document.hidden){
                show('Bağlantı kesildi. Güncellemeler için yeniden bağlanılıyor.');
                delay=retry;retry=Math.min(retry*2,15000);
            }
        } finally {
            clearTimeout(timeout);
            active=null;
            schedule(delay);
        }
    }
    document.addEventListener('visibilitychange',()=>{
        if(document.hidden){clearTimeout(timer);active?.abort();}
        else {apply();schedule(0);}
    });
    window.addEventListener('pagehide',()=>{clearTimeout(timer);active?.abort();});
    window.addEventListener('pageshow',()=>schedule(0));
    window.addEventListener('online',()=>schedule(0));
    schedule(0);
})();
