const help = document.getElementById("tro-giup");
document.addEventListener("keydown", event => {
    if (event.key !== "F3" || event.ctrlKey || event.altKey || event.metaKey) return;
    const link = document.querySelector("[data-tra-cuu-shortcut]");
    if (!link) return;
    event.preventDefault();
    const form = document.querySelector("[data-tra-cuu-form]");
    if (form) form.requestSubmit();
    else link.click();
});

if (help) {
    document.addEventListener("keydown", event => {
        if (event.key === "F1") {
            event.preventDefault();
            help.open = true;
            help.querySelector("summary")?.focus();
        }
    });
}

const scanForm = document.querySelector("[data-quet-huy-phieu]");
scanForm?.addEventListener("submit", event => {
    if (!window.confirm("Chạy quét và hủy các phiếu đặt chỗ đã quá hạn?")) {
        event.preventDefault();
    }
});

const notice = document.getElementById("thong-bao");
if (notice) window.setTimeout(() => notice.remove(), 5000);
