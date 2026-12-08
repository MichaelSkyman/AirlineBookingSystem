document.addEventListener("keydown", event => {
    if (event.key === "F1") {
        event.preventDefault();
        const help = document.getElementById("tro-giup");
        help.open = true;
        help.querySelector("summary").focus();
    }
});
const notice = document.getElementById("thong-bao");
if (notice) window.setTimeout(() => notice.remove(), 5000);
