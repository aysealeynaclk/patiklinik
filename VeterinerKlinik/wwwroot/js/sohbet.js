// Sağ alt köşedeki sohbet penceresi. Mesajlar sayfa değişince kaybolmasın diye sekme kapanana kadar
// sessionStorage'da durur; kullanıcı değişince (giriş/çıkış) silinir.
$(function () {
    const $pencere = $('#sohbetPenceresi'), $dugme = $('#sohbetDugme');
    const $mesajlar = $('#sohbetMesajlari'), $soru = $('#sohbetSoru');
    if (!$pencere.length) return;

    const ANAHTAR = 'patiSohbet', EN_COK = 40, kullanici = $pencere.attr('data-kullanici') || '';
    let durum = { kullanici: kullanici, acik: false, mesajlar: [] };
    try {
        const eski = JSON.parse(sessionStorage.getItem(ANAHTAR));
        if (eski && eski.kullanici === kullanici) durum = eski;
    } catch { /* bozuk kayıt: boş sohbetle başla */ }
    const kaydet = () => sessionStorage.setItem(ANAHTAR, JSON.stringify(durum));
    kaydet();

    // Bütün metinler .text() ile yazılır; içerik HTML olarak çalışmaz.
    function mesajCiz(m) {
        $mesajlar.find('.sohbet-oneriler').remove(); // hazır sorular yalnızca son cevabın altında durur
        const $m = $('<div class="sohbet-mesaj">').addClass(m.ben ? 'sohbet-ben' : 'sohbet-asistan').text(m.metin).appendTo($mesajlar);
        if (m.baglanti)
            $('<a class="btn btn-sm btn-klinik d-block mt-2">').attr('href', m.baglanti.adres).text(m.baglanti.metin).appendTo($m);
        if (m.oneriler && m.oneriler.length) {
            const $o = $('<div class="sohbet-oneriler">').appendTo($mesajlar);
            m.oneriler.forEach(s => $('<button type="button" class="btn btn-sm btn-outline-success">').text(s).appendTo($o));
        }
        // Uzun cevap baştan okunsun diye mesajın başına kaydırılır.
        $mesajlar.scrollTop($mesajlar.scrollTop() + $m.position().top - 12);
    }

    function ekle(m) {
        durum.mesajlar.push(m);
        durum.mesajlar = durum.mesajlar.slice(-EN_COK);
        kaydet();
        mesajCiz(m);
    }

    function sor(soru) {
        if ($pencere.hasClass('bekliyor')) return;
        $pencere.addClass('bekliyor');
        if (soru) ekle({ ben: true, metin: soru });
        const $bekle = $('<div class="sohbet-mesaj sohbet-asistan text-muted">').text('Yazıyor…').appendTo($mesajlar);
        $.post($pencere.attr('data-adres'), { soru: soru, __RequestVerificationToken: $('#sohbetFormu [name=__RequestVerificationToken]').val() })
            .done(c => { $bekle.remove(); ekle(c); })
            .fail(xhr => {
                $bekle.remove();
                ekle({ metin: (xhr.responseJSON && xhr.responseJSON.hata) || 'Şu an cevap veremiyorum. Sayfayı yenileyip tekrar deneyin.' });
            })
            .always(() => $pencere.removeClass('bekliyor'));
    }

    function ac(odaklan) {
        $pencere.removeClass('d-none');
        $dugme.addClass('d-none').attr('aria-expanded', true);
        durum.acik = true;
        kaydet();
        $mesajlar.empty();
        durum.mesajlar.forEach(mesajCiz);
        if (!durum.mesajlar.length) sor(''); // boş soru: karşılama mesajı ve hazır sorular
        if (odaklan) $soru.trigger('focus');
    }

    function kapat() {
        $pencere.addClass('d-none');
        $dugme.removeClass('d-none').attr('aria-expanded', false).trigger('focus');
        durum.acik = false;
        kaydet();
    }

    $(document).on('click', '[data-sohbet-ac]', () => ac(true));
    $('#sohbetKapat').on('click', kapat);
    $pencere.on('keydown', e => { if (e.key === 'Escape') kapat(); });
    $mesajlar.on('click', '.sohbet-oneriler button', function () { sor($(this).text()); });
    $('#sohbetFormu').on('submit', function (e) {
        e.preventDefault();
        const soru = $soru.val().trim();
        if (!soru || $pencere.hasClass('bekliyor')) return;
        $soru.val('');
        sor(soru);
    });

    // Telefonda pencere bütün ekranı kapladığı için sayfa geçişinde kendiliğinden açılmaz.
    if (durum.acik && window.matchMedia('(min-width: 576px)').matches) ac(false);
});
