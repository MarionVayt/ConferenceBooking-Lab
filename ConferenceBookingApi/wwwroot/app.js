// Базовий URL сервера (якщо сторінка відкрита з ASP.NET Core — використовується поточний origin)
const apiBaseInput = document.getElementById("apiBaseUrl");
apiBaseInput.value = window.location.protocol.startsWith("http")
    ? window.location.origin
    : "http://localhost:5136";

function getApiBase() {
    return apiBaseInput.value.replace(/\/$/, "");
}

// Стан даних на клієнті
let roomsCache = [];
let bookingsCache = [];

// ==========================================
// ДОПОМІЖНІ ФУНКЦІЇ (Fetch API обгортка, логи, сповіщення)
// ==========================================

function showAlert(message, type = "success") {
    const alertBox = document.getElementById("alertBox");
    alertBox.textContent = message;
    alertBox.className = `alert ${type}`;
    setTimeout(() => {
        alertBox.classList.add("hidden");
    }, 6000);
}

function logFetchCall(method, url, status, durationMs) {
    const list = document.getElementById("fetchLogList");
    const li = document.createElement("li");
    const isOk = status >= 200 && status < 300;
    const time = new Date().toLocaleTimeString("uk-UA");
    li.innerHTML = `[${time}] <strong>${method}</strong> ${url} &rarr; <span class="${isOk ? "log-ok" : "log-err"}">HTTP ${status}</span> (${durationMs} мс)`;
    list.prepend(li);
}

async function apiFetch(endpoint, options = {}) {
    const url = `${getApiBase()}${endpoint}`;
    const method = options.method || "GET";
    const startTime = performance.now();

    const response = await fetch(url, {
        ...options,
        headers: {
            "Content-Type": "application/json",
            ...(options.headers || {})
        }
    });

    const durationMs = Math.round(performance.now() - startTime);
    logFetchCall(method, endpoint, response.status, durationMs);

    if (response.status === 204) {
        return null;
    }

    const contentType = response.headers.get("content-type") || "";
    const data = contentType.includes("application/json")
        ? await response.json()
        : await response.text();

    if (!response.ok) {
        // Розбір помилок валідації FluentValidation (400) або конфліктів (409)
        if (data && typeof data === "object" && data.errors) {
            const messages = Object.values(data.errors).flat().join("\n");
            throw new Error(messages || `Помилка HTTP ${response.status}`);
        }
        throw new Error(typeof data === "string" && data ? data : `Помилка HTTP ${response.status}`);
    }

    return data;
}

function updateStats() {
    document.getElementById("statRoomsCount").textContent = roomsCache.length;
    const totalCapacity = roomsCache.reduce((sum, r) => sum + r.capacity, 0);
    document.getElementById("statTotalCapacity").textContent = `${totalCapacity} осіб`;

    document.getElementById("statBookingsCount").textContent = bookingsCache.length;
    const totalHours = bookingsCache.reduce((sum, b) => sum + b.durationInHours, 0);
    document.getElementById("statTotalHours").textContent = `${totalHours} год.`;
}

function formatDateTime(isoString) {
    const date = new Date(isoString);
    return date.toLocaleString("uk-UA", {
        year: "numeric",
        month: "2-digit",
        day: "2-digit",
        hour: "2-digit",
        minute: "2-digit"
    });
}

// ==========================================
// ОПЕРАЦІЇ З КОНФЕРЕНЦ-ЗАЛАМИ (/api/rooms)
// ==========================================

async function loadRooms() {
    try {
        roomsCache = await apiFetch("/api/rooms");
        renderRoomsTable();
        populateRoomSelects();
        updateStats();
    } catch (err) {
        showAlert(`Не вдалося завантажити зали: ${err.message}`, "error");
    }
}

function renderRoomsTable() {
    const tbody = document.getElementById("roomsTableBody");
    if (!roomsCache.length) {
        tbody.innerHTML = '<tr><td colspan="5" class="empty-row">Список залів порожній. Додайте перший зал зліва.</td></tr>';
        return;
    }

    tbody.innerHTML = roomsCache.map(room => `
        <tr>
            <td><strong>#${room.id}</strong></td>
            <td>${escapeHtml(room.name)}</td>
            <td>${room.capacity} осіб</td>
            <td>${room.basePricePerHour.toFixed(2)} грн</td>
            <td class="actions-cell">
                <button type="button" class="btn btn-secondary btn-sm" onclick="startEditRoom(${room.id})">Редагувати</button>
                <button type="button" class="btn btn-primary btn-sm" onclick="openRoomSchedule(${room.id})">Бронювання</button>
                <button type="button" class="btn btn-danger btn-sm" onclick="deleteRoom(${room.id})">Видалити</button>
            </td>
        </tr>
    `).join("");
}

