// Kalem butonuna basıldığında verileri düzenleme modalına dolduran fonksiyon
function paketiDuzenle(id, adi, fiyat) {
    document.getElementById('duzenleId').value = id;
    document.getElementById('duzenleAdi').value = adi;
    document.getElementById('duzenleFiyati').value = fiyat;

    // Modalı ekranda göster
    var myModal = new bootstrap.Modal(document.getElementById('duzenlePaketModal'));
    myModal.show();
}

document.querySelectorAll('[data-click="paketiDuzenle"]').forEach(el => {
    el.addEventListener('click', () => paketiDuzenle(Number(el.dataset.id), el.dataset.name, el.dataset.amount));
});
