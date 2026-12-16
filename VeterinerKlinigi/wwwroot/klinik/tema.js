(() => {
    "use strict";
    // Gezinti bağlantıları ve yetkileri yine mevcut Razor menüsünden gelir.
    const nav = document.querySelector("body > header .navbar");
    const path = value => value.replace(/\/+$/, "").toLowerCase();
    const current = path(location.pathname);
    if (nav) {
        const labels = new Map([["Login", "Giriş yap"], ["Log in", "Giriş yap"],
            ["Logout", "Çıkış yap"], ["Log out", "Çıkış yap"], ["Register", "Üye ol"],
            ["Home", "Ana sayfa"], ["Privacy", "Gizlilik"]]);
        nav.querySelectorAll("a,button").forEach(item => {
            if (!item.childElementCount) {
                const original = item.textContent.trim();
                if (labels.has(original)) item.textContent = labels.get(original);
                else if (original.startsWith("Hello ")) item.textContent = original.replace(/^Hello /, "Merhaba, ");
            }
            if (item.matches("a.nav-link") && path(item.pathname) === current)
                item.setAttribute("aria-current", "page");
        });
    }
    if (current.endsWith("/admin") || current.endsWith("/admin/index"))
        document.querySelector("main")?.classList.add("vk-admin");

    // Türkçe büyük-küçük harf ve klavyede noktasız harf araması.
    const normalize = value => value.toLocaleLowerCase("tr-TR").normalize("NFD")
        .replace(/[\u0300-\u036f]/g, "").replace(/ı/g, "i").trim();
    const search = document.getElementById("vk-ara");
    const cards = Array.from(document.querySelectorAll(".vk-service"));
    if (search && cards.length) {
        search.hidden = false;
        search.addEventListener("input", () => {
            const q = normalize(search.value);
            for (const card of cards)
                card.hidden = !(" " + normalize(card.querySelector("h3").textContent)).includes(" " + q);
            document.getElementById("vk-bos").hidden = cards.some(card => !card.hidden);
        });
    }
    // Yalnızca boş ve yeni bir randevu formunda kayıtlı bir hizmeti önceden seç.
    const form = document.getElementById("randevuForm");
    const id = new URLSearchParams(location.search).get("hizmet");
    if (form && id && form.elements.namedItem("Id")?.value === "0") {
        const field = form.elements.namedItem("HizmetId");
        if (field && !field.value && Array.from(field.options).some(o => o.value === id)) {
            field.value = id;
            field.dispatchEvent(new Event("change", {bubbles:true}));
        }
    }
})();
