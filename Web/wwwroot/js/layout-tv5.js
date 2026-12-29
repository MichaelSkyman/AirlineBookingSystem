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
if (notice) window.setTimeout(() => notice.remove(), 3000);

// Phím tắt chung theo SRS 3.1 cho biểu mẫu nhập liệu, trừ đăng nhập, ô tìm phiếu và BM1 (tự xử lý phím).
const nutChinh = "button[type='submit']:is(.btn-primary, .btn-success)";
const formNhap = document.body.dataset.appPage === "XacThuc" || document.getElementById("bm1-form")
    ? null
    : [...document.querySelectorAll("main form[method='post' i]")].find(form => {
        const nut = form.querySelector(nutChinh);
        return nut && !nut.textContent.trim().startsWith("Tìm") && (layCacTruong(form).length > 0 || form.dataset.tv4Form === "review");
    });

function layCacTruong(form) {
    return [...form.querySelectorAll("input, select, textarea")].filter(truong =>
        truong.type !== "hidden" && !truong.disabled && !truong.readOnly && truong.offsetParent !== null);
}

const giaTriTruong = truong => truong.type === "checkbox" || truong.type === "radio" ? truong.checked : truong.value;
// Gồm cả trường đang ẩn hoặc khóa, vì chúng có thể mở ra sau khi đổi số khách hoặc phương thức thanh toán.
const giaTriBanDau = new Map(formNhap
    ? [...formNhap.querySelectorAll("input:not([type='hidden']), select, textarea")].map(truong => [truong, giaTriTruong(truong)])
    : []);
const daThayDoi = () => [...giaTriBanDau].some(([truong, giaTri]) => giaTriTruong(truong) !== giaTri);

if (formNhap) {
    // Bấm vào vùng trống trong biểu mẫu vẫn tính là đang thao tác biểu mẫu.
    formNhap.tabIndex = -1;
    // Màn xác nhận chưa có ô nào được chọn. Đặt focus vào khung biểu mẫu, không đặt vào nút lưu.
    if (formNhap.dataset.tv4Form === "review" && document.activeElement === document.body
        && !document.querySelector(".validation-summary-errors")) {
        formNhap.focus({ preventScroll: true });
    }
}

// reset() không phát sự kiện change, nên phải báo lại để trang tính lại số khách, tổng tiền, ghế và thanh toán.
function datLaiBieuMau() {
    formNhap.reset();
    for (const truong of formNhap.querySelectorAll("select, [name='ThanhToan']")) {
        truong.dispatchEvent(new Event("change", { bubbles: true }));
    }
    if (!layCacTruong(formNhap).includes(document.activeElement)) formNhap.focus({ preventScroll: true });
}

document.addEventListener("keydown", event => {
    if (event.defaultPrevented || event.isComposing) return;

    if (event.key === "Escape" && help?.open) {
        help.open = false;
        return;
    }
    if (!formNhap) return;
    const trongBieuMau = formNhap.contains(event.target);

    if (event.ctrlKey && !event.altKey && !event.shiftKey && event.key.toLowerCase() === "s") {
        event.preventDefault();
        if (trongBieuMau && !event.repeat) formNhap.requestSubmit(formNhap.querySelector(nutChinh));
    } else if (event.key === "Escape" && trongBieuMau) {
        if (daThayDoi() && !window.confirm("Hủy nội dung đang nhập?")) return;
        const nutHuy = [...document.querySelectorAll("main a.btn")].find(a => a.textContent.trim() === "Hủy");
        if (nutHuy) nutHuy.click();
        else datLaiBieuMau();
    } else if (event.key === "Enter" && !event.ctrlKey && !event.shiftKey && !event.altKey) {
        const cacTruong = layCacTruong(formNhap);
        const viTri = cacTruong.indexOf(event.target);
        if (viTri >= 0 && viTri + 1 < cacTruong.length && event.target.tagName !== "TEXTAREA") {
            event.preventDefault();
            cacTruong[viTri + 1].focus();
        }
    }
});
