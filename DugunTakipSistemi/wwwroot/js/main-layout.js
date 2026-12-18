document.addEventListener('input', ({ target }) => {
    if (target instanceof HTMLInputElement && target.hasAttribute('data-digits-only')) {
        target.value = target.value.replace(/[^0-9]/g, '');
    }
});

document.addEventListener('DOMContentLoaded', function () {
    const sidebar = document.getElementById('sidebar');
    const resizer = document.getElementById('resizer');
    const toggleBtn = document.getElementById('toggleSidebar');
    let isResizing = false;

    toggleBtn.addEventListener('click', function () {
        sidebar.classList.toggle('collapsed');

        if (!sidebar.classList.contains('collapsed')) {
            let savedWidth = localStorage.getItem('sidebarWidth') || '260px';
            sidebar.style.setProperty('--sidebar-width', savedWidth);
        }
    });

    resizer.addEventListener('mousedown', function (e) {
        if(sidebar.classList.contains('collapsed')) return;

        isResizing = true;
        resizer.classList.add('resizing');
        document.body.style.cursor = 'col-resize';
        e.preventDefault();
    });

    document.addEventListener('mousemove', function (e) {
        if (!isResizing) return;

        let newWidth = e.clientX;
        if (newWidth < 150) newWidth = 150;
        if (newWidth > 500) newWidth = 500;

        sidebar.style.setProperty('--sidebar-width', newWidth + 'px');
    });

    document.addEventListener('mouseup', function () {
        if (isResizing) {
            isResizing = false;
            resizer.classList.remove('resizing');
            document.body.style.cursor = 'default';

            localStorage.setItem('sidebarWidth', sidebar.style.getPropertyValue('--sidebar-width'));
        }
    });

    let savedWidth = localStorage.getItem('sidebarWidth');
    if(savedWidth && !sidebar.classList.contains('collapsed')) {
        sidebar.style.setProperty('--sidebar-width', savedWidth);
    }
});

function hesapBilgileriniKaydet() {
    var mevcut = $('#ayarMevcutSifre').val().trim();
    var yeniKadi = $('#ayarYeniKullaniciAdi').val().trim();
    var yeniSifre = $('#ayarYeniSifre').val().trim();
    var yeniTekrar = $('#ayarYeniSifreTekrar').val().trim();

    if(!mevcut) {
        alert('Lütfen mevcut şifrenizi giriniz!');
        return;
    }
    if(!yeniKadi || !yeniSifre) {
        alert('Yeni kullanıcı adı ve şifre boş bırakılamaz!');
        return;
    }
    if(yeniSifre !== yeniTekrar) {
        alert('Yeni şifreler birbiriyle uyuşmuyor!');
        return;
    }

    var gonderilecekVeri = {
        MevcutSifre: mevcut,
        YeniKullaniciAdi: yeniKadi,
        YeniSifre: yeniSifre
    };

    $.ajax({
        url: '/Account/BilgiGuncelle',
        type: 'POST',
        contentType: 'application/json',
        data: JSON.stringify(gonderilecekVeri),
        success: function(response) {
            if(response.success) {
                alert(response.mesaj);
                location.reload();
                $('#hesapAyarModal').modal('hide');
                $('#formHesapAyar')[0].reset();
            } else {
                alert(response.mesaj);
            }
        },
        error: function() {
            alert('Ayarlar kaydedilirken bir hata oluştu!');
        }
    });
}

function saveQuickNote() {
    var text = document.getElementById('quickNoteInput').value;
    if(text.trim() === '') {
        alert('Lütfen bir not girin!');
        return;
    }

    $.ajax({
        url: '/GenelNot/HizliNotEkle',
        type: 'POST',
        data: { icerik: text },
        success: function(response) {
            if(response.success) {
                document.getElementById('quickNoteInput').value = '';

                if(window.location.pathname.toLowerCase().includes('/genelnot')) {
                    location.reload();
                } else {
                    alert('Not başarıyla kaydedildi!');
                }
            } else {
                alert(response.message);
            }
        },
        error: function() {
            alert('Not kaydedilirken bir hata oluştu.');
        }
    });
}

document.querySelectorAll('[data-click="saveQuickNote"]').forEach(el => {
    el.addEventListener('click', () => saveQuickNote());
});
document.querySelectorAll('[data-click="hesapBilgileriniKaydet"]').forEach(el => {
    el.addEventListener('click', () => hesapBilgileriniKaydet());
});
