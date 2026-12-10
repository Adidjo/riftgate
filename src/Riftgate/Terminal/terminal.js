// Terminal-Anzeige für SSH-Tabs (xterm.js in WebView2).
// Austausch mit der App über window.chrome.webview (Nachrichten als JSON):
//   App → Seite:  theme, output (Base64), paste, focus, reset
//   Seite → App:  ready, input, binary, resize, copy, paste, shortcut
'use strict';

(function () {
    const host = window.chrome && window.chrome.webview;
    const send = message => host && host.postMessage(message);

    // Farbpaletten (die 16 ANSI-Farben). Hintergrund, Schrift und Cursor kommen aus dem App-Design.
    const darkPalette = {
        black: '#0C0C0C', red: '#E5534B', green: '#4CC38A', yellow: '#E3B341',
        blue: '#6B8CFF', magenta: '#B48EFF', cyan: '#39C5CF', white: '#CCCCCC',
        brightBlack: '#767676', brightRed: '#FF7B72', brightGreen: '#7EE2A8', brightYellow: '#F2CC60',
        brightBlue: '#A5B9FF', brightMagenta: '#D2B6FF', brightCyan: '#76E3EA', brightWhite: '#F2F2F2',
    };
    const lightPalette = {
        black: '#383A42', red: '#C9372C', green: '#1E9460', yellow: '#A06C00',
        blue: '#2F5BD8', magenta: '#8A3FC4', cyan: '#0F7F8C', white: '#9A9BA3',
        brightBlack: '#5C5E66', brightRed: '#E0453A', brightGreen: '#24A86E', brightYellow: '#B7800A',
        brightBlue: '#4A74F0', brightMagenta: '#A055DE', brightCyan: '#1A97A6', brightWhite: '#383A42',
    };

    const term = new Terminal({
        fontFamily: "'Cascadia Mono', 'Cascadia Code', Consolas, 'Courier New', monospace",
        fontSize: 14,
        cursorBlink: true,
        scrollback: 5000,
        allowProposedApi: false,
        // Links aus Server-Ausgaben (OSC 8) nicht öffnen: Die Seite darf nirgendwohin navigieren
        linkHandler: { activate: () => { } },
    });
    const fit = new FitAddon.FitAddon();
    term.loadAddon(fit);
    term.open(document.getElementById('terminal'));

    // ===== Grösse =====

    /** Passt Zeilen/Spalten an die Fläche an. In einem ausgeblendeten Tab (Grösse 0) nichts tun. */
    function fitToWindow() {
        const element = document.getElementById('terminal');
        if (element.clientWidth > 0 && element.clientHeight > 0) {
            try { fit.fit(); } catch { /* Schrift noch nicht geladen: beim nächsten Mal */ }
        }
    }

    new ResizeObserver(fitToWindow).observe(document.getElementById('terminal'));

    // Erst mit geladener Schrift stimmt die Zeichenbreite: dann nochmals anpassen
    document.fonts.ready.then(fitToWindow);
    term.onResize(size => send({ type: 'resize', cols: size.cols, rows: size.rows }));

    // ===== Eingaben an die App =====

    term.onData(data => send({ type: 'input', data }));
    term.onBinary(data => send({ type: 'binary', data }));

    function copySelection() {
        if (term.hasSelection()) {
            send({ type: 'copy', text: term.getSelection() });
            term.clearSelection();
            return true;
        }
        return false;
    }

    // Tastenkürzel wie in Windows Terminal:
    //   Ctrl+C mit Markierung = kopieren (ohne Markierung geht Ctrl+C als Abbruch an den Server)
    //   Ctrl+Shift+C = kopieren, Ctrl+V / Ctrl+Shift+V = einfügen
    //   Ctrl+Tab / Ctrl+Shift+Tab = Tab in Riftgate wechseln
    term.attachCustomKeyEventHandler(event => {
        if (event.type !== 'keydown' || !event.ctrlKey || event.altKey || event.metaKey) {
            return true;
        }

        const key = event.key.toLowerCase();
        if (key === 'c' && (event.shiftKey || term.hasSelection())) {
            copySelection();
            event.preventDefault();
            return false;
        }
        if (key === 'v') {
            send({ type: 'paste' });
            event.preventDefault();
            return false;
        }
        if (event.key === 'Tab') {
            send({ type: 'shortcut', name: event.shiftKey ? 'previousTab' : 'nextTab' });
            event.preventDefault();
            return false;
        }
        return true;
    });

    // Rechtsklick: mit Markierung kopieren, sonst einfügen (wie PuTTY / Windows Terminal)
    document.addEventListener('contextmenu', event => {
        event.preventDefault();
        if (!copySelection()) {
            send({ type: 'paste' });
        }
    });

    // ===== Nachrichten von der App =====

    function decodeBase64(text) {
        const binary = atob(text);
        const bytes = new Uint8Array(binary.length);
        for (let i = 0; i < binary.length; i++) {
            bytes[i] = binary.charCodeAt(i);
        }
        return bytes;
    }

    function applyTheme(message) {
        const palette = message.dark ? darkPalette : lightPalette;
        term.options.theme = Object.assign({}, palette, {
            background: message.background,
            foreground: message.foreground,
            cursor: message.cursor,
            cursorAccent: message.background,
            selectionBackground: message.selection,
        });
        document.documentElement.style.setProperty('--terminal-background', message.background);
    }

    if (host) {
        host.addEventListener('message', event => {
            const message = event.data;
            switch (message && message.type) {
                case 'output':
                    // Bytes direkt übergeben: xterm.js setzt UTF-8 selbst zusammen (auch über Paketgrenzen)
                    term.write(decodeBase64(message.data));
                    break;
                case 'paste':
                    // paste() beachtet den "Bracketed Paste"-Modus der Shell
                    if (message.text) {
                        term.paste(message.text);
                    }
                    term.focus();
                    break;
                case 'theme':
                    applyTheme(message);
                    break;
                case 'focus':
                    term.focus();
                    break;
                case 'reset':
                    term.reset();
                    break;
            }
        });
    }

    // Startgrösse ermitteln und der App melden, dass die Seite bereit ist
    fitToWindow();
    send({ type: 'ready', cols: term.cols, rows: term.rows });
})();
