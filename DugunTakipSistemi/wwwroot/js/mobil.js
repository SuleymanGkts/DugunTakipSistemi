(() => {
    if ('serviceWorker' in navigator && location.protocol === 'https:')
        navigator.serviceWorker.register('/studyo-sw.js').catch(() => {});
    const menu=document.getElementById('mobilMenu');
    if(!menu)return;
    const side=document.getElementById('sidebar'), shade=document.getElementById('menuPerde');
    const small=matchMedia('(max-width: 850px)');
    const close=document.getElementById('toggleSidebar');
    function drawer(open) {
        side.classList.toggle('acik',open);
        side.inert=small.matches&&!open;
        shade.hidden=!open;
        menu.setAttribute('aria-expanded',String(open));
        if(small.matches) {
            side.classList.remove('collapsed');
            close.title='Menüyü kapat';
            if(open)close.focus();
        } else close.title='Menüyü Daralt/Genişlet';
    }
    drawer(false);
    small.addEventListener('change',()=>drawer(false));
    menu.onclick=()=>drawer(true);
    shade.onclick=()=>drawer(false);
    close.addEventListener('click',e=>{
        if(!small.matches)return;
        e.stopImmediatePropagation(); drawer(false); menu.focus();
    },true);
    document.addEventListener('keydown',e=>{if(e.key==='Escape'&&!shade.hidden){drawer(false);menu.focus();}});
    side.addEventListener('click',e=>{if(small.matches&&e.target.closest('a'))drawer(false);});
})();
