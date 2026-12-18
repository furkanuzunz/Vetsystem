(function () {
    "use strict";
    const form = document.getElementById("randevu-secim-formu");
    const booking = document.getElementById("randevu-talep-formu");
    const status = document.getElementById("randevu-api-durum");
    if (!form || !booking || !status || !window.fetch || !window.URLSearchParams) return;
    const slots = booking.querySelector('[name="BaslangicSaati"]');
    const save = booking.querySelector('[type="submit"]');
    if (!slots || !save) return;
    const fields = ["evcilHayvanId", "hizmetId", "veterinerId", "randevuTarihi"];
    const target = ["EvcilHayvanId", "HizmetId", "VeterinerId", "RandevuTarihi"];
    let sequence = 0;
    let controller;
    function clear() {
        sequence += 1;
        if (controller) controller.abort();
        booking.hidden = true;
        save.disabled = true;
        form.removeAttribute("aria-busy");
    }
    form.addEventListener("change", function () {
        clear();
        status.textContent = "Seçimler değişti. Uygun saatleri göster düğmesiyle yenileyin.";
    });
    form.addEventListener("submit", async function (event) {
        if (event.submitter && event.submitter.dataset.normalSubmit === "true") return;
        const values = fields.map(name => form.elements.namedItem(name).value);
        // Eksik adımda normal Razor GET devam eder; JavaScript olmadan da aynı form çalışır.
        if (!values.slice(0, 3).every(v => /^[1-9]\d*$/.test(v)) ||
            !/^\d{4}-\d{2}-\d{2}$/.test(values[3])) return;
        event.preventDefault();
        clear();
        const request = sequence;
        controller = window.AbortController ? new window.AbortController() : null;
        const parameters = new URLSearchParams();
        fields.forEach((name, i) => parameters.set(name === "randevuTarihi" ? "tarih" : name, values[i]));
        status.textContent = "Uygun saatler getiriliyor…";
        form.setAttribute("aria-busy", "true");
        let failure = "Bağlantı kurulamadı. Tekrar deneyin veya “Saatler yüklenmiyorsa” bölümünden sayfayı yenileyin.";
        try {
            const response = await fetch(form.dataset.musaitlikUrl + "?" + parameters.toString(), {
                method: "GET", credentials: "same-origin", cache: "no-store", redirect: "error",
                headers: { Accept: "application/json" }, signal: controller ? controller.signal : undefined
            });
            if (request !== sequence) return;
            if (!response.ok) {
                const messages = {
                    400: "Seçimleri ve tarihi kontrol edip tekrar deneyiniz.",
                    401: "Oturumunuz sona ermiş olabilir. Yeniden giriş yapınız.",
                    403: "Bu kayıt için yetkiniz yok.",
                    404: "Seçilen kayıt bulunamadı veya erişiminiz değişti. Seçimleri yenileyiniz."
                };
                failure = messages[response.status] || "Saatler getirilemedi. Biraz sonra tekrar deneyiniz.";
                throw new Error("http");
            }
            const data = await response.json();
            if (request !== sequence) return;
            if (!Array.isArray(data.baslangicSaatleri) || data.baslangicSaatleri.length > 1440 ||
                !data.baslangicSaatleri.every(s => typeof s === "string" && /^(?:[01]\d|2[0-3]):[0-5]\d:00$/.test(s)))
            {
                failure = "Gelen saat yanıtı doğrulanamadı. Sayfayı yenileyin.";
                throw new Error("response");
            }
            const empty = document.createElement("option");
            empty.value = "";
            empty.textContent = "Uygun saat seçiniz";
            slots.replaceChildren(empty);
            data.baslangicSaatleri.forEach(time => {
                const option = document.createElement("option");
                option.value = time.slice(0, 5);
                option.textContent = time.slice(0, 5);
                slots.appendChild(option);
            });
            target.forEach((name, i) => { booking.elements.namedItem(name).value = values[i]; });
            save.disabled = data.baslangicSaatleri.length === 0;
            booking.hidden = save.disabled;
            status.textContent = save.disabled
                ? "Bu seçimler için uygun boş saat bulunamadı. Başka tarih veya hekim seçiniz."
                : data.baslangicSaatleri.length + " uygun saat bulundu. Talebi gönderirken tekrar kontrol edilir.";
        } catch (error) {
            if (request === sequence && error.name !== "AbortError")
                status.textContent = failure;
        } finally {
            if (request === sequence) form.removeAttribute("aria-busy");
        }
    });
}());
