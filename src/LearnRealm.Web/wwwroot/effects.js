window.learnRealmEffects = (() => {
    let soundEnabled = false;
    let audioContext;

    function play(kind) {
        if (!soundEnabled || !window.AudioContext) {
            return;
        }

        audioContext ??= new AudioContext();
        const sounds = {
            pop: { notes: [720], spacing: 0.06, duration: 0.11, volume: 0.08 },
            correct: { notes: [659.25, 783.99, 987.77], spacing: 0.08, duration: 0.2, volume: 0.1 },
            wrong: { notes: [392, 330], spacing: 0.12, duration: 0.18, volume: 0.08 },
            win: { notes: [523.25, 659.25, 783.99, 1046.5], spacing: 0.1, duration: 0.28, volume: 0.11 },
            "level-up": { notes: [523.25, 659.25, 783.99, 1046.5, 1318.5], spacing: 0.12, duration: 0.3, volume: 0.12 }
        };
        const sound = sounds[kind] ?? sounds.pop;
        const start = audioContext.currentTime;
        for (const [index, frequency] of sound.notes.entries()) {
            const noteStart = start + index * sound.spacing;
            const oscillator = audioContext.createOscillator();
            const gain = audioContext.createGain();
            oscillator.type = kind === "wrong" ? "triangle" : "sine";
            oscillator.frequency.value = frequency;
            gain.gain.setValueAtTime(0.0001, noteStart);
            gain.gain.exponentialRampToValueAtTime(sound.volume, noteStart + 0.02);
            gain.gain.exponentialRampToValueAtTime(0.0001, noteStart + sound.duration);
            oscillator.connect(gain);
            gain.connect(audioContext.destination);
            oscillator.start(noteStart);
            oscillator.stop(noteStart + sound.duration + 0.01);
        }
    }

    function init3dTilt() {
        const reduced = window.matchMedia?.("(prefers-reduced-motion: reduce)").matches;
        const finePointer = window.matchMedia?.("(pointer: fine)").matches;
        if (reduced || !finePointer || document.documentElement.dataset.lr3dReady) {
            return;
        }
        document.documentElement.dataset.lr3dReady = "true";

        const selector = [
            ".player-experience .stat-card",
            ".player-experience .world-card:not([aria-disabled='true'])",
            ".player-experience .feature-card",
            ".player-experience .shop-card",
            ".player-experience .duel-lobby-grid .panel",
            ".player-experience .level-panel",
            ".player-experience .daily-goal-panel",
            ".player-experience .realm-card",
            ".player-experience .login-realm-card",
            ".player-experience .hero-art",
            ".player-experience .login-realm-scene"
        ].join(", ");

        let activeEl = null;
        let rafId = 0;
        let lastX = 0;
        let lastY = 0;

        function clearTilt(el) {
            if (!el) return;
            el.classList.remove("is-tilting");
            el.style.removeProperty("--rx");
            el.style.removeProperty("--ry");
            el.style.removeProperty("--gx");
            el.style.removeProperty("--gy");
        }

        function updateTilt() {
            rafId = 0;
            if (!activeEl) return;
            const rect = activeEl.getBoundingClientRect();
            if (rect.width === 0 || rect.height === 0) return;
            const px = Math.max(0, Math.min(1, (lastX - rect.left) / rect.width));
            const py = Math.max(0, Math.min(1, (lastY - rect.top) / rect.height));
            const isScene = activeEl.classList.contains("hero-art") || activeEl.classList.contains("login-realm-scene");
            const maxTilt = isScene ? 6 : 9;
            const rx = ((0.5 - py) * 2 * maxTilt).toFixed(2);
            const ry = ((px - 0.5) * 2 * maxTilt).toFixed(2);
            activeEl.style.setProperty("--rx", `${rx}deg`);
            activeEl.style.setProperty("--ry", `${ry}deg`);
            activeEl.style.setProperty("--gx", `${(px * 100).toFixed(1)}%`);
            activeEl.style.setProperty("--gy", `${(py * 100).toFixed(1)}%`);
        }

        document.addEventListener("pointermove", (event) => {
            const target = event.target instanceof Element ? event.target.closest(selector) : null;
            if (target !== activeEl) {
                clearTilt(activeEl);
                activeEl = target;
                if (activeEl) {
                    activeEl.classList.add("is-tilting");
                }
            }
            if (!activeEl) return;
            lastX = event.clientX;
            lastY = event.clientY;
            if (!rafId) {
                rafId = requestAnimationFrame(updateTilt);
            }
        }, { passive: true });

        document.addEventListener("pointerout", (event) => {
            if (activeEl && !event.relatedTarget) {
                clearTilt(activeEl);
                activeEl = null;
            }
        }, { passive: true });
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", init3dTilt);
    } else {
        init3dTilt();
    }

    return {
        setSoundEnabled(enabled) {
            soundEnabled = enabled;
            if (enabled && window.AudioContext) {
                audioContext ??= new AudioContext();
                void audioContext.resume();
            }
        },
        play
    };
})();
