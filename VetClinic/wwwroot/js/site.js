// Randevu oluşturma/güncelleme sayfalarında dinamik hekim ve boş saat seçimi
function initSlotPicker() {
    const serviceEl = document.getElementById('ServiceItemId');
    const dateEl = document.getElementById('AppointmentDate');
    const vetInput = document.getElementById('VeterinarianId');
    const timeInput = document.getElementById('StartTime');
    const container = document.getElementById('slotsContainer');
    const summaryBox = document.getElementById('selectedSummary');
    const summaryText = document.getElementById('selectedSummaryText');

    if (!serviceEl || !dateEl || !container) return;

    const escapeHtml = (str) => String(str ?? '')
        .replaceAll('&', '&amp;')
        .replaceAll('<', '&lt;')
        .replaceAll('>', '&gt;')
        .replaceAll('"', '&quot;');

    const formatTl = (price) =>
        Number(price).toLocaleString('tr-TR', { minimumFractionDigits: 2, maximumFractionDigits: 2 }) + ' ₺';

    async function loadSlots(clearSelection) {
        if (clearSelection) {
            vetInput.value = '';
            timeInput.value = '';
            summaryBox.classList.add('d-none');
        }

        const serviceId = serviceEl.value;
        const date = dateEl.value;

        if (!serviceId || !date) {
            container.innerHTML = '<p class="text-muted small mb-0">Uygun hekimleri ve boş saatleri görmek için hizmet ve tarih seçiniz.</p>';
            return;
        }

        container.innerHTML = '<div class="text-muted small"><span class="spinner-border spinner-border-sm me-2"></span>Boş saatler yükleniyor...</div>';

        try {
            const resp = await fetch(`/api/vets/available?serviceId=${encodeURIComponent(serviceId)}&date=${encodeURIComponent(date)}`);
            const data = await resp.json();

            if (!resp.ok) {
                container.innerHTML = `<div class="alert alert-warning mb-0 small">${escapeHtml(data.message || 'Uygun saatler alınamadı.')}</div>`;
                return;
            }

            if (!Array.isArray(data) || data.length === 0) {
                container.innerHTML = '<div class="alert alert-warning mb-0 small">Bu hizmeti veren hekim bulunamadı.</div>';
                return;
            }

            const selectedVet = vetInput.value;
            const selectedTime = timeInput.value;

            container.innerHTML = data.map(v => {
                const slotsHtml = v.slots.length === 0
                    ? '<div class="text-muted small fst-italic">Bu tarihte uygun boş saat yok.</div>'
                    : `<div class="d-flex flex-wrap gap-2">${v.slots.map(s => {
                        const isActive = String(v.veterinarianId) === selectedVet && s.startTime === selectedTime;
                        return `<button type="button" class="btn btn-sm btn-outline-vet slot-btn ${isActive ? 'active' : ''}"
                                        data-vet="${v.veterinarianId}"
                                        data-vet-name="${escapeHtml(v.veterinarianName)}"
                                        data-start="${s.startTime}"
                                        data-end="${s.endTime}">${s.startTime}</button>`;
                    }).join('')}</div>`;

                return `<div class="border rounded-3 p-3 mb-3">
                            <div class="d-flex flex-wrap justify-content-between align-items-center mb-2 gap-1">
                                <div>
                                    <strong>${escapeHtml(v.veterinarianName)}</strong>
                                    <span class="badge bg-vet ms-1">${escapeHtml(v.specialty)}</span>
                                </div>
                                <span class="small text-muted">${escapeHtml(v.serviceName)} · ${v.durationMinutes} dk · ${formatTl(v.price)}</span>
                            </div>
                            ${slotsHtml}
                        </div>`;
            }).join('');

            container.querySelectorAll('.slot-btn').forEach(btn => {
                btn.addEventListener('click', () => {
                    container.querySelectorAll('.slot-btn').forEach(b => b.classList.remove('active'));
                    btn.classList.add('active');
                    vetInput.value = btn.dataset.vet;
                    timeInput.value = btn.dataset.start;
                    summaryText.textContent = `${btn.dataset.vetName} — ${btn.dataset.start} - ${btn.dataset.end}`;
                    summaryBox.classList.remove('d-none');

                    if (window.jQuery && $.fn.valid) {
                        $('#VeterinarianId, #StartTime').valid();
                    }
                });
            });
        } catch {
            container.innerHTML = '<div class="alert alert-danger mb-0 small">Boş saatler yüklenirken bir bağlantı hatası oluştu.</div>';
        }
    }

    serviceEl.addEventListener('change', () => loadSlots(true));
    dateEl.addEventListener('change', () => loadSlots(true));
    loadSlots(false);
}
