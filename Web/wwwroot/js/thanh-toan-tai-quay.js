(() => {
    const modes = ["CASH", "QR", "POS"];
    const money = value => value.toLocaleString("vi-VN") + " VNĐ";
    for (const panel of document.querySelectorAll("[data-tv4-payment]")) {
        const form = panel.closest("form");
        const method = form?.querySelector('[name="ThanhToan"]');
        const confirm = panel.querySelector('[name="DaThu"]');
        const cash = panel.querySelector("[data-cash-input]");
        const exact = panel.querySelector("[data-cash-exact]");
        const status = panel.querySelector("[data-cash-status]");
        const empty = panel.querySelector("[data-payment-empty]");
        if (!form || !method || !confirm || !cash || !exact || !status || !empty ||
            !/^\d+$/.test(panel.dataset.total)) continue;
        const total = BigInt(panel.dataset.total);

        function sync() {
            const active = modes.includes(method.value);
            const isCash = method.value === "CASH";
            for (const node of panel.querySelectorAll("[data-payment-mode]")) {
                node.hidden = node.dataset.paymentMode !== method.value;
            }
            empty.hidden = active;
            cash.disabled = exact.disabled = !isCash;
            cash.setCustomValidity("");
            let error = "";
            status.classList.remove("text-danger", "text-success");
            status.textContent = "Nhập số tiền để tính tiền thừa, hoặc xác nhận thủ công.";
            if (isCash && cash.value !== "") {
                if (!/^\d{1,22}$/.test(cash.value)) {
                    error = "Vui lòng nhập số tiền nguyên bằng chữ số, không dùng dấu phân cách.";
                    status.textContent = error;
                } else {
                    const tender = BigInt(cash.value);
                    if (tender < total) {
                        error = "Còn thiếu " + money(total - tender) + ".";
                        status.textContent = error;
                    } else {
                        status.textContent = tender === total ? "Đã đủ tiền." : "Tiền thừa: " + money(tender - total);
                        status.classList.add("text-success");
                    }
                }
                cash.setCustomValidity(error);
                if (error) status.classList.add("text-danger");
            }
            if (!active || error) confirm.checked = false;
            confirm.disabled = !active || !!error;
            confirm.setCustomValidity(confirm.checked ? "" : "Vui lòng xác nhận đã nhận đủ tiền tại quầy.");
            if (method.tagName === "SELECT") {
                method.setCustomValidity(active ? "" : "Vui lòng chọn phương thức thanh toán.");
            }
            return { active, error };
        }

        method.addEventListener("change", () => {
            confirm.checked = false;
            cash.value = "";
            sync();
        });
        cash.addEventListener("input", () => {
            confirm.checked = false;
            sync();
        });
        exact.addEventListener("click", () => {
            if (method.value !== "CASH") return;
            cash.value = total.toString();
            confirm.checked = false;
            sync();
        });
        confirm.addEventListener("change", sync);
        form.addEventListener("keydown", event => {
            if (event.key === "Enter" && (event.target === cash || event.target === confirm)) event.preventDefault();
        });
        form.addEventListener("submit", event => {
            if (event.submitter?.formNoValidate) return;
            const { active, error } = sync();
            if (!active || error || !confirm.checked) {
                event.preventDefault();
                const field = !active ? method : error ? cash : confirm;
                field.reportValidity();
            }
        });
        window.addEventListener("pageshow", event => {
            if (event.persisted) {
                confirm.checked = false;
                cash.value = "";
            }
            sync();
        });
        // Không tự đánh dấu đã thu tiền, kể cả đã nhập đủ hoặc khôi phục trang.
        confirm.checked = false;
        sync();
    }
})();
