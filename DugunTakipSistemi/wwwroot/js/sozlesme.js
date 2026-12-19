(() => {
    // Her A4 sayfasını iki kat çözünürlükte çizerek Türkçe karakterleri koru.
    function render(doc) {
        const canvas=document.createElement('canvas');
        canvas.width=1190;
        canvas.height=1684;
        const ctx=canvas.getContext('2d'), pages=[];
        ctx.scale(2,2);
        let y;
        function start(){
            ctx.fillStyle='#fff';
            ctx.fillRect(0,0,595,842);
            ctx.fillStyle='#152a35';
            y=50;
        }
        function finish(){
            ctx.font='10px Arial';
            ctx.fillText(String(pages.length+1),540,818);
            const data=atob(canvas.toDataURL('image/jpeg',0.95).split(',')[1]);
            pages.push(Uint8Array.from(data,c=>c.charCodeAt(0)));
        }
        start();
        const logo=doc.querySelector('img');
        if(logo?.naturalWidth && logo.src.startsWith('data:image/')){
            const scale=Math.min(120/logo.naturalWidth,40/logo.naturalHeight);
            ctx.drawImage(logo,40,y,logo.naturalWidth*scale,logo.naturalHeight*scale);
            y+=60;
        }
        for(const el of doc.querySelectorAll('h3,p')){
            const title=el.tagName==='H3';
            const font=title?'bold 17px Arial':'11px Arial';
            ctx.font=font;
            function line(value){
                if(y>785){finish();start();ctx.font=font;}
                ctx.fillText(value,40,y,515);
                y+=title?24:15;
            }
            for(const paragraph of el.textContent.split('\n')){
                let buffer='';
                for(const word of paragraph.trim().split(/\s+/)){
                    const next=buffer?buffer+' '+word:word;
                    if(buffer && ctx.measureText(next).width>515){line(buffer);buffer=word;}
                    else buffer=next;
                }
                line(buffer);
            }
            y+=8;
        }
        if(y>695){finish();start();}
        ctx.font='11px Arial';
        doc.querySelectorAll('footer div').forEach((el,i)=>{
            const x=40+i*178;
            ctx.fillText(el.firstChild.textContent,x,y+10,155);
            ctx.fillText(el.querySelector('span').textContent,x,y+27,155);
            ctx.fillRect(x,y+83,150,0.6);
        });
        finish();
        return pages;
    }

    function pdf(pages){
        const chunks=[], offsets=[0], encoder=new TextEncoder();
        let size=0;
        function add(data){
            const bytes=typeof data==='string'?encoder.encode(data):data;
            chunks.push(bytes);
            size+=bytes.length;
        }
        function object(id,body){
            offsets[id]=size;
            add(id+' 0 obj\n'+body+'\nendobj\n');
        }
        add('%PDF-1.4\n');
        object(1,'<< /Type /Catalog /Pages 2 0 R >>');
        object(2,'<< /Type /Pages /Count '+pages.length+' /Kids ['+pages.map((_,i)=>(3+i*3)+' 0 R').join(' ')+'] >>');
        pages.forEach((image,i)=>{
            const n=3+i*3;
            object(n,'<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /XObject << /Img '+(n+2)+' 0 R >> >> /Contents '+(n+1)+' 0 R >>');
            const cmd='q 595 0 0 842 0 0 cm /Img Do Q';
            object(n+1,'<< /Length '+cmd.length+' >>\nstream\n'+cmd+'\nendstream');
            offsets[n+2]=size;
            add((n+2)+' 0 obj\n<< /Type /XObject /Subtype /Image /Width 1190 /Height 1684 /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length '+image.length+' >>\nstream\n');
            add(image);
            add('\nendstream\nendobj\n');
        });
        const xref=size;
        add('xref\n0 '+offsets.length+'\n0000000000 65535 f \n');
        for(const pos of offsets.slice(1))add(String(pos).padStart(10,'0')+' 00000 n \n');
        add('trailer\n<< /Size '+offsets.length+' /Root 1 0 R >>\nstartxref\n'+xref+'\n%%EOF');
        return new Blob(chunks,{type:'application/pdf'});
    }

    const button=document.getElementById('pdf');
    button.addEventListener('click',()=>{
        try{
            const link=document.createElement('a');
            link.href=URL.createObjectURL(pdf(render(document.getElementById('belge'))));
            link.download=button.dataset.file+'.pdf';
            link.click();
            setTimeout(()=>URL.revokeObjectURL(link.href),60000);
        } catch { window.print(); }
    });
})();
