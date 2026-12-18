// Randevu alma / düzenleme sayfalarında boş saatleri getiren ortak fonksiyon.
// onSelect(doctorId, "HH:mm") -> bir saat butonuna tıklanınca çağrılır
function loadAvailableSlots(serviceId, date, $container, onSelect) {
    if (!serviceId || !date) {
        $container.html('<p class="text-muted mb-0">Boş saatleri görmek için hizmet ve tarih seçin.</p>');
        return;
    }

    $container.html('<p class="text-muted mb-0">Yükleniyor...</p>');

    $.getJSON('/Appointments/GetAvailableSlots', { serviceId: serviceId, date: date })
        .done(function (slots) {
            if (slots.length === 0) {
                $container.html('<div class="alert alert-warning mb-0">Bu gün için boş saat yok. Başka bir gün deneyin.</div>');
                return;
            }

            // hekime göre grupla
            var groups = {};
            $.each(slots, function (i, s) {
                if (!groups[s.doctorId]) {
                    groups[s.doctorId] = { name: s.doctorName, specialty: s.specialty, items: [] };
                }
                groups[s.doctorId].items.push(s);
            });

            $container.empty();
            $.each(groups, function (doctorId, g) {
                var $block = $('<div class="mb-3"></div>');
                $block.append($('<div class="fw-semibold mb-1"></div>').text(g.name));
                $block.append($('<div class="small text-muted mb-2"></div>').text(g.specialty));

                var $list = $('<div class="d-flex flex-wrap gap-1"></div>');
                $.each(g.items, function (i, slot) {
                    $('<button type="button" class="btn btn-sm btn-outline-success slot-btn"></button>')
                        .text(slot.startTime)
                        .attr('title', slot.startTime + ' - ' + slot.endTime)
                        .on('click', function () {
                            $container.find('.slot-btn').removeClass('active');
                            $(this).addClass('active');
                            onSelect(doctorId, slot.startTime);
                        })
                        .appendTo($list);
                });

                $block.append($list);
                $container.append($block);
            });
        })
        .fail(function () {
            $container.html('<div class="alert alert-danger mb-0">Boş saatler alınamadı.</div>');
        });
}
