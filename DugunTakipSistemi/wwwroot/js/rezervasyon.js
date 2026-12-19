const selectedRecordId = document.currentScript.dataset.selectedId;


var takvim;
var gecerliRezData = null;

function formatPara(sayi) {
    var num = parseFloat(sayi);
    if(isNaN(num)) num = 0;
    return num.toLocaleString('tr-TR', { minimumFractionDigits: 0 }) + ' TL';
}

function sozlesmeAc() {
    if(!gecerliRezData) return;
    window.open('/Rezervasyon/SozlesmeYazdir?id=' + gecerliRezData.id, '_blank');
}

let aktifPaket = null;
const tlPaket = new Intl.NumberFormat('tr-TR', {style:'currency',currency:'TRY'});
function seciliHizmetler() {
    return Array.from(document.querySelectorAll('#paketHizmetleri input:checked'), el=>Number(el.value));
}
function hizmetToplami() {
    const kurus = seciliHizmetler().reduce((t,i)=>t+Math.round(aktifPaket.kalemler[i].fiyat*100),0);
    $('#paketFiyatiInput').val((kurus/100).toFixed(2));
}
function hizmetleriGoster(paket, bedel=0) {
    aktifPaket=paket;
    const alan=document.getElementById('paketHizmetleri');
    alan.replaceChildren();
    alan.hidden=!paket;
    $('#paketFiyatiInput').prop('readOnly',!!paket).val(bedel);
    if(!paket)return;
    const baslik=document.createElement('strong');
    baslik.textContent=paket.ad+' · Bu çekime dahil hizmetler';
    alan.append(baslik);
    const ekler=document.createElement('details');
    ekler.className='mt-2 border rounded p-2 bg-light';
    const ozet=document.createElement('summary');
    ozet.className='fw-semibold text-primary';
    ekler.append(ozet);
    function ekOzet(){
        const adet=ekler.querySelectorAll('input:checked').length;
        ozet.textContent='Diğer paketlerden ek hizmetler ('+paket.kaynaklar.length+')'+(adet?' · '+adet+' seçildi':'');
    }
    paket.kalemler.forEach((k,i)=>{
        const satir=document.createElement('label');
        satir.className='d-flex align-items-center gap-2 py-2 border-bottom small';
        const kutu=document.createElement('input');
        kutu.type='checkbox';
        kutu.className='form-check-input m-0 flex-shrink-0';
        kutu.value=i;
        kutu.checked=paket.secilen==null || paket.secilen.includes(i);
        kutu.addEventListener('change',hizmetToplami);
        const fiyat=document.createElement('span');
        fiyat.className='ms-auto text-nowrap';
        fiyat.textContent=tlPaket.format(k.fiyat);
        satir.append(kutu,document.createTextNode(k.ad),fiyat);
        if(i<paket.anaAdet) alan.append(satir);
        else {
            const ad=document.createElement('span');
            ad.textContent=k.ad;
            const kaynak=document.createElement('small');
            kaynak.className='text-muted d-block';
            kaynak.textContent=paket.kaynaklar[i-paket.anaAdet];
            ad.append(kaynak);
            satir.replaceChildren(kutu,ad,fiyat);
            kutu.addEventListener('change',ekOzet);
            ekler.append(satir);
        }
    });
    if(paket.kaynaklar?.length){
        ekOzet();
        ekler.open=paket.kaynaklar.length<=6 || !!ekler.querySelector('input:checked');
        ekler.style.maxHeight='16rem';
        ekler.style.overflowY='auto';
        alan.append(ekler);
    }
    hizmetToplami();
}

function paketSecildi() {
    var seciliOption = $('#yeniPaketSelect').find(':selected');
    const id=Number(seciliOption.val());
    const eski=$('#formRezervasyonId').val() && gecerliRezData?.paketId===id
        ? gecerliRezData.paketSecimi : null;
    hizmetleriGoster(id ? eski || JSON.parse(seciliOption.attr('data-icerik')) : null);
    if(!id)return;
    var sureSaat=parseInt(seciliOption.attr('data-sure')) || 4;
    var basVal = $('#baslangicInput').val();
    if (basVal) {
        var basDate = new Date(basVal);
        basDate.setHours(basDate.getHours() + sureSaat);
        var tzOffset = (new Date()).getTimezoneOffset() * 60000;
        var localISOTime = (new Date(basDate - tzOffset)).toISOString().slice(0, 16);
        $('#bitisInput').val(localISOTime);
    }
}

