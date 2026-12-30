export const EVENTS = {
    AUTH_LOGOUT: 'auth:logout',
    AUTH_UNAUTHORIZED: 'auth:unauthorized',
    SERVER_ERROR: 'error:server',
    NETWORK_ERROR: 'error:network',
    VALIDATION_ERROR: 'error:validation',
    CART_UPDATED: 'cart:updated'
};

class EventBus {
    #listeners = new Map();

    on(event, handler) {
        if (!this.#listeners.has(event)) this.#listeners.set(event, new Set());
        this.#listeners.get(event).add(handler);
        return () => this.off(event, handler);
    }

    off(event, handler) {
        this.#listeners.get(event)?.delete(handler);
    }

    emit(event, payload) {
        this.#listeners.get(event)?.forEach((fn) => {
            try {
                fn(payload);
            } catch (err) {
                console.error(`[EventBus] handler for "${event}" threw:`, err);
            }
        });
    }

    clear(event) {
        if (event) this.#listeners.delete(event);
        else this.#listeners.clear();
    }
}

export const eventBus = new EventBus();
