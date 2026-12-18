const selectedRecordId = document.currentScript.dataset.selectedId;

document.querySelectorAll('[data-stop-row-click]').forEach(cell => {
    cell.addEventListener('click', e => e.stopPropagation());
});

$(document).ready(function () {
    var seciliMusteriId = selectedRecordId;
    if (seciliMusteriId && seciliMusteriId !== '') {
        var modalEl = document.querySelector('#modal-' + seciliMusteriId);
        if (modalEl) {
            var myModal = new bootstrap.Modal(modalEl);
            myModal.show();
        }
    }
});