$('#eskiMusteri').on('change',function(){
    const id=Number(this.value);
    const alanlar={AnaAdSoyad:'adSoyad',AnaTelefon:'telefon',Email:'email',Adres:'adres',GelinAd:'gelinAdSoyad',DamatAd:'damatAdSoyad',GelinTC:'gelinTC',DamatTC:'damatTC',GelinAdres:'gelinAdres',DamatAdres:'damatAdres',GelinTel:'gelinTelefon',DamatTel:'damatTelefon'};
    const fill=m=>Object.entries(alanlar).forEach(([field,k])=>$('[name='+field+']').val(m[k]||''));
    fill({});
    if(id)$.get('/Rezervasyon/MusteriBilgi?id='+id,m=>{if(Number(this.value)===id)fill(m);});
});
function yerelSaat(d) {
    return new Date(d.getTime()-d.getTimezoneOffset()*60000).toISOString().slice(0,16);
}
function yeniRezervasyonAc(tarihStr = null) {
    $('#eskiSecim').show();
    $('#formYeniRezervasyon')[0].reset();
    $('#formRezervasyonId,#kaynakTeklif').val('');
    $('#ciftBilgileri').prop('open',false);
    $('#yeniPaketSelect').val('');
    hizmetleriGoster(null);
    $('#yeniMekanInput').val('');
    $('input[name="Email"]').val('');
    $('textarea[name="GelinAdres"]').val('');
    $('textarea[name="DamatAdres"]').val('');

    const now = new Date(), today=yerelSaat(now).slice(0,10);
    const day = tarihStr ? tarihStr.slice(0,10) : today;
    const explicit = tarihStr && tarihStr.length>10;
    let start = new Date(explicit ? tarihStr.slice(0,16) : day+'T14:00');
    if(day<today || (explicit && start<=now)) return alert('Geçmiş bir saate çekim eklenemez.');
    if(start<=now) start=new Date((Math.floor(now.getTime()/1800000)+1)*1800000);
    $('#baslangicInput').attr('min',yerelSaat(new Date(now.getTime()+60000))).val(yerelSaat(start));
    $('#bitisInput').val(yerelSaat(new Date(start.getTime()+4*3600000)));
    $('#yeniRezervasyonModal').modal('show');
}

function notGuncellePrompt() {
    if(!gecerliRezData) return;
    var yeniNot = prompt("Notunuzu yazın:", gecerliRezData.notlar || "");
    if(yeniNot !== null) {
        $.post('/Rezervasyon/NotGuncelle', { id: gecerliRezData.id, not: yeniNot }, function(res) {
            if(res.success) { rezDetayGetir(gecerliRezData.id); takvim.refetchEvents(); } else { alert('Çekim iptal edilmiş veya bulunamadı. Takvimi yenileyin.'); }
        });
    }
}

function rezervasyonDuzenle() {
    if(!gecerliRezData) return;
    $('#kaynakTeklif,#eskiMusteri').val('');
    $('#kaporaKanali').val('Nakit');
    $('#ciftBilgileri').prop('open',!!(gecerliRezData.gelinAd||gecerliRezData.damatAd));
    $('#eskiSecim').hide();
    $('[name=Adres]').val(gecerliRezData.adres);
    $('#vade').val(gecerliRezData.vade);
    $('#cekimTuru').val(gecerliRezData.islemTuru);
    $('#formRezervasyonId').val(gecerliRezData.id);
    $('input[name="AnaAdSoyad"]').val(gecerliRezData.anaAd);
    $('input[name="AnaTelefon"]').val(gecerliRezData.telefon);
    $('input[name="Email"]').val(gecerliRezData.email || '');
    $('input[name="GelinAd"]').val(gecerliRezData.gelinAd);
    $('input[name="DamatAd"]').val(gecerliRezData.damatAd);
    $('input[name="GelinTC"]').val(gecerliRezData.gelinTC);
    $('input[name="DamatTC"]').val(gecerliRezData.damatTC);
    $('input[name="GelinTel"]').val(gecerliRezData.gelinTel);
    $('input[name="DamatTel"]').val(gecerliRezData.damatTel);
    $('textarea[name="GelinAdres"]').val(gecerliRezData.gelinAdres || '');
    $('textarea[name="DamatAdres"]').val(gecerliRezData.damatAdres || '');
    $('#baslangicInput').removeAttr('min').val(gecerliRezData.baslangic);
    $('input[name="Bitis"]').val(gecerliRezData.bitis);
    $('#yeniMekanInput').val(gecerliRezData.mekanAd !== '-' ? gecerliRezData.mekanAd : '');
    $('#yeniPaketSelect').val(gecerliRezData.paketId || '');
    hizmetleriGoster(gecerliRezData.paketSecimi,gecerliRezData.toplamUcret);
    $('input[name="Kapora"]').val(gecerliRezData.alinanKapora);
    $('textarea[name="Notlar"]').val(gecerliRezData.notlar);
    $('#detayModal').modal('hide');
    $('#yeniRezervasyonModal').modal('show');
}

