const Swal = globalThis.Swal;

const Toast = Swal?.mixin({
    toast: true,
    position: 'top-end',
    showConfirmButton: false,
    timer: 3000,
    timerProgressBar: true,
    didOpen: (toast) => {
        toast.addEventListener('mouseenter', Swal.stopTimer);
        toast.addEventListener('mouseleave', Swal.resumeTimer);
    }
});

export const notify = {
    success(msg) {
        if (Toast) Toast.fire({ icon: 'success', title: msg });
        else console.log('OK:', msg);
    },

    error(msg) {
        if (Toast) Toast.fire({ icon: 'error', title: msg, timer: 5000 });
        else console.error('ERR:', msg);
    },

    warning(msg) {
        if (Toast) Toast.fire({ icon: 'warning', title: msg });
        else console.warn('WARN:', msg);
    },

    info(msg) {
        if (Toast) Toast.fire({ icon: 'info', title: msg });
        else console.info('INFO:', msg);
    },

    async confirm({
        title = 'هل أنت متأكد؟',
        text = '',
        confirmText = 'نعم',
        cancelText = 'إلغاء'
    } = {}) {
        if (!Swal) return confirm(title);
        const result = await Swal.fire({
            title,
            text,
            icon: 'warning',
            showCancelButton: true,
            confirmButtonText: confirmText,
            cancelButtonText: cancelText,
            confirmButtonColor: '#dc2626'
        });
        return result.isConfirmed;
    },

    loading(msg = 'جاري المعالجة...') {
        Swal?.fire({
            title: msg,
            allowOutsideClick: false,
            didOpen: () => Swal.showLoading()
        });
    },

    close() {
        Swal?.close();
    },

    fromApiError(error) {
        const msg = error?.message || 'حدث خطأ';

        if (error?.isValidation?.() && Object.keys(error.errors || {}).length && Swal) {
            const fieldList = Object.entries(error.errors)
                .map(([field, msgs]) => {
                    const m = Array.isArray(msgs) ? msgs[0] : msgs;
                    return `<li><strong>${field}:</strong> ${m}</li>`;
                })
                .join('');
            Swal.fire({
                icon: 'error',
                title: msg,
                html: `<ul style="text-align:right;direction:rtl">${fieldList}</ul>`
            });
        } else {
            this.error(msg);
        }
    }
};
