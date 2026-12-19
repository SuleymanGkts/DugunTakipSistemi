(() => {
    const tv=document.getElementById('paketTv');
    const kartlar=Array.from(tv.querySelectorAll('article'));
    let sayfa=0, tam=false;
    function goster(adim=0) {
        const adet=innerWidth>=1150 ? 3 : innerWidth>=760 ? 2 : 1;
        const toplam=Math.ceil(kartlar.length/adet);
        sayfa=(sayfa+adim+toplam)%toplam;
        kartlar.forEach((el,i)=>el.hidden=Math.floor(i/adet)!==sayfa);
        tv.querySelector('.tv-gecis').hidden=toplam===1;
        document.getElementById('tvSayfa').textContent=(sayfa+1)+' / '+toplam;
        tv.scrollTop=0;
    }
    function kapat(){
        if(tam && document.fullscreenElement===document.documentElement) document.exitFullscreen().catch(()=>{});
        tv.close();
        tam=false;
    }
    document.getElementById('tvAc').onclick=async()=>{
        sayfa=0;
        tv.showModal();
        goster();
        try {
            // Tarayıcılar dialog öğesinin doğrudan tam ekran olmasına izin vermez.
            if(document.documentElement.requestFullscreen && !document.fullscreenElement){
                await document.documentElement.requestFullscreen();
                tam=true;
            }
        } catch { /* Desteklenmezse pencereyi kaplayan görünüm açık kalır. */ }
    };
    document.getElementById('tvKapat').onclick=kapat;
    tv.addEventListener('cancel',e=>{e.preventDefault();kapat();});
    document.addEventListener('fullscreenchange',()=>{
        if(tam && !document.fullscreenElement) kapat();
    });
    document.getElementById('tvGeri').onclick=()=>goster(-1);
    document.getElementById('tvIleri').onclick=()=>goster(1);
    tv.addEventListener('keydown',e=>{
        if(e.key==='ArrowRight'||e.key==='ArrowLeft'){
            e.preventDefault();
            goster(e.key==='ArrowRight'?1:-1);
        }
    });
    window.addEventListener('resize',()=>{if(tv.open)goster();});
})();
