const LEVELS = { DEBUG: 0, INFO: 1, WARN: 2, ERROR: 3, SILENT: 4 };

class Logger {
    #level = LEVELS.INFO;
    #remoteEndpoint = null;

    configure({ level, remoteEndpoint } = {}) {
        if (level !== undefined) {
            this.#level = typeof level === 'string' ? LEVELS[level] ?? this.#level : level;
        }
        if (remoteEndpoint !== undefined) this.#remoteEndpoint = remoteEndpoint;
    }

    #log(level, levelName, color, message, meta) {
        if (level < this.#level) return;

        const time = new Date().toISOString().slice(11, 23);
        const prefix = `%c[${time}] [${levelName}]`;
        const style = `color:${color};font-weight:bold`;

        if (meta !== undefined) console.log(prefix, style, message, meta);
        else console.log(prefix, style, message);

        // إرسال الأخطاء للسيرفر فقط
        if (level >= LEVELS.ERROR && this.#remoteEndpoint) {
            this.#sendRemote({ level: levelName, message, meta, time });
        }
    }

    #sendRemote(entry) {
        try {
            fetch(this.#remoteEndpoint, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({
                    ...entry,
                    url: window.location.href,
                    userAgent: navigator.userAgent,
                }),
                keepalive: true, // يصل حتى لو المستخدم أغلق الصفحة
            }).catch(() => { });
        } catch { }
    }

    debug(msg, meta) { this.#log(LEVELS.DEBUG, 'DEBUG', '#888', msg, meta); }
    info(msg, meta) { this.#log(LEVELS.INFO, 'INFO', '#0ea5e9', msg, meta); }
    warn(msg, meta) { this.#log(LEVELS.WARN, 'WARN', '#f59e0b', msg, meta); }
    error(msg, meta) { this.#log(LEVELS.ERROR, 'ERROR', '#dc2626', msg, meta); }
}

export const logger = new Logger();
