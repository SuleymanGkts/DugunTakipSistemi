function gpSafe(v){
    const el=document.createElement('span');
    el.textContent=v??'';
    return el.innerHTML.replaceAll('"','&quot;').replaceAll("'","&#39;");
}
$.ajaxPrefilter((options,original,request)=>{
    if(!options.crossDomain && options.type.toUpperCase()!=='GET'){
        request.setRequestHeader('RequestVerificationToken',document.querySelector('meta[name=csrf]').content);
    }
});
$(document).ajaxError((e,x)=>{
    if(x.status===403) alert('Bu işlem için yetkiniz yok veya lisans süresi doldu.');
    if(x.status===409) alert('Kayıt değişti. Yenileyip tekrar deneyin.');
    if(x.status===400) alert('İstek doğrulanamadı. Sayfayı yenileyip tekrar deneyin.');
});
document.addEventListener('click',e=>{
    const el=e.target.closest('button');
    if(!el)return;
    if(el.hasAttribute('data-print'))window.print();
    if(el.dataset.confirm&&!confirm(el.dataset.confirm))e.preventDefault();
    if(el.dataset.delete&&confirm('Hareket silinsin mi? Bağlı bakiye de değişir.')){
        el.disabled=true;
        $.post('/Finans/HareketSil',{id:el.dataset.delete,isMusteri:el.dataset.payment},r=>{
            if(r.success)location.reload();else alert(r.mesaj||'İşlem yapılamadı.');
        }).always(()=>el.disabled=false);
    }
});
function highlight(){
    const current=location.pathname.replace(/\/Index$/i,'')+location.search+location.hash;
    document.querySelectorAll('.sidebar-menu a,.gp-tabs a').forEach(a=>{
        const path=a.getAttribute('href');
        a.classList.toggle('active',path===current||(!path.includes('?')&&!path.includes('#')&&path===location.pathname.replace(/\/Index$/i,'')&&!location.hash)||path==='/Kasa?tur='+new URLSearchParams(location.search).get('tur'));
    });
}
highlight();
window.addEventListener('hashchange',highlight);

document.addEventListener("submit",e=>{const q=e.target.dataset.confirmForm;if(q&&!confirm(q))e.preventDefault();});

if(location.hash==="#sms"){const el=document.getElementById("sms");if(el?.tagName==="DETAILS")el.open=true;}

document.addEventListener('DOMContentLoaded', () => {
    if (!document.getElementById('saltOkunur')) return;
    for (const form of document.forms) {
        const path = new URL(form.action, location.href).pathname;
        if (form.method !== 'post' || /^\/(Account\/|Yonetim\/(Etkinlestir|Yedekle)\/?$)/i.test(path)) continue;
        form.querySelectorAll('button:not([type]),button[type="submit"],input[type="submit"]').forEach(button => {
            button.disabled = true;
            button.title = 'Salt okunur erişim';
        });
    }
});