function populateRoomSelects() {
    const bookingSelect = document.getElementById("bookingRoomId");
    const filterSelect = document.getElementById("filterRoomSelect");

    const optionsHtml = roomsCache.map(r =>
        `<option value="${r.id}">#${r.id} — ${escapeHtml(r.name)} (${r.capacity} осіб, ${r.basePricePerHour} грн/год)</option>`
    ).join("");

    bookingSelect.innerHTML = `<option value="">-- Оберіть зал --</option>${optionsHtml}`;
    filterSelect.innerHTML = `<option value="">-- Оберіть зал для перегляду розкладу --</option>${optionsHtml}`;
}

// POST /api/rooms або PUT /api/rooms/{id}
document.getElementById("roomForm").addEventListener("submit", async (e) => {
    e.preventDefault();
    const id = document.getElementById("roomId").value;
    const payload = {
        name: document.getElementById("roomName").value.trim(),
        capacity: Number(document.getElementById("roomCapacity").value),
        basePricePerHour: Number(document.getElementById("roomPrice").value)
    };

    try {
        if (id) {
            await apiFetch(`/api/rooms/${id}`, {
                method: "PUT",
                body: JSON.stringify(payload)
            });
            showAlert(`Зал #${id} успішно оновлено!`);
        } else {
            const created = await apiFetch("/api/rooms", {
                method: "POST",
                body: JSON.stringify(payload)
            });
            showAlert(`Новий зал «${created.name}» створено з ID #${created.id}!`);
        }
        resetRoomForm();
        await loadRooms();
        await loadBookings();
    } catch (err) {
        showAlert(err.message, "error");
    }
});

function startEditRoom(id) {
    const room = roomsCache.find(r => r.id === id);
    if (!room) return;

    document.getElementById("roomId").value = room.id;
    document.getElementById("roomName").value = room.name;
    document.getElementById("roomCapacity").value = room.capacity;
    document.getElementById("roomPrice").value = room.basePricePerHour;

    document.getElementById("roomFormTitle").textContent = `Редагування залу #${room.id}`;
    document.getElementById("btnSaveRoom").textContent = "Зберегти зміни";
    document.getElementById("btnCancelRoomEdit").classList.remove("hidden");
}

function resetRoomForm() {
    document.getElementById("roomForm").reset();
    document.getElementById("roomId").value = "";
    document.getElementById("roomFormTitle").textContent = "Додати новий зал";
    document.getElementById("btnSaveRoom").textContent = "Створити зал";
    document.getElementById("btnCancelRoomEdit").classList.add("hidden");
}

document.getElementById("btnCancelRoomEdit").addEventListener("click", resetRoomForm);

// GET /api/rooms/{id}
document.getElementById("btnFindRoomById").addEventListener("click", async () => {
    const id = document.getElementById("searchRoomId").value;
    const box = document.getElementById("singleRoomResult");
    if (!id) return;

    try {
        const room = await apiFetch(`/api/rooms/${id}`);
        box.innerHTML = `
            <strong>Знайдено зал #${room.id}:</strong><br>
            Назва: ${escapeHtml(room.name)}<br>
            Місткість: ${room.capacity} осіб<br>
            Ціна за годину: ${room.basePricePerHour.toFixed(2)} грн
        `;
        box.classList.remove("hidden");
    } catch (err) {
        box.classList.add("hidden");
        showAlert(`Зал #${id} не знайдено (${err.message})`, "error");
    }
});

// DELETE /api/rooms/{id}
async function deleteRoom(id) {
    if (!confirm(`Видалити зал #${id} разом із усіма його бронюваннями?`)) return;
    try {
        await apiFetch(`/api/rooms/${id}`, { method: "DELETE" });
        showAlert(`Зал #${id} видалено.`);
        await loadRooms();
        await loadBookings();
    } catch (err) {
        showAlert(err.message, "error");
    }
}

