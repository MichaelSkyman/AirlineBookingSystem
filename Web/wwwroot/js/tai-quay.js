(() => {
    const select = document.getElementById("SoKhach");
    const total = document.getElementById("tong-tien");
    if (select && total) {
        const form = select.form;
        const capacity = form.querySelector("[data-tv4-capacity]");
        const shortageTitle = capacity?.querySelector("[data-tv4-shortage-title]");
        const shortageDetail = capacity?.querySelector("[data-tv4-shortage-detail]");
        const offers = capacity?.querySelectorAll("[data-tv4-fare-seats]") ?? [];
        const help = capacity?.querySelector("[data-tv4-switch-help]");
        const switchField = form.elements.namedItem("MaHangGoiY");
        const review = form.querySelector('button[value="xem"]');
        const money = value => value.toLocaleString("vi-VN") + " VNĐ";

        function updateCapacity(count) {
            if (!capacity || !shortageTitle || !shortageDetail) return;
            const seats = Number(capacity.dataset.tv4Capacity);
            const short = seats < count;
            capacity.hidden = !short;
            if (review) review.textContent = short ? "Kiểm tra lại ghế" : "Xem lại giao dịch";
            if (!short) return;
            shortageTitle.textContent = `${capacity.dataset.tv4FareName} thiếu ${count - seats} ghế`;
            shortageDetail.textContent = `Còn ${seats} ghế. Nhóm có ${count} khách.`;
            let hasOffer = false;
            for (const offer of offers) {
                offer.hidden = Number(offer.dataset.tv4FareSeats) < count;
                if (offer.hidden) continue;
                hasOffer = true;
                offer.querySelector("[data-tv4-fare-total]").textContent =
                    `Tổng cho ${count} khách · ${money(BigInt(offer.dataset.tv4FarePrice) * BigInt(count))}`;
            }
            help.textContent = hasOffer
                ? "Đổi hạng vẫn giữ thông tin khách đã nhập."
                : "Chưa có hạng khác đủ chỗ. Hãy giảm số khách hoặc tìm chuyến khác.";
        }

        function update() {
            const n = Number(select.value);
            if (!Number.isInteger(n) || n < 1 || n > 5) return;
            for (const row of form.querySelectorAll("[data-khach]")) {
                row.disabled = row.hidden = Number(row.dataset.khach) > n;
                for (const field of row.querySelectorAll("input")) field.required = !row.disabled;
            }
            const tien = money(BigInt(total.dataset.gia) * BigInt(n));
            total.textContent = tien;
            for (const target of document.querySelectorAll("[data-tv4-total]")) target.textContent = tien;
            for (const target of document.querySelectorAll("[data-tv4-count]")) target.textContent = String(n);
            for (const target of form.querySelectorAll("[data-tv4-prior-price]"))
                target.textContent = money(BigInt(target.dataset.tv4PriorPrice) * BigInt(n));
            updateCapacity(n);
        }
        const switchSubmit = form.querySelector('button[value="doi-hang-nhap"]');
        if (switchField && switchSubmit) {
            for (const offer of form.querySelectorAll("[data-tv4-switch]")) {
                offer.addEventListener("click", () => {
                    switchField.value = offer.dataset.tv4Switch;
                    switchSubmit.click();
                    switchField.value = "";
                });
            }
        }
        select.addEventListener("change", update);
        window.addEventListener("pageshow", update);
        update();
    }

    // Chỉ nhớ bộ lọc GET đã áp dụng, trong một tab, theo từng nghiệp vụ.
    // Không nhận URL quay lại từ request, không lưu trường hành khách, giá hoặc intent.
    const path = window.location.pathname.toLowerCase().replace(/\/$/, "");
    if (path === "/ban-ve" || path === "/dat-ve") {
        const key = "tv4-search:" + path;
        const search = document.querySelector("[data-tv4-search]");
        const code = /^[A-Z0-9]{1,10}$/i;
        const date = /^\d{4}-\d{2}-\d{2}$/;
        function valid(snapshot) {
            return snapshot && typeof snapshot === "object" &&
                typeof snapshot.flight === "string" && code.test(snapshot.flight) &&
                typeof snapshot.di === "string" && (snapshot.di === "" || code.test(snapshot.di)) &&
                typeof snapshot.den === "string" && (snapshot.den === "" || code.test(snapshot.den)) &&
                typeof snapshot.maChuyenTim === "string" && (snapshot.maChuyenTim === "" || code.test(snapshot.maChuyenTim)) &&
                typeof snapshot.ngay === "string" && (snapshot.ngay === "" || date.test(snapshot.ngay)) &&
                Number.isInteger(snapshot.trang) && snapshot.trang >= 1 && snapshot.trang <= 2147483647;
        }
        function forget() {
            try { window.sessionStorage.removeItem(key); } catch { /* storage may be disabled */ }
        }
        if (search) {
            // Đã mở một trang tìm kiếm mới. Không dùng bộ lọc cũ cho deep link không liên quan.
            forget();
            for (const link of document.querySelectorAll("[data-tv4-pick-flight]")) {
                link.addEventListener("click", () => {
                    const snapshot = {
                        flight: link.dataset.tv4PickFlight,
                        di: (search.dataset.di || "").trim(),
                        den: (search.dataset.den || "").trim(),
                        ngay: search.dataset.ngay || "",
                        maChuyenTim: (search.dataset.maChuyenTim || "").trim(),
                        trang: Number(search.dataset.trang)
                    };
                    if (!valid(snapshot)) return;
                    try { window.sessionStorage.setItem(key, JSON.stringify(snapshot)); } catch { /* fallback to plain link */ }
                });
            }
            document.querySelector("[data-tv4-reset-search]")?.addEventListener("click", forget);
        }
        const returnLinks = Array.from(document.querySelectorAll("[data-tv4-return-search]"))
            .map(link => ({ link, fallback: link.getAttribute("href") }));
        function restoreLinks() {
            for (const item of returnLinks) item.link.setAttribute("href", item.fallback);
            let snapshot;
            try { snapshot = JSON.parse(window.sessionStorage.getItem(key)); } catch { return; }
            if (!valid(snapshot)) return;
            for (const { link } of returnLinks) {
                if (!link.dataset.tv4ReturnSearch || snapshot.flight.toUpperCase() !== link.dataset.tv4ReturnSearch.toUpperCase()) continue;
                // Tạo query từ allowlist; server vẫn thực hiện kiểm tra bộ lọc chính thức.
                const query = new URLSearchParams({ thaoTac: "tim" });
                for (const name of ["di", "den", "ngay", "maChuyenTim"]) {
                    if (snapshot[name]) query.set(name, snapshot[name]);
                }
                query.set("trang", String(snapshot.trang));
                link.setAttribute("href", path + "?" + query.toString());
            }
        }
        restoreLinks();
        window.addEventListener("pageshow", restoreLinks);
    }

    // Không giành focus nếu nhân viên đã chủ động chọn một điều khiển.
    const form = document.querySelector("[data-tv4-form]");
    if (form?.dataset.tv4Form === "review") {
        // Enter trên checkbox/ô không phải nút xác nhận không được gửi giao dịch.
        // Enter/Space trên chính nút xác nhận vẫn theo hành vi truy cập chuẩn.
        form.addEventListener("keydown", event => {
            if (event.key === "Enter" && event.target instanceof HTMLInputElement && event.target.type === "checkbox") {
                event.preventDefault();
            }
        });
    }
    if (document.activeElement === document.body) {
        const summary = document.querySelector("[data-tv4-errors].validation-summary-errors");
        if (form?.dataset.tv4Form === "entry") {
            const invalid = Array.from(form.querySelectorAll("input.input-validation-error, input[aria-invalid='true'], select.input-validation-error, select[aria-invalid='true']"))
                .find(field => !field.disabled && field.type !== "hidden" && !field.closest("[hidden]"));
            const first = invalid || summary || form.querySelector("input[name='HoTenHanhKhach']");
            first?.focus();
        } else if (summary) {
            summary.focus();
        }
    }
})();
