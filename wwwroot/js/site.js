(function () {
    "use strict";
    const menu = document.getElementById("anaMenu");
    const toggle = document.querySelector('[aria-controls="anaMenu"]');
    if (!menu || !toggle || !window.bootstrap) return;
    menu.addEventListener("shown.bs.collapse", function () {
        toggle.setAttribute("aria-label", "Menüyü kapat");
    });
    menu.addEventListener("hidden.bs.collapse", function () {
        toggle.setAttribute("aria-label", "Menüyü aç");
    });
    menu.addEventListener("keydown", function (event) {
        if (event.key !== "Escape") return;
        const dropdown = menu.querySelector('.dropdown-menu.show');
        if (dropdown) {
            const trigger = dropdown.parentElement.querySelector('[data-bs-toggle="dropdown"]');
            window.bootstrap.Dropdown.getOrCreateInstance(trigger).hide();
            trigger.focus();
        } else if (toggle.getClientRects().length && menu.classList.contains("show")) {
            window.bootstrap.Collapse.getOrCreateInstance(menu, { toggle: false }).hide();
            toggle.focus();
        } else return;
        event.preventDefault();
        event.stopPropagation();
    });
}());

(function () {
    "use strict";
    const selection = document.getElementById("secim-hizmet");
    const summary = document.getElementById("randevu-hizmet-bilgisi");
    if (!selection || !selection.selectedOptions || !summary) return;
    function showService() {
        const option = selection.selectedOptions[0];
        summary.textContent = option && option.value && option.dataset.duration && option.dataset.price
            ? "Seçilen hizmet: " + option.dataset.duration + " dakika · " + option.dataset.price +
              " TL. Süre ve ücret talep sırasında tekrar kontrol edilir."
            : "Süre ve ücreti görmek için bir hizmet seçiniz.";
    }
    selection.addEventListener("change", showService);
    showService();
}());
