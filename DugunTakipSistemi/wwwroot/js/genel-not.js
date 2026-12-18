$(document).ready(function () {
    $('.edit-note-btn').click(function () {
        var notId = $(this).data('id');
        var mevcutIcerik = $('#note-icerik-' + notId).text();

        $('#duzenleNotId').val(notId);
        $('#duzenleNotIcerik').val(mevcutIcerik);
    });
});