$(document).ready(function () {
    var calendarEl = document.getElementById('calendar');
    takvim = new FullCalendar.Calendar(calendarEl, {
        locale: 'tr',
        initialView: matchMedia('(max-width: 650px)').matches ? 'timeGridDay' : 'dayGridMonth',
        headerToolbar: {
            left: 'prev,next today',
            center: 'title',
            right: 'dayGridMonth,timeGridWeek,timeGridDay'
        },
        buttonText: {
            today: 'Bugün',
            month: 'Ay',
            week: 'Hafta',
            day: 'Gün'
        },
        slotMinTime: '08:00:00',
        slotMaxTime: '24:00:00',
        allDaySlot: false,
        dayMaxEvents: false,
        events: '/Rezervasyon/GetRezervasyonlar',

        dateClick: function(info) {
            yeniRezervasyonAc(info.dateStr);
        },

        eventContent: function(arg) {
            try {
                var p = arg.event.extendedProps || {};
                var saat = arg.event.start ? arg.event.start.getHours() : 14;
                var saatText = arg.event.start ? arg.event.start.toTimeString().substring(0,5) : '';
                var isNight = (saat >= 18 || saat < 5);
                var iconClass = isNight ? 'fa-solid fa-moon time-icon night' : 'fa-solid fa-sun time-icon day';
                var kalan = parseFloat(p.kalan) || 0;
                var fiyatRenk = (kalan > 0) ? 'red' : 'green';
                var mekanAd = gpSafe(p.mekan);

                var html = `
                    <div class="genix-event-box">
                        <div class="event-title-row">
                            <i class="${iconClass}"></i>
                            <span class="text-truncate d-inline-block" style="max-width:100%;">${gpSafe(arg.event.title)}</span>
                        </div>
                        <div class="event-subtitle" title="${mekanAd}">${saatText} &middot; ${mekanAd ? mekanAd : 'Mekan Belirtilmedi'}</div>
                        <div class="price-tag ${fiyatRenk}">₺ ${formatPara(p.toplam).replace(" TL","")}</div>
                    </div>
                `;
                return { html: html };
            } catch(e) {
                return { html: '<div class="genix-event-box text-danger">Kayıt Hatası</div>' };
            }
        },
        eventClick: function (info) { rezDetayGetir(info.event.id); }
    });
    takvim.render();
    const teklif = Number(new URLSearchParams(location.search).get('teklif'));
    if(teklif) $.get('/Rezervasyon/TeklifBilgi?id='+teklif,t=>{
        yeniRezervasyonAc();
        $('#kaynakTeklif').val(teklif);
        $('[name=AnaAdSoyad]').val(t.musteriAdSoyad);
        $('[name=AnaTelefon]').val(t.telefon);
        $('[name=PaketFiyati]').val(t.fiyat);
        $('[name=Notlar]').val(t.aciklama);
    });

    var seciliId = selectedRecordId;
    if (seciliId && seciliId !== '') {
        rezDetayGetir(seciliId);
    }
});

