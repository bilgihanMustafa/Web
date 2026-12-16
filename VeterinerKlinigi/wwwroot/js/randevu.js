(() => {
    const form = document.getElementById("randevuForm");
    if (!form) return;
    const alan = ad => form.elements.namedItem(ad);
    const hayvan = alan("EvcilHayvanId"), tarih = alan("Tarih"), hizmet = alan("HizmetId");
    const vet = alan("VeterinerId"), saat = alan("Saat");
    const mesaj = document.getElementById("rvDurum");
    const gonder = form.querySelector('button[type="submit"]');
    let hekimler = [], sayac = 0;
    function temizle(secim, ad) {
        secim.replaceChildren(new Option(ad, ""));
        secim.disabled = true;
        gonder.disabled = true;
    }
    function saatleriGoster(eskiSaat) {
        temizle(saat, "Saat seç");
        const hekim = hekimler.find(v => String(v.veterinerId) === vet.value);
        if (!hekim) return;
        for (const t of hekim.saatler) saat.add(new Option(t, t));
        saat.disabled = false;
        if (hekim.saatler.includes(eskiSaat)) saat.value = eskiSaat;
        gonder.disabled = !saat.value;
    }
    async function yukle(ilk) {
        const sira = ++sayac;
        hekimler = [];
        temizle(vet, "Veteriner seç");
        temizle(saat, "Saat seç");
        if (!hayvan.value || !hizmet.value || !tarih.value || !tarih.validity.valid) {
            mesaj.textContent = "Hayvan, hizmet ve geçerli bir tarih seç.";
            return;
        }
        mesaj.textContent = "Uygun saatler aranıyor…";
        const parametre = new URLSearchParams({
            hayvanId: hayvan.value, hizmetId: hizmet.value,
            tarih: tarih.value, haricId: alan("Id").value || "0"
        });
        try {
            const cevap = await fetch(form.dataset.api + "?" + parametre, { cache: "no-store" });
            if (!cevap.ok) throw new Error();
            const veri = await cevap.json();
            if (sira !== sayac) return;
            hekimler = veri;
            if (!hekimler.length) {
                mesaj.textContent = "Bu hizmet için boş saat yok. Başka bir tarih veya hizmet seç.";
                return;
            }
            for (const h of hekimler) vet.add(new Option(h.adSoyad, String(h.veterinerId)));
            vet.disabled = false;
            if (ilk && form.dataset.vet) vet.value = form.dataset.vet;
            if (!vet.value && hekimler.length === 1) vet.value = String(hekimler[0].veterinerId);
            saatleriGoster(ilk ? form.dataset.saat : "");
            mesaj.textContent = "Saatler Türkiye saatidir. Klinik onayladığında randevun kesinleşir.";
        } catch {
            if (sira === sayac) mesaj.textContent = "Saatler alınamadı. Oturumunu kontrol edip sayfayı yenile.";
        }
    }
    for (const a of [hayvan, hizmet, tarih]) a.addEventListener("change", () => yukle(false));
    vet.addEventListener("change", () => saatleriGoster(""));
    saat.addEventListener("change", () => { gonder.disabled = !saat.value; });
    yukle(true);
})();