// DELETE /api/rooms
document.getElementById("btnDeleteAllRooms").addEventListener("click", async () => {
    if (!confirm("Ви дійсно хочете видалити ВСІ конференц-зали?")) return;
    try {
        await apiFetch("/api/rooms", { method: "DELETE" });
        showAlert("Усі зали успішно видалено.");
        await loadRooms();
        await loadBookings();
    } catch (err) {
        showAlert(err.message, "error");
    }
});

// ==========================================
// ОПЕРАЦІЇ З БРОНЮВАННЯМИ (/api/bookings)
// ==========================================

async function loadBookings() {
    try {
        bookingsCache = await apiFetch("/api/bookings");
        renderBookingsTable();
        updateStats();
    } catch (err) {
        showAlert(`Не вдалося завантажити бронювання: ${err.message}`, "error");
    }
}

function renderBookingsTable() {
    const tbody = document.getElementById("bookingsTableBody");
    if (!bookingsCache.length) {
        tbody.innerHTML = '<tr><td colspan="6" class="empty-row">Бронювань поки немає.</td></tr>';
        return;
    }

    tbody.innerHTML = bookingsCache.map(b => {
        const room = roomsCache.find(r => r.id === b.roomId);
        const roomLabel = room ? `#${room.id} ${escapeHtml(room.name)}` : `Зал #${b.roomId}`;
        const totalCost = room ? `${(room.basePricePerHour * b.durationInHours).toFixed(2)} грн` : "—";

        return `
            <tr>
                <td><strong>#${b.id}</strong></td>
                <td>${roomLabel}</td>
                <td>${formatDateTime(b.startDate)}</td>
                <td>${b.durationInHours} год.</td>
                <td>${totalCost}</td>
                <td class="actions-cell">
                    <button type="button" class="btn btn-secondary btn-sm" onclick="startEditBooking(${b.id})">Редагувати</button>
                    <button type="button" class="btn btn-danger btn-sm" onclick="deleteBooking(${b.id})">Видалити</button>
                </td>
            </tr>
        `;
    }).join("");
}

// POST /api/bookings або PUT /api/bookings/{id}
document.getElementById("bookingForm").addEventListener("submit", async (e) => {
    e.preventDefault();
    const id = document.getElementById("bookingId").value;
    const rawDate = document.getElementById("bookingStartDate").value;

    const payload = {
        roomId: Number(document.getElementById("bookingRoomId").value),
        startDate: rawDate.length === 16 ? `${rawDate}:00` : rawDate,
        durationInHours: Number(document.getElementById("bookingDuration").value)
    };

    try {
        if (id) {
            await apiFetch(`/api/bookings/${id}`, {
                method: "PUT",
                body: JSON.stringify(payload)
            });
            showAlert(`Бронювання #${id} успішно оновлено!`);
        } else {
            const created = await apiFetch("/api/bookings", {
                method: "POST",
                body: JSON.stringify(payload)
            });
            showAlert(`Бронювання #${created.id} успішно створено!`);
        }
        resetBookingForm();
        await loadBookings();
    } catch (err) {
        showAlert(err.message, "error");
    }
});

function startEditBooking(id) {
    const b = bookingsCache.find(item => item.id === id);
    if (!b) return;

    document.getElementById("bookingId").value = b.id;
    document.getElementById("bookingRoomId").value = b.roomId;
    document.getElementById("bookingStartDate").value = b.startDate.slice(0, 16);
    document.getElementById("bookingDuration").value = b.durationInHours;

    document.getElementById("bookingFormTitle").textContent = `Редагування бронювання #${b.id}`;
    document.getElementById("btnSaveBooking").textContent = "Зберегти зміни";
    document.getElementById("btnCancelBookingEdit").classList.remove("hidden");
}

function resetBookingForm() {
    document.getElementById("bookingForm").reset();
    document.getElementById("bookingId").value = "";
    document.getElementById("bookingFormTitle").textContent = "Створити бронювання";
    document.getElementById("btnSaveBooking").textContent = "Забронювати";
    document.getElementById("btnCancelBookingEdit").classList.add("hidden");
    setDefaultTomorrowDate();
}

document.getElementById("btnCancelBookingEdit").addEventListener("click", resetBookingForm);

