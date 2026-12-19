(() => {
    const byId=id=>document.getElementById(id);
    const tv=byId('rezTv'), select=byId('yeniPaketSelect'), ekran=byId('rtPaket');
    const fiyat=new Intl.NumberFormat('tr-TR',{style:'currency',currency:'TRY'});
    let hafta, istek, timer, fullscreen=false;
    const tarih=(gun,ek=0)=>new Date(gun.getFullYear(),gun.getMonth(),gun.getDate()+ek);
    const pazartesi=gun=>tarih(gun,-((gun.getDay()+6)%7));
    const saat=gun=>gun.toLocaleTimeString('tr-TR',{hour:'2-digit',minute:'2-digit'});
    const gunAdi=gun=>gun.toLocaleDateString('tr-TR',{day:'numeric',month:'long'});
    function metin(tag,value){
        const el=document.createElement(tag);
        el.textContent=value;
        return el;
    }

    async function doldur(yeni=true){
        istek?.abort();
        const sorgu=new AbortController();
        istek=sorgu;
        const alan=byId('rtGunler'), durum=byId('rtDurum');
        if(yeni){
            alan.replaceChildren();
            durum.textContent='Takvim yükleniyor…';
        }
        byId('rtBaslik').textContent=gunAdi(hafta)+' – '+gunAdi(tarih(hafta,6))+' '+tarih(hafta,6).getFullYear();
        try {
            const param=new URLSearchParams({start:yerelSaat(hafta),end:yerelSaat(tarih(hafta,7))});
            const yanit=await fetch('/Rezervasyon/GetRezervasyonlar?'+param,{signal:sorgu.signal,cache:'no-store'});
            if(!yanit.ok)throw Error();
            const kayitlar=(await yanit.json()).map(r=>({bas:new Date(r.start),son:new Date(r.end)}))
                .sort((a,b)=>a.bas-b.bas);
            if(sorgu.signal.aborted)return;
            alan.replaceChildren();
            const bugun=tarih(new Date());
            for(let i=0;i<7;i++){
                const gun=tarih(hafta,i), ertesi=tarih(gun,1);
                const kart=document.createElement('article');
                if(+gun===+bugun)kart.className='bugun';
                kart.append(metin('b',gun.getDate()),metin('h3',gun.toLocaleDateString('tr-TR',{weekday:'long'})));
                const cekimler=kayitlar.filter(k=>k.bas<ertesi && k.son>gun);
                for(const k of cekimler){
                    kart.append(metin('span',(k.bas<gun?'00:00':saat(k.bas))+' – '+(k.son>=ertesi?'24:00':saat(k.son))));
                }
                if(!cekimler.length){
                    const bos=metin('span',gun<bugun?'—':'Kayıt yok');
                    bos.className='bos';
                    kart.append(bos);
                }
                alan.append(kart);
            }
            durum.textContent='Gösterilen saatler rezerve edilmiştir.  ·  Son güncelleme '+saat(new Date());
        } catch {
            if(!sorgu.signal.aborted)durum.textContent='Takvim güncellenemedi. Bağlantıyı kontrol edin.';
        }
    }
    function ilerle(adim){
        hafta=adim?tarih(hafta,adim*7):pazartesi(new Date());
        doldur();
    }

    function toplam(){
        byId('rtToplam').textContent=fiyat.format(Number(byId('paketFiyatiInput').value));
    }
    function secimleriGoster(){
        const ana=byId('rtAna'), ek=byId('rtEk');
        ana.replaceChildren();
        ek.replaceChildren();
        const kutular=byId('paketHizmetleri').querySelectorAll('input[type=checkbox]');
        kutular.forEach(kutu=>{
            const i=Number(kutu.value), hizmet=aktifPaket.kalemler[i];
            const satir=document.createElement('label');
            const sec=document.createElement('input');
            sec.type='checkbox';
            sec.checked=kutu.checked;
            sec.addEventListener('change',()=>{
                kutu.checked=sec.checked;
                kutu.dispatchEvent(new Event('change',{bubbles:true}));
                toplam();
            });
            const ad=metin('span',hizmet.ad);
            if(i>=aktifPaket.anaAdet)ad.append(metin('small',aktifPaket.kaynaklar[i-aktifPaket.anaAdet]));
            satir.append(sec,ad,metin('b',fiyat.format(hizmet.fiyat)));
            (i<aktifPaket.anaAdet?ana:ek).append(satir);
        });
        if(!ana.childElementCount)ana.textContent=select.value?'Bu anlaşmada kayıtlı hizmet listesi yok.':'Yukarıdan bir paket seçin.';
        if(!ek.childElementCount)ek.textContent=select.value?'Ek hizmet bulunamadı.':'Paket seçince ek hizmetler burada görünür.';
        toplam();
    }
    ekran.onchange=()=>{
        select.value=ekran.value;
        select.dispatchEvent(new Event('change',{bubbles:true}));
        secimleriGoster();
    };

    async function ac(secim){
        // Bootstrap odak yönetimi için seçim ekranını açık pencerenin içinde tut.
        (secim?byId('yeniRezervasyonModal'):document.body).append(tv);
        byId('rtSecim').hidden=!secim;
        byId('rtTakvim').hidden=secim;
        tv.querySelector('.rt-nav').hidden=secim;
        byId('rtEtiket').textContent=secim?'Çekim rezervasyonu':'Haftalık çekim takvimi';
        byId('rtCik').textContent=secim?'Forma dön ×':'Çıkış ×';
        if(secim){
            byId('rtBaslik').textContent='Paket ve hizmet seçimi';
            ekran.replaceChildren(...Array.from(select.options,o=>new Option(o.text,o.value)));
            ekran.value=select.value;
            secimleriGoster();
        } else {
            const simdi=new Date();
            const gorunum=takvim?.view;
            const buAy=gorunum?.type==="dayGridMonth" && simdi>=gorunum.currentStart && simdi<gorunum.currentEnd;
            hafta=pazartesi(buAy?simdi:(takvim?.getDate() || simdi));
            doldur();
            timer=setInterval(()=>doldur(false),30000);
        }
        tv.showModal();
        tv.scrollTop=0;
        try {
            if(!document.fullscreenElement && document.documentElement.requestFullscreen){
                await document.documentElement.requestFullscreen();
                fullscreen=true;
            }
        } catch { /* Tam ekran desteği yoksa pencereyi kaplayan görünüm kalır. */ }
    }
    function kapat(){
        clearInterval(timer);
        istek?.abort();
        tv.close();
        if(fullscreen && document.fullscreenElement===document.documentElement)
            document.exitFullscreen().catch(()=>{});
        fullscreen=false;
    }
    tv.addEventListener('cancel',e=>{e.preventDefault();kapat();});
    document.addEventListener('fullscreenchange',()=>{if(fullscreen&&!document.fullscreenElement)kapat();});
    tv.addEventListener('keydown',e=>{
        if(!byId('rtTakvim').hidden && ['ArrowRight','ArrowLeft'].includes(e.key)){
            e.preventDefault();
            ilerle(e.key==='ArrowRight'?1:-1);
        }
    });
    byId('rtCik').onclick=kapat;
    byId('rtGeri').onclick=()=>ilerle(-1);
    byId('rtIleri').onclick=()=>ilerle(1);
    byId('rtBugun').onclick=()=>ilerle(0);
    byId('takvimTvAc').onclick=()=>ac(false);
    byId('secimTvAc').onclick=()=>ac(true);
})();
