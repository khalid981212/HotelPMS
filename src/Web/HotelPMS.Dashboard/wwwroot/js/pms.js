// سياق اللوحة (الفندق الحالي + الصلاحية) + أدوات مشتركة + تنبيهات اليوم واختيار الفندق
import { apiClient, eventBus, EVENTS, notify } from '/js/api/index.js';

const body = document.body;

// السياق
export const pms = {
    propertyId: Number(body.dataset.propertyId) || null,
    isAdmin: body.dataset.isAdmin === 'true',
    isManager: body.dataset.isManager === 'true',
    userId: body.dataset.userId || null,
    property: null, // { id, name, currencyCode } بعد التحميل

    // مسارات الخدمات للفندق الحالي
    fd: (path = '') => `/frontdesk/${pms.propertyId}/${path}`.replace(/\/$/, ''),
    hk: (path = '') => `/housekeeping/${pms.propertyId}/${path}`.replace(/\/$/, '')
};

// أدوات
export const esc = (s) => String(s ?? '').replace(/[&<>"']/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));

const dayFmt = new Intl.DateTimeFormat('ar', { weekday: 'short', day: 'numeric', month: 'short', numberingSystem: 'latn' });
const timeFmt = new Intl.DateTimeFormat('ar', { hour: '2-digit', minute: '2-digit', numberingSystem: 'latn' });

// تاريخ بلا وقت (DateOnly) من الخدمات: "2026-12-20"
export const fmtDay = (d) => (d ? dayFmt.format(new Date(`${d}T12:00:00`)) : '—');
export const fmtTime = (d) => (d ? timeFmt.format(new Date(d)) : '—');
export const nights = (from, to) => Math.round((new Date(`${to}T12:00:00`) - new Date(`${from}T12:00:00`)) / 864e5);
export const todayIso = () => new Date().toISOString().slice(0, 10);

export const money = (amount, currency) => {
    const n = Number(amount || 0).toLocaleString('en', { maximumFractionDigits: 2 });
    return `<span dir="ltr">${n}</span> ${esc(currency || pms.property?.currencyCode || '')}`;
};

// حالات الحجز (نفس ثوابت خدمة الحجوزات)
export const RES_STATUS = {
    1: { name: 'بانتظار الدفع', css: 'warning' },
    2: { name: 'مؤكد', css: 'success' },
    3: { name: 'ملغى', css: 'muted' },
    4: { name: 'منتهي', css: 'muted' },
    5: { name: 'مقيم', css: 'info' },
    6: { name: 'غادر', css: 'dark' },
    7: { name: 'لم يحضر', css: 'danger' }
};

// نص عادي من فريق المنصة: الأسطر الفارغة فقرات والروابط تُفعَّل (بعد التهريب)
export const richText = (text) => esc(text ?? '')
    .split(/\n{2,}/)
    .map((p) => `<p>${p.replace(/\n/g, '<br>').replace(/https?:\/\/[^\s<]+[^\s<.,،)]/g, (u) => `<a href="${u}" target="_blank" rel="noopener">${u}</a>`)}</p>`)
    .join('');

export const pill = (text, css = 'muted', icon = '') => `<span class="pms-pill ${css}">${icon ? `<i class="${icon}"></i>` : ''}${esc(text)}</span>`;

export const emptyState = (icon, title, text = '') => `
    <div class="pms-empty"><i class="${icon}"></i><b>${esc(title)}</b>${text ? `<small>${esc(text)}</small>` : ''}</div>`;

export const skeleton = (rows = 4) => `<div class="pms-skeleton">${'<span></span>'.repeat(rows)}</div>`;

// تنفيذ عملية مع رسالة نجاح/فشل موحّدة
export async function run(task, successMessage) {
    try {
        const result = await task();
        const msg = successMessage ?? result?.message;
        if (msg) notify.success(msg);
        return result ?? true;
    } catch (err) {
        if (err?.message !== 'CANCELLED') notify.fromApiError(err);
        return null;
    }
}

// قراءة آمنة لا تُسقط الصفحة (للأجزاء الاختيارية كحالة التنظيف)
export async function tryGet(url, params) {
    try {
        const { data } = await apiClient.get(url, { params });
        return data;
    } catch {
        return null;
    }
}

// الجلسة
eventBus.on(EVENTS.AUTH_UNAUTHORIZED, () => {
    location.href = `/Account/Login?returnUrl=${encodeURIComponent(location.pathname + location.search)}`;
});

// الفندق الحالي
async function loadProperty() {
    const switcher = document.getElementById('propertySwitch');

    // مدير المنصة: كل الفنادق · الموظف: فندقه فقط (نفس النقطة تعيد فندقه)
    const list = await tryGet('/properties/admin', { pageSize: 100 });
    const items = list?.items ?? [];

    if (switcher) {
        const selected = switcher.dataset.selected;
        switcher.insertAdjacentHTML('beforeend', items.map((p) =>
            `<option value="${p.id}" ${String(p.id) === selected ? 'selected' : ''}>${esc(p.name)}${p.city ? ` - ${esc(p.city)}` : ''}</option>`).join(''));
        switcher.addEventListener('change', () => switcher.form.submit());
    }

    const current = items.find((p) => p.id === pms.propertyId);
    if (current) {
        pms.property = { id: current.id, name: current.name, currencyCode: current.currencyCode };
        document.querySelectorAll('[data-property-name]').forEach((el) => { el.textContent = current.name; });
    }

    document.dispatchEvent(new CustomEvent('pms:property', { detail: pms.property }));
}

// تنبيهات اليوم
async function loadAlerts() {
    if (!pms.propertyId) return;

    const [arrivals, dueOut, dirty] = await Promise.all([
        tryGet(pms.fd('arrivals')),
        tryGet(pms.fd('in-house'), { dueOut: true }),
        tryGet(pms.hk('rooms'), { cleanStatus: 2 })
    ]);

    const waiting = (arrivals ?? []).filter((a) => a.canCheckIn).length;
    const unpaid = (arrivals ?? []).filter((a) => a.reservationStatus === 1).length;
    const leaving = (dueOut ?? []).length;
    const dirtyCount = (dirty ?? []).length;

    const items = [
        waiting && { href: '/FrontDesk/Arrivals', icon: 'fa-solid fa-person-walking-luggage', title: `${waiting} ${waiting === 1 ? 'ضيف ينتظر' : 'ضيوف ينتظرون'} تسجيل الدخول`, sub: 'الواصلون اليوم' },
        unpaid && { href: '/FrontDesk/Arrivals', icon: 'fa-solid fa-hourglass-half', title: `${unpaid} ${unpaid === 1 ? 'حجز' : 'حجوزات'} بانتظار الدفع`, sub: 'تُلغى تلقائياً بعد انتهاء المهلة' },
        leaving && { href: '/FrontDesk/InHouse?dueOut=true', icon: 'fa-solid fa-door-open', title: `${leaving} ${leaving === 1 ? 'مغادرة' : 'مغادرات'} اليوم`, sub: 'سجّل الخروج بعد تحصيل الرصيد' },
        dirtyCount && { href: '/Housekeeping', icon: 'fa-solid fa-broom', title: `${dirtyCount} ${dirtyCount === 1 ? 'غرفة تحتاج' : 'غرف تحتاج'} تنظيفاً`, sub: 'التدبير المنزلي' }
    ].filter(Boolean);

    const list = document.getElementById('notifList');
    const dot = document.getElementById('notifDot');
    if (items.length && list) {
        list.innerHTML = items.map((i) => `
            <li><a href="${i.href}" class="unread">
                <span class="dd-ic"><i class="${i.icon}"></i></span>
                <span><b>${esc(i.title)}</b><small>${esc(i.sub)}</small></span>
            </a></li>`).join('');
        dot.textContent = items.length;
        dot.classList.remove('d-none');
    }

    const badge = document.querySelector('[data-count="arrivals"]');
    if (badge && waiting) { badge.textContent = waiting; badge.classList.remove('d-none'); }

    const hkBadge = document.querySelector('[data-count="housekeeping"]');
    if (hkBadge && dirtyCount) { hkBadge.textContent = dirtyCount; hkBadge.classList.remove('d-none'); }
}

// شارة الدعم: للفريق التذاكر بانتظاره · للفندق ردود الدعم بانتظاره
async function loadSupportBadge() {
    const badge = document.querySelector('[data-count="support"]');
    if (!badge) return;
    try {
        const count = pms.isAdmin
            ? (await apiClient.get('/support/tickets/stats')).data?.open
            : (await apiClient.get('/support/tickets', { params: { status: 2, pageSize: 1 } })).data?.totalCount;
        if (count) { badge.textContent = count; badge.classList.remove('d-none'); }
    } catch { /* غير حرجة */ }
}

// إعلانات المنصة (موظفو الفنادق): عدد غير المقروء + المهم يظهر في نافذة حتى يؤكده الموظف
export const ANNOUNCEMENT_ICONS = { 1: 'fas fa-newspaper', 2: 'fas fa-wand-magic-sparkles', 3: 'fas fa-screwdriver-wrench', 4: 'fas fa-scale-balanced', 5: 'fas fa-lightbulb' };

export function setAnnouncementsBadge(count) {
    const badge = document.querySelector('[data-count="announcements"]');
    if (!badge) return;
    badge.textContent = count || '';
    badge.classList.toggle('d-none', !count);
}

async function loadAnnouncements() {
    if (pms.isAdmin || !pms.propertyId || !document.querySelector('[data-count="announcements"]')) return;
    let data;
    try {
        data = (await apiClient.get('/announcements/mine')).data;
    } catch {
        return;
    }
    setAnnouncementsBadge(data?.unread);
    if (!window.Swal || !data?.pendingAck?.length) return;

    for (const a of data.pendingAck) {
        const result = await Swal.fire({
            title: esc(a.title),
            html: `<div class="an-modal">
                <span class="an-cat"><i class="${ANNOUNCEMENT_ICONS[a.category] ?? 'fas fa-bullhorn'}"></i> إعلان مهم من المنصة · ${esc(a.categoryName)}</span>
                <div class="an-body">${richText(a.body)}</div>
                ${a.linkUrl ? `<a class="an-link" href="${esc(a.linkUrl)}" target="_blank" rel="noopener">${esc(a.linkText || 'اعرف المزيد')} <i class="fas fa-arrow-left"></i></a>` : ''}
            </div>`,
            width: 620,
            confirmButtonText: 'قرأت وفهمت',
            showCancelButton: true,
            cancelButtonText: 'لاحقاً',
            allowOutsideClick: false
        });
        if (!result.isConfirmed) break;
        try {
            await apiClient.post(`/announcements/${a.id}/acknowledge`);
            if (!a.isRead) setAnnouncementsBadge(Math.max(0, --data.unread));
        } catch (err) {
            notify.fromApiError(err);
            break;
        }
    }
}

// نبضة الحضور: «متصل الآن» والصفحة المفتوحة في مراقبة الفريق (كل دقيقة والصفحة ظاهرة فقط)
function heartbeat() {
    if (document.visibilityState !== 'visible') return;
    const page = `${document.title.split('|')[0].trim()} · ${location.pathname}`;
    apiClient.post('/account/heartbeat', { page }).catch(() => { /* غير حرجة */ });
}

loadProperty();
loadAlerts();
loadSupportBadge();
loadAnnouncements();
heartbeat();
setInterval(heartbeat, 60_000);
document.addEventListener('visibilitychange', heartbeat);

// الترقيم (PagedResult من مكتبة api)
// <nav data-pager> ... ثم: container.addEventListener('click', e => e.target.closest('[data-page]'))
export function pager(paged) {
    if (!paged || paged.totalPages <= 1) return paged?.totalCount ? `<div class="pms-pager"><small>${paged.totalCount} نتيجة</small></div>` : '';
    const btn = (p, label = p, disabled = false, active = false) =>
        `<button type="button" class="${active ? 'active' : ''}" ${disabled ? 'disabled' : `data-page="${p}"`}>${label}</button>`;

    return `
        <div class="pms-pager">
            <small>عرض ${paged.from}-${paged.to} من ${paged.totalCount}</small>
            <div>
                ${btn(paged.page - 1, '<i class="fas fa-chevron-right"></i>', !paged.hasPrevious)}
                ${paged.getPageNumbers().map((p) => (p === '...' ? '<span>…</span>' : btn(p, p, false, p === paged.page))).join('')}
                ${btn(paged.page + 1, '<i class="fas fa-chevron-left"></i>', !paged.hasNext)}
            </div>
        </div>`;
}
