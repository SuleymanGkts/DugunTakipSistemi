function sifreGoster() {
    var input = document.getElementById("sifreInput");
    var icon = document.getElementById("eyeIcon");
    if (input.type === "password") {
        input.type = "text";
        icon.classList.remove("fa-eye");
        icon.classList.add("fa-eye-slash");
    } else {
        input.type = "password";
        icon.classList.remove("fa-eye-slash");
        icon.classList.add("fa-eye");
    }
}

document.querySelectorAll('[data-click="sifreGoster"]').forEach(el => {
    el.addEventListener('click', () => sifreGoster());
});
