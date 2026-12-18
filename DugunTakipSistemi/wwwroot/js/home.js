function filtrele(secilenGun, button) {
    // Butonların aktiflik (active) sınıflarını düzenle
    var butonlar = document.querySelectorAll('.btn-group .btn');
    butonlar.forEach(b => {
        b.classList.remove('btn-light', 'active');
        b.classList.add('btn-outline-light');
    });

    button.classList.remove('btn-outline-light');
    button.classList.add('btn-light', 'active');

    // Tablodaki satırları süz
    var satirlar = document.querySelectorAll('.is-satiri');
    var gosterilenSayac = 0;

    satirlar.forEach(satir => {
        var satirGunu = satir.getAttribute('data-gun');
        if (satirGunu === secilenGun) {
            satir.style.display = '';
            gosterilenSayac++;
        } else {
            satir.style.display = 'none';
        }
    });
    document.getElementById("bosGun").hidden = gosterilenSayac > 0;
}
document.querySelectorAll('[data-click="filtrele"]').forEach(el => {
    el.addEventListener('click', () => filtrele(el.dataset.day, el));
});

filtrele("bugun",document.querySelector("[data-day=bugun]"));