function rezDetayGetir(id) {
    $.get('/Rezervasyon/GetRezervasyonDetay?id=' + id, function (res) {
        if(res.success) {
            var r = res.data;
            gecerliRezData = r;
            $('#isTakibi').attr('href','/Takip/Is/'+r.id);

            var ciftAd = "";
            if(r.gelinAd && r.damatAd) ciftAd=r.gelinAd+" & "+r.damatAd;
            else if(r.gelinAd||r.damatAd) ciftAd=r.gelinAd||r.damatAd;
            else ciftAd = r.anaAd || 'İsimsiz';

            $('#dCiftIsim').text(ciftAd);
            $('#dTarihUzun').text(r.tarihFormatli || '-');
            $('#dMekanAdiUst').text(r.mekanAd || '-');

            $('#dToplamTutar').text(formatPara(r.toplamUcret));
            $('#dKapora').text(formatPara(r.alinanKapora));
            $('#dKalan').text(formatPara(r.kalanBakiye));
            $('#tahsilatRezId').val(id);

            $('#dOzetTarih').text((r.tarihFormatli || '') + ' (' + (r.saatFormatli || '') + ')');
            $('#dOzetMekan').text(r.mekanAd || '-');
            $('#dOzetPaket').text(r.paketAd || 'Standart');
            $('#dOzetNotlar').text(r.notlar || '-');

            $('#dMusteriAnaAd').text(r.anaAd || '-');
            $('#dIletisimTelefonYazi').text(r.telefon || 'Telefon Yok');
            $('#dIletisimAraBtn').attr('href', r.telefon ? 'tel:' + r.telefon : null).toggleClass('disabled', !r.telefon);

            // E-POSTA ALANI GÜNCELLEMESİ
            if(r.email && r.email.trim() !== '') {
                $('#dIletisimEmailYazi').text(r.email);
                $('#dIletisimEmailBtn').attr('href', 'mailto:' + r.email).removeClass('disabled');
            } else {
                $('#dIletisimEmailYazi').text('E-posta Eklenmedi');
                $('#dIletisimEmailBtn').removeAttr('href').addClass('disabled');
            }

            const guvenli = Object.fromEntries(['gelinAd','gelinTC','gelinAdres','gelinTel','damatAd','damatTC','damatAdres','damatTel'].map(k=>[k,gpSafe(r[k])]));
            var gelinDetay = (guvenli.gelinAd || '-') + (guvenli.gelinTC ? ' (TC: ' + guvenli.gelinTC + ')' : '') + (guvenli.gelinTel ? ' - Tel: ' + guvenli.gelinTel : '') + (guvenli.gelinAdres ? '<br><small class="text-muted"><i class="fa-solid fa-house me-1"></i>' + guvenli.gelinAdres + '</small>' : '');
            var damatDetay = (guvenli.damatAd || '-') + (guvenli.damatTC ? ' (TC: ' + guvenli.damatTC + ')' : '') + (guvenli.damatTel ? ' - Tel: ' + guvenli.damatTel : '') + (guvenli.damatAdres ? '<br><small class="text-muted"><i class="fa-solid fa-house me-1"></i>' + guvenli.damatAdres + '</small>' : '');
            $('#dGelinBilgi').html(gelinDetay);
            $('#dDamatBilgi').html(damatDetay);

            

            $('#dOdemeSayisi').text(r.odemeler ? r.odemeler.length : 0);
            var html = '';
            if(r.odemeler && r.odemeler.length > 0) {
                r.odemeler.forEach(function(o) {
                    html += `<tr><td class="ps-4 text-muted">${o.tarih}</td><td><span class="badge bg-secondary rounded-pill" style="font-size:0.6rem;">${gpSafe(o.yontem)}</span></td><td class="fw-bold ${o.tutar<0?"text-danger":"text-success"}">${formatPara(o.tutar)}</td><td class="text-muted small">${gpSafe(o.tur)}</td></tr>`;
                });
            } else { html = '<tr><td colspan="4" class="text-center text-muted py-4">Ödeme kaydı bulunamadı.</td></tr>'; }
            $('#dOdemeGecmisiTbody').html(html);
            $('#dTabloToplamTahsilat').text(formatPara(r.alinanKapora));

            $('#detayModal').modal('show');
        }
    });
}

