const form = document.getElementById("chat-form");
const input = document.getElementById("user-input");
const chatBox = document.getElementById("chat-box");

function appendMessage(role, text) {
    const msgDiv = document.createElement("div");
    msgDiv.className = `flex ${role === "user" ? "justify-end" : "justify-start"} mt-2`;

    const bubble = document.createElement("div");
    bubble.className =
        (role === "user"
            ? "bg-blue-500 text-white"
            : "bg-gray-200 text-gray-800") +
        " rounded-2xl px-4 py-2 max-w-xl whitespace-pre-wrap";

    bubble.innerText = text;
    msgDiv.appendChild(bubble);
    chatBox.appendChild(msgDiv);
    chatBox.scrollTop = chatBox.scrollHeight;
}

form.addEventListener("submit", async (e) => {
    e.preventDefault();
    const message = input.value.trim();
    if (!message) return;

    appendMessage("user", message);
    input.value = "";
    appendMessage("assistant", "Đang suy nghĩ... 🤔");

    try {
        const res = await fetch("/chat/assist", {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ message })
        });

        if (!res.ok) throw new Error("Server error");
        const data = await res.json();

        // Xóa dòng "Đang suy nghĩ..."
        chatBox.lastChild.remove();
        appendMessage("assistant", data.reply || "(Không có phản hồi)");
    } catch (err) {
        console.error(err);
        chatBox.lastChild.remove();
        appendMessage("assistant", "❌ Lỗi: không thể kết nối đến máy chủ.");
    }
});
