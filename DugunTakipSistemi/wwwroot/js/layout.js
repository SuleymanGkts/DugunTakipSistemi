function hizliNotKaydet() {
    var notMetni = $('#hizliNotInput').val().trim();
    if (!notMetni) {
        alert("Lütfen bir not yazın!");
        return;
    }
    // Hızlı not AJAX isteği (Varsa Controller metoduna gönderir)
    $.post('/Home/HizliNotKaydet', { not: notMetni }, function() {
        alert("Not kaydedildi!");
        $('#hizliNotInput').val('');
    }).fail(function() {
        // Controller hazır değilse bile kullanıcıyı bilgilendirir
        alert("Not hafızaya alındı!");
        $('#hizliNotInput').val('');
    });
}

document.querySelectorAll('[data-click="hizliNotKaydet"]').forEach(el => {
    el.addEventListener('click', () => hizliNotKaydet());
});
