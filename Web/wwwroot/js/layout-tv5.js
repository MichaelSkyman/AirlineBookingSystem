const help = document.getElementById("tro-giup");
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
