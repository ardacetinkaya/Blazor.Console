export function attach(root, terminal, names, limit) {
    const input = root.querySelector("textarea");
    const log = root.querySelector(".bcl-log");
    const menu = root.querySelector("select");
    const message = root.querySelector(".bcl-message");
    const history = [];
    let index = 0, draft = "", pending = false, follow = true;

    function resize() {
        input.style.height = "auto";
        input.style.height = input.scrollHeight + "px";
    }

    function replace(value) {
        input.value = value;
        input.focus();
        input.setSelectionRange(value.length, value.length);
        resize();
    }

    function recall(position) {
        if (pending || position < 0 || position > history.length) return;
        if (index === history.length) draft = input.value;
        index = position;
        replace(history[index] ?? draft);
    }

    function remember(value) {
        if (!menu || history.at(-1) === value) return;
        history.push(value);
        if (history.length > limit) history.shift();
        menu.options.length = 1;
        history.forEach((item, i) => menu.add(new Option(item.replaceAll("\n", " ↵ "), String(i)), 1));
        menu.add(new Option("Forget history", "forget"));
    }

    menu?.addEventListener("change", () => {
        if (menu.value === "forget") {
            history.length = index = 0;
            draft = "";
            menu.options.length = 1;
        } else if (menu.value) recall(Number(menu.value));
        menu.selectedIndex = 0;
    });

    async function run() {
        const value = input.value;
        if (pending || !value.trim()) return;
        if (new TextEncoder().encode(value).length > 8192) {
            message.textContent = "Input exceeds 8 KiB. Split it into smaller batches.";
            return;
        }
        pending = input.readOnly = follow = true;
        message.textContent = "";
        remember(value);
        index = history.length;
        replace("");
        try {
            await terminal.invokeMethodAsync("Run", value);
        } catch {
            replace(value);
            message.textContent = "Connection lost. Verify results before retrying.";
        } finally {
            pending = input.readOnly = false;
            if (root.isConnected) input.focus();
        }
    }

    input.addEventListener("input", () => {
        index = history.length;
        message.textContent = "";
        resize();
    });

    root.addEventListener("keydown", event => {
        if (event.isComposing) return;
        const key = event.key;
        if (event.ctrlKey && key === "c" && !window.getSelection().toString()
            && input.selectionStart === input.selectionEnd && pending) {
            root.querySelector(".bcl-stop")?.click();
            return;
        }
        if (event.target !== input || pending || event.shiftKey || event.ctrlKey || event.metaKey || event.altKey) return;
        const before = input.value.slice(0, input.selectionStart);
        const after = input.value.slice(input.selectionEnd);
        if (key === "Enter") {
            event.preventDefault();
            if (!event.repeat) run();
        } else if (key === "Escape") {
            index = history.length;
            replace("");
        } else if (input.selectionStart === input.selectionEnd) {
            if (key === "ArrowUp" && !before.includes("\n") && index > 0) {
                event.preventDefault();
                recall(index - 1);
            } else if (key === "ArrowDown" && !after.includes("\n") && index < history.length) {
                event.preventDefault();
                recall(index + 1);
            } else if (key === "Tab") {
                const prefix = before.split("\n").at(-1);
                if (!prefix || /\s/.test(prefix) || /^\S/.test(after)) return;
                const matches = names.filter(name => name.startsWith(prefix));
                if (matches.length === 1) {
                    event.preventDefault();
                    input.setRangeText(matches[0].slice(prefix.length) + " ", input.selectionStart, input.selectionEnd, "end");
                    resize();
                } else message.textContent = matches.join("  ");
            }
        }
    });

    root.addEventListener("click", async event => {
        if (event.target.matches(".bcl-run")) run();
        if (event.target.matches(".bcl-copy")) {
            try {
                await navigator.clipboard.writeText(log.innerText);
                message.textContent = "Output copied";
            } catch {
                const range = document.createRange();
                range.selectNodeContents(log);
                window.getSelection().removeAllRanges();
                window.getSelection().addRange(range);
                message.textContent = "Output selected. Press Ctrl/Cmd+C.";
            }
        }
    });

    log.addEventListener("scroll", () => {
        follow = log.scrollHeight - log.clientHeight - log.scrollTop < 24;
    });
    new MutationObserver(() => {
        if (follow) log.scrollTop = log.scrollHeight;
    }).observe(log, { childList: true, subtree: true, characterData: true });
}

export function setInput(root, text) {
    const input = root.querySelector("textarea");
    if (input.readOnly) return;
    input.value = text;
    input.dispatchEvent(new Event("input"));
    input.focus();
}
