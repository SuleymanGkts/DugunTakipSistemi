(()=>{
 const no=document.getElementById('no').value, text=document.getElementById('metin');
 if(!no)return;
 function guncelle(){
   const body=encodeURIComponent(text.value);
   document.getElementById('wa').href='https://wa.me/90'+no+'?text='+body;
   document.getElementById('sms').href='sms:+90'+no+'?body='+body;
   const check=text.form.querySelector('[name=onay]');
   if(check)check.checked=false;
 }
 text.addEventListener('input',guncelle);guncelle();
})();