// GET /api/bookings/{id}
document.getElementById("btnFindBookingById").addEventListener("click", async () => {
    const id = document.getElementById("searchBookingId").value;
    const box = document.getElementById("singleBookingResult");
    if (!id) return;

    try {
        const b = await apiFetch(`/api/bookings/${id}`);
        box.innerHTML = `
            <strong>Бронювання #${b.id}:</strong><br>
            ID залу: #${b.roomId}<br>
            Початок: ${formatDateTime(b.startDate)}<br>
            Тривалість: ${b.durationInHours} год.
        `;
        box.classList.remove("hidden");
    } catch (err) {
        box.classList.add("hidden");
        showAlert(`Бронювання #${id} не знайдено (${err.message})`, "error");
    }
});

// DELETE /api/bookings/{id}
async function deleteBooking(id) {
    if (!confirm(`Скасувати та видалити бронювання #${id}?`)) return;
    try {
        await apiFetch(`/api/bookings/${id}`, { method: "DELETE" });
        showAlert(`Бронювання #${id} видалено.`);
        await loadBookings();
    } catch (err) {
        showAlert(err.message, "error");
    }
}

// DELETE /api/bookings
document.getElementById("btnDeleteAllBookings").addEventListener("click", async () => {
    if (!confirm("Ви дійсно хочете видалити ВСІ бронювання?")) return;
    try {
        await apiFetch("/api/bookings", { method: "DELETE" });
        showAlert("Усі бронювання видалено.");
        await loadBookings();
    } catch (err) {
        showAlert(err.message, "error");
    }
});

// ==========================================
// БРОНЮВАННЯ КОНКРЕТНОГО ЗАЛУ (GET /api/rooms/{id}/bookings)
// ==========================================

async function loadBookingsForSpecificRoom(roomId) {
    const tbody = document.getElementById("roomBookingsTableBody");
    if (!roomId) {
        tbody.innerHTML = '<tr><td colspan="4" class="empty-row">Оберіть зал зі списку вище.</td></tr>';
        return;
    }

    try {
        const list = await apiFetch(`/api/rooms/${roomId}/bookings`);
        if (!list.length) {
            tbody.innerHTML = `<tr><td colspan="4" class="empty-row">Для залу #${roomId} бронювань не знайдено.</td></tr>`;
            return;
        }
        tbody.innerHTML = list.map(b => `
            <tr>
                <td><strong>#${b.id}</strong></td>
                <td>#${b.roomId}</td>
                <td>${formatDateTime(b.startDate)}</td>
                <td>${b.durationInHours} год.</td>
            </tr>
        `).join("");
    } catch (err) {
        showAlert(err.message, "error");
    }
}

document.getElementById("btnLoadRoomBookings").addEventListener("click", () => {
    const roomId = document.getElementById("filterRoomSelect").value;
    loadBookingsForSpecificRoom(roomId);
});

function openRoomSchedule(roomId) {
    switchTab("roomBookingsTab");
    document.getElementById("filterRoomSelect").value = roomId;
    loadBookingsForSpecificRoom(roomId);
}

// ==========================================
// НАВІГАЦІЯ ТА ІНІЦІАЛІЗАЦІЯ
// ==========================================

function switchTab(tabId) {
    document.querySelectorAll(".tab-btn").forEach(btn => {
        btn.classList.toggle("active", btn.dataset.tab === tabId);
    });
    document.querySelectorAll(".tab-content").forEach(sec => {
        sec.classList.toggle("active", sec.id === tabId);
    });
}

document.querySelectorAll(".tab-btn").forEach(btn => {
    btn.addEventListener("click", () => switchTab(btn.dataset.tab));
});

document.getElementById("btnReloadAll").addEventListener("click", async () => {
    await loadRooms();
    await loadBookings();
    showAlert("Дані синхронізовано із сервером.");
});

document.getElementById("btnClearLog").addEventListener("click", () => {
    document.getElementById("fetchLogList").innerHTML = "";
});

function setDefaultTomorrowDate() {
    const tomorrow = new Date();
    tomorrow.setDate(tomorrow.getDate() + 1);
    tomorrow.setHours(10, 0, 0, 0);
    const localIso = new Date(tomorrow.getTime() - tomorrow.getTimezoneOffset() * 60000)
        .toISOString()
        .slice(0, 16);
    document.getElementById("bookingStartDate").value = localIso;
}

function escapeHtml(str) {
    return String(str)
        .replace(/&/g, "&amp;")
        .replace(/</g, "&lt;")
        .replace(/>/g, "&gt;")
        .replace(/"/g, "&quot;");
}

// Старт застосунку
window.addEventListener("DOMContentLoaded", async () => {
    setDefaultTomorrowDate();
    await loadRooms();
    await loadBookings();
});