function rezervasyonKaydet() {
    var anaAd = $('input[name="AnaAdSoyad"]').val().trim();
    var anaTel = $('input[name="AnaTelefon"]').val().trim();
    var email = $('input[name="Email"]').val().trim();
    var gelinTC = $('input[name="GelinTC"]').val().trim();
    var damatTC = $('input[name="DamatTC"]').val().trim();
    var mekanAdi = $('#yeniMekanInput').val().trim();

    if (!anaAd || !anaTel) {
        alert("Lütfen Sözleşme Sahibi Ad Soyad ve Telefon alanlarını doldurunuz!");
        return;
    }
    if (anaTel.length < 10) {
        alert("Müşteri telefon numarası en az 10 haneli olmalıdır!");
        return;
    }
    if (!mekanAdi) {
        alert("Lütfen Çekim Yeri / Mekan alanını doldurunuz!");
        return;
    }
    if (gelinTC.length > 0 && gelinTC.length !== 11) {
        alert("Gelin T.C. Kimlik Numarası tam 11 haneli olmalıdır!");
        return;
    }
    if (damatTC.length > 0 && damatTC.length !== 11) {
        alert("Damat T.C. Kimlik Numarası tam 11 haneli olmalıdır!");
        return;
    }

    var rezIdStr = $('#formRezervasyonId').val();
    const bas = $('#baslangicInput').val(), bit = $('#bitisInput').val();
    if(!bas || !bit || bit<=bas) return alert('Başlangıç ve bitiş saatlerini kontrol edin.');
    if(new Date(bas)<=new Date() && !(rezIdStr && bas===gecerliRezData?.baslangic && bit===gecerliRezData?.bitis))
        return alert('Geçmiş bir saate çekim eklenemez veya taşınamaz.');
    var paketIdStr = $('#yeniPaketSelect').val();
    if(aktifPaket && !seciliHizmetler().length)
        return alert('En az bir hizmet seçin veya Paketsiz seçeneğini kullanın.');
    if(Number($('[name=Kapora]').val())>Number($('#paketFiyatiInput').val()))
        return alert('Tahsilat yeni toplamı aşıyor. Gerekirse önce İş takibi üzerinden iade yapın.');

    var data = {
        RezervasyonId: rezIdStr ? parseInt(rezIdStr) : null,
        MusteriId:Number($('#eskiMusteri').val())||null, Adres:$('[name=Adres]').val(),
        AnaAdSoyad: anaAd,
        AnaTelefon: anaTel,
        Email: email, // YENİ: E-Posta gönderiliyor
        GelinAd: $('input[name="GelinAd"]').val(),
        DamatAd: $('input[name="DamatAd"]').val(),
        GelinTC: gelinTC,
        DamatTC: damatTC,
        GelinTel: $('input[name="GelinTel"]').val(),
        DamatTel: $('input[name="DamatTel"]').val(),
        GelinAdres: $('textarea[name="GelinAdres"]').val(),
        DamatAdres: $('textarea[name="DamatAdres"]').val(),
        Baslangic: $('input[name="Baslangic"]').val(),
        Bitis: $('input[name="Bitis"]').val(),
        MekanAdi: mekanAdi, Vade:$('#vade').val()||null, IslemTuru:$('#cekimTuru').val(),TeklifId:Number($('#kaynakTeklif').val())||null,
        Hizmetler: aktifPaket ? seciliHizmetler() : null,
        PaketKodu: aktifPaket?.kod ?? null,
        PaketId: paketIdStr ? parseInt(paketIdStr) : null,
        PaketFiyati: parseFloat($('input[name="PaketFiyati"]').val()) || 0,
        Surum: rezIdStr ? gecerliRezData?.surum : null,
        OncekiTahsilat: rezIdStr ? gecerliRezData?.alinanKapora : null,
        KaporaKanali: $("#kaporaKanali").val(),
        Kapora: parseFloat($('input[name="Kapora"]').val()) || 0,
        Notlar: $('textarea[name="Notlar"]').val()
    };

    $.ajax({
        url: '/Rezervasyon/Kaydet', type: 'POST', contentType: 'application/json', data: JSON.stringify(data),
        success: function (res) {
            if (res.success) {
                $('#yeniRezervasyonModal').modal('hide');
                if($('#kaynakTeklif').val()) history.replaceState(null,'','/Rezervasyon');
                $('#formYeniRezervasyon')[0].reset();
                takvim.refetchEvents();
                rezDetayGetir(res.rezId);
            } else {
                alert(res.mesaj);
            }
        }
    });
}

function tahsilatKaydet() {
    var rezId = $('#tahsilatRezId').val(); var tutar = $('#tahsilatTutar').val(); if(!tutar || tutar <= 0) return;
    $.post('/Rezervasyon/TahsilatYap', { rezervasyonId: rezId, tutar: tutar, yontem: $('#tahsilatYontem').val(), aciklama: $('#tahsilatAciklama').val() }, function(res) {
        if(res.success) { $('#odemeAlModal').modal('hide'); $('#tahsilatTutar, #tahsilatAciklama').val(''); rezDetayGetir(rezId); takvim.refetchEvents(); } else alert(res.mesaj);
    });
}

document.querySelectorAll('[data-click="yeniRezervasyonAc"]').forEach(el => {
    el.addEventListener('click', () => yeniRezervasyonAc());
});
document.querySelectorAll('[data-click="sozlesmeAc"]').forEach(el => {
    el.addEventListener('click', () => sozlesmeAc());
});
document.querySelectorAll('[data-click="rezervasyonDuzenle"]').forEach(el => {
    el.addEventListener('click', () => rezervasyonDuzenle());
});
document.querySelectorAll('[data-click="notGuncellePrompt"]').forEach(el => {
    el.addEventListener('click', () => notGuncellePrompt());
});
document.querySelectorAll('[data-change="paketSecildi"]').forEach(el => {
    el.addEventListener('change', () => paketSecildi());
});
document.querySelectorAll('[data-click="rezervasyonKaydet"]').forEach(el => {
    el.addEventListener('click', () => rezervasyonKaydet());
});
document.querySelectorAll('[data-click="tahsilatKaydet"]').forEach(el => {
    el.addEventListener('click', () => tahsilatKaydet());
});
