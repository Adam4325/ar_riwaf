/**
 * Jadwal shalat realtime (Aladhan) + bunyi adzan saat masuk waktu.
 */
(function (global) {
    const PRAYERS = [
        { key: 'Fajr', id: 'subuh', label: 'Subuh' },
        { key: 'Dhuhr', id: 'dzuhur', label: 'Dzuhur' },
        { key: 'Asr', id: 'ashar', label: 'Ashar' },
        { key: 'Maghrib', id: 'maghrib', label: 'Maghrib' },
        { key: 'Isha', id: 'isya', label: 'Isya' }
    ];

    function pad(n) { return String(n).padStart(2, '0'); }

    function todayKey() {
        const d = new Date();
        return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
    }

    function parseHm(hm) {
        const [h, m] = (hm || '00:00').split(':').map(Number);
        const d = new Date();
        d.setHours(h, m, 0, 0);
        return d;
    }

    function formatHm(d) {
        return `${pad(d.getHours())}:${pad(d.getMinutes())}`;
    }

    function formatCountdown(ms) {
        if (ms < 0) ms = 0;
        const total = Math.floor(ms / 1000);
        const h = Math.floor(total / 3600);
        const m = Math.floor((total % 3600) / 60);
        const s = total % 60;
        return h > 0
            ? `${pad(h)}:${pad(m)}:${pad(s)}`
            : `${pad(m)}:${pad(s)}`;
    }

    function createBeepFallback() {
        const Ctx = window.AudioContext || window.webkitAudioContext;
        if (!Ctx) return null;
        const ctx = new Ctx();
        return async function playBeep() {
            if (ctx.state === 'suspended') await ctx.resume();
            const notes = [523.25, 659.25, 783.99, 659.25, 523.25];
            let t = ctx.currentTime;
            notes.forEach((freq, i) => {
                const o = ctx.createOscillator();
                const g = ctx.createGain();
                o.type = 'sine';
                o.frequency.value = freq;
                g.gain.setValueAtTime(0.0001, t);
                g.gain.exponentialRampToValueAtTime(0.2, t + 0.05);
                g.gain.exponentialRampToValueAtTime(0.0001, t + 0.55);
                o.connect(g);
                g.connect(ctx.destination);
                o.start(t);
                o.stop(t + 0.6);
                t += 0.45;
            });
        };
    }

    function PrayerAdzan(options) {
        this.city = options.city || 'Jakarta';
        this.country = options.country || 'Indonesia';
        this.adzanUrl = options.adzanUrl || '/sounds/adzan.mp3';
        this.storageKey = options.storageKey || 'alriwaf_adzan_sound';
        this.onUpdate = options.onUpdate || function () {};
        this.onAdzan = options.onAdzan || function () {};
        this.timings = null;
        this.soundEnabled = localStorage.getItem(this.storageKey) === '1';
        this._played = JSON.parse(localStorage.getItem(this.storageKey + '_played') || '{}');
        this._audio = new Audio(this.adzanUrl);
        this._audio.preload = 'auto';
        this._beep = createBeepFallback();
        this._timer = null;
        this._fetchTimer = null;

        // Jadwal awal dari server-render (hindari "Memuat jadwal..." lama)
        if (options.initialTimings && typeof options.initialTimings === 'object') {
            this.timings = {};
            PRAYERS.forEach(p => {
                const v = options.initialTimings[p.id];
                this.timings[p.id] = (v && String(v).substring(0, 5)) || '--:--';
            });
        }
    }

    PrayerAdzan.prototype.enableSound = async function () {
        this.soundEnabled = true;
        localStorage.setItem(this.storageKey, '1');
        try {
            this._audio.currentTime = 0;
            await this._audio.play();
            this._audio.pause();
            this._audio.currentTime = 0;
        } catch (_) {
            if (this._beep) await this._beep();
        }
        this.onUpdate(this.getState());
    };

    PrayerAdzan.prototype.disableSound = function () {
        this.soundEnabled = false;
        localStorage.setItem(this.storageKey, '0');
        this._audio.pause();
        this.onUpdate(this.getState());
    };

    PrayerAdzan.prototype.toggleSound = async function () {
        if (this.soundEnabled) this.disableSound();
        else await this.enableSound();
    };

    PrayerAdzan.prototype.fetchTimes = async function () {
        const localUrl = `/api/prayer-times?city=${encodeURIComponent(this.city)}&country=${encodeURIComponent(this.country)}&_=${Date.now()}`;
        let timingsMap = null;

        try {
            const response = await fetch(localUrl, { cache: 'no-store' });
            if (response.ok) {
                const data = await response.json();
                const t = data.timings || {};
                timingsMap = {
                    subuh: t.subuh,
                    dzuhur: t.dzuhur,
                    ashar: t.ashar,
                    maghrib: t.maghrib,
                    isya: t.isya
                };
            }
        } catch (_) { /* fallback below */ }

        // Fallback langsung ke Aladhan jika proxy gagal
        if (!timingsMap) {
            try {
                const url = `https://api.aladhan.com/v1/timingsByCity?city=${encodeURIComponent(this.city)}&country=${encodeURIComponent(this.country)}&method=11`;
                const response = await fetch(url);
                const data = await response.json();
                const t = data.data.timings;
                timingsMap = {};
                PRAYERS.forEach(p => {
                    timingsMap[p.id] = (t[p.key] || '').substring(0, 5);
                });
            } catch (_) {
                this.onUpdate(this.getState());
                throw new Error('Gagal memuat jadwal shalat');
            }
        }

        this.timings = {};
        PRAYERS.forEach(p => {
            this.timings[p.id] = (timingsMap[p.id] || '--:--').substring(0, 5);
        });
        this.onUpdate(this.getState());
    };

    PrayerAdzan.prototype._markPlayed = function (id) {
        const day = todayKey();
        if (!this._played[day]) this._played[day] = {};
        this._played[day][id] = true;
        // keep only today
        this._played = { [day]: this._played[day] };
        localStorage.setItem(this.storageKey + '_played', JSON.stringify(this._played));
    };

    PrayerAdzan.prototype._wasPlayed = function (id) {
        const day = todayKey();
        return !!(this._played[day] && this._played[day][id]);
    };

    PrayerAdzan.prototype._playAdzan = async function (prayer) {
        this._markPlayed(prayer.id);
        this.onAdzan(prayer);
        if (!this.soundEnabled) return;
        try {
            this._audio.currentTime = 0;
            await this._audio.play();
        } catch (_) {
            if (this._beep) await this._beep();
        }
    };

    PrayerAdzan.prototype.getState = function () {
        const now = new Date();
        const nowHm = formatHm(now);
        let next = null;
        let current = null;
        const list = PRAYERS.map(p => {
            const time = this.timings ? this.timings[p.id] : '--:--';
            const at = this.timings ? parseHm(time) : null;
            return { ...p, time, at };
        });

        for (const p of list) {
            if (!p.at) continue;
            if (formatHm(p.at) === nowHm) current = p;
            if (!next && p.at > now) next = p;
        }
        if (!next && list[0]?.at) {
            // next is tomorrow's Subuh
            const tmr = new Date(list[0].at);
            tmr.setDate(tmr.getDate() + 1);
            next = { ...list[0], at: tmr, time: list[0].time };
        }

        return {
            timings: this.timings,
            prayers: list,
            now,
            nowHm,
            next,
            current,
            countdown: next?.at ? formatCountdown(next.at - now) : '--:--',
            soundEnabled: this.soundEnabled
        };
    };

    PrayerAdzan.prototype._tick = function () {
        const state = this.getState();
        if (state.current && !this._wasPlayed(state.current.id)) {
            this._playAdzan(state.current);
        }
        this.onUpdate(state);
    };

    PrayerAdzan.prototype.start = async function () {
        if (this.timings) this.onUpdate(this.getState());
        try {
            await this.fetchTimes();
        } catch (_) {
            if (!this.timings) throw _;
        }
        this._tick();
        this._timer = setInterval(() => this._tick(), 1000);
        this._fetchTimer = setInterval(() => this.fetchTimes().catch(() => {}), 60 * 60 * 1000);
    };

    PrayerAdzan.prototype.stop = function () {
        if (this._timer) clearInterval(this._timer);
        if (this._fetchTimer) clearInterval(this._fetchTimer);
    };

    PrayerAdzan.PRAYERS = PRAYERS;
    global.PrayerAdzan = PrayerAdzan;
})(window);
