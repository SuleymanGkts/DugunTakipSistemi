(() => {
    const rows=document.getElementById('satirlar'),add=document.getElementById('ekle');
    const format=new Intl.NumberFormat('tr-TR',{minimumFractionDigits:2,maximumFractionDigits:2});
    function update(){
        let kurus=0;
        for(const row of rows.children){
            const price=row.querySelector('[name=fiyat]');
            kurus+=Math.round((price.valueAsNumber || 0)*100);
            row.querySelector('button').disabled=rows.children.length===1;
        }
        document.getElementById('toplam').textContent=format.format(kurus/100)+' ₺';
        add.disabled=rows.children.length>=300;
    }
    rows.addEventListener('input',update);
    rows.addEventListener('click',e=>{
        if(!e.target.closest('button')||rows.children.length===1)return;
        e.target.closest('.paket-satir').remove();
        rows.querySelector('input').dispatchEvent(new Event('change',{bubbles:true}));
        update();
    });
    add.addEventListener('click',()=>{
        const row=rows.firstElementChild.cloneNode(true);
        row.querySelectorAll('input').forEach(el=>el.value='');
        rows.appendChild(row);
        row.querySelector('input').focus();
        update();
    });
    update();
})();
