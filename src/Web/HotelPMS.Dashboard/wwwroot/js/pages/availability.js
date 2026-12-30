// تقويم الإتاحة: المتاح لكل نوع غرفة يوماً بيوم + إيقاف البيع (للمدير)
import { apiClient, notify } from '/js/api/index.js';
import { pms, esc, fmtDay, emptyState, skeleton, run, todayIso } from '/js/pms.js';

(function () {
    const app = document.getElementById('availabilityApp');
    if (!app || !pms.propertyId) return;

    const DAYS = 21;
    const panel = document.getElementById('avPanel');
    const toolbar = document.getElementById('avToolbar');
    const fromInput = document.getElementById('avFrom');
    const base = `/availability/${pms.propertyId}`;
    const edit = pms.isManager;

    const state = { from: todayIso(), rows: [] };
    const dayNames = new Intl.DateTimeFormat('ar', { weekday: 'short' });
    const dayNum = new Intl.DateTimeFormat('ar', { day: 'numeric', month: 'short' });

    const addDays = (iso, n) => {
        const d = new Date(`${iso}T12:00:00`);
        d.setDate(d.getDate() + n);
        return d.toISOString().slice(0, 10);
    };
    const isWeekend = (iso) => [5, 6].includes(new Date(`${iso}T12:00:00`).getDay());

    function cellClass(d) {
        if (d.stopSell) return 'stop';
        if (d.available <= 0) return 'full';
        if (d.available === 1) return 'low';
        return 'free';
    }

    function cellTitle(row, d) {
        return [
            `${row.roomTypeName} · ${fmtDay(d.date)}`,
            `متاح ${Math.max(0, d.available)} من ${row.sellableRooms}`,
            `محجوز ${d.booked}${d.held ? ` · مؤقت ${d.held}` : ''}${d.external ? ` · قنوات أخرى ${d.external}` : ''}`,
            d.stopSell ? 'البيع موقوف' : '',
            d.overbooked ? 'تنبيه: محجوز أكثر من السعة' : '',
            edit ? 'اضغط لإيقاف / فتح البيع' : ''
        ].filter(Boolean).join('\n');
    }

    // العرض
    async function load() {
        fromInput.value = state.from;
        panel.innerHTML = skeleton(6);
        toolbar.innerHTML = edit ? `<button class="btn btn-gold btn-sm" data-tool="range"><i class="fas fa-ban"></i> إيقاف / فتح لفترة</button>` : '';
        try {
            const { data } = await apiClient.get(`${base}/calendar`, { params: { from: state.from, to: addDays(state.from, DAYS - 1) } });
            state.rows = data ?? [];
        } catch (err) {
            notify.fromApiError(err);
            panel.innerHTML = emptyState('fas fa-calendar-xmark', 'تعذّر تحميل التقويم');
            return;
        }
        render();
    }

    function render() {
        if (!state.rows.length) {
            panel.innerHTML = emptyState('fas fa-door-closed', 'لا أنواع غرف بعد', 'أضف أنواع الغرف والغرف من صفحة الفندق');
            return;
        }

        const dates = Array.from({ length: DAYS }, (_, i) => addDays(state.from, i));
        const today = todayIso();

        panel.innerHTML = `
            <section class="card pms-card p-0">
                <div class="pms-av-scroll">
                    <table class="pms-av-grid">
                        <thead><tr>
                            <th class="pms-av-type">نوع الغرفة</th>
                            ${dates.map((d) => `<th class="${isWeekend(d) ? 'we' : ''} ${d === today ? 'today' : ''}"><small>${dayNames.format(new Date(`${d}T12:00:00`))}</small><b>${dayNum.format(new Date(`${d}T12:00:00`))}</b></th>`).join('')}
                        </tr></thead>
                        <tbody>${state.rows.map((row) => {
                            const byDate = new Map((row.days ?? []).map((d) => [d.date, d]));
                            return `<tr>
                                <th class="pms-av-type"><b>${esc(row.roomTypeName)}</b><small>${row.sellableRooms} للبيع${row.isBookable ? '' : ' · غير متاح للحجز'}</small></th>
                                ${dates.map((date) => {
                                    const d = byDate.get(date) ?? { date, booked: 0, held: 0, external: 0, available: row.sellableRooms, stopSell: false, overbooked: false };
                                    return `<td class="${isWeekend(date) ? 'we' : ''}">
                                        <button type="button" class="pms-av-cell ${cellClass(d)} ${d.overbooked ? 'over' : ''}" ${edit ? '' : 'disabled'}
                                            data-type="${row.roomTypeId}" data-date="${date}" data-stop="${d.stopSell}" title="${esc(cellTitle(row, d))}">
                                            <b>${d.stopSell ? '<i class="fas fa-ban"></i>' : Math.max(0, d.available)}</b>
                                            ${d.external ? `<span class="pms-av-ext" aria-label="قنوات أخرى">${d.external}</span>` : ''}
                                        </button></td>`;
                                }).join('')}
                            </tr>`;
                        }).join('')}</tbody>
                    </table>
                </div>
            </section>`;
    }

    // إيقاف / فتح البيع
    const stopSell = (roomTypeId, from, to, stop) =>
        run(async () => (await apiClient.put(`${base}/stop-sell`, { roomTypeId, from, to, stopSell: stop })).data,
            stop ? 'أُوقف البيع - القنوات المربوطة تُغلق هذه الليالي عند قراءتها القادمة' : 'فُتح البيع');

    async function rangeForm() {
        const result = await Swal.fire({
            title: 'إيقاف / فتح البيع لفترة',
            width: 520,
            html: `<div class="pms-swal">
                <label class="form-label">نوع الغرفة</label>
                <select id="srType" class="form-select">${state.rows.map((r) => `<option value="${r.roomTypeId}">${esc(r.roomTypeName)}</option>`).join('')}</select>
                <div class="row g-2 mt-1">
                    <div class="col-6"><label class="form-label">من</label><input id="srFrom" type="date" class="form-control" value="${state.from}" /></div>
                    <div class="col-6"><label class="form-label">إلى (شامل)</label><input id="srTo" type="date" class="form-control" value="${state.from}" /></div>
                </div>
                <div class="pms-gw-switches">
                    <label><input type="radio" name="srMode" value="1" class="form-check-input" checked /> إيقاف البيع</label>
                    <label><input type="radio" name="srMode" value="0" class="form-check-input" /> فتح البيع</label>
                </div>
                <small class="text-muted">للصيانة أو الحجز الخاص - الحجوزات القائمة لا تتأثر</small>
            </div>`,
            showCancelButton: true, confirmButtonText: 'تطبيق', cancelButtonText: 'إلغاء', focusConfirm: false,
            preConfirm: () => {
                const from = document.getElementById('srFrom').value;
                const to = document.getElementById('srTo').value;
                if (!from || !to || to < from) { Swal.showValidationMessage('اختر فترة صحيحة'); return false; }
                return {
                    roomTypeId: Number(document.getElementById('srType').value), from, to,
                    stop: document.querySelector('input[name="srMode"]:checked').value === '1'
                };
            }
        });
        if (!result.isConfirmed || !result.value) return false;
        const v = result.value;
        return !!(await stopSell(v.roomTypeId, v.from, v.to, v.stop));
    }

    // الأحداث
    app.addEventListener('click', async (e) => {
        const nav = e.target.closest('[data-nav]');
        if (nav) {
            const step = Number(nav.dataset.nav);
            state.from = step === 0 ? todayIso() : addDays(state.from, step * DAYS);
            load();
            return;
        }
        if (e.target.closest('[data-tool="range"]')) {
            if (await rangeForm()) load();
            return;
        }
        const cell = e.target.closest('.pms-av-cell');
        if (cell && edit) {
            const stopped = cell.dataset.stop === 'true';
            cell.disabled = true;
            if (await stopSell(Number(cell.dataset.type), cell.dataset.date, cell.dataset.date, !stopped)) load();
            else cell.disabled = false;
        }
    });

    fromInput.addEventListener('change', () => {
        if (!fromInput.value) return;
        state.from = fromInput.value;
        load();
    });

    load();
})();
