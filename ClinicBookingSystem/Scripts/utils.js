// utils.js: dữ liệu giả để demo + formatter tiền tệ VND
window.clinicData = {
    doctors: [
        { id: 1, name: "BS. Nguyễn An", specialty: "Nội tổng quát", rating: 4.8, avatar: "https://picsum.photos/seed/doc1/600/400" },
        { id: 2, name: "BS. Lê Bình", specialty: "Thần kinh", rating: 4.6, avatar: "https://picsum.photos/seed/doc2/600/400" },
        { id: 3, name: "BS. Trần Chi", specialty: "Nhi", rating: 4.9, avatar: "https://picsum.photos/seed/doc3/600/400" },
        { id: 4, name: "BS. Phạm Dũng", specialty: "Tai mũi họng", rating: 4.7, avatar: "https://picsum.photos/seed/doc4/600/400" },
        { id: 5, name: "BS. Vũ Em", specialty: "Da liễu", rating: 4.5, avatar: "https://picsum.photos/seed/doc5/600/400" }
    ],
    slots: {
        1: ["08:00", "08:30", "09:00", "09:30", "10:30", "14:00"],
        2: ["09:00", "09:30", "10:00", "15:00"],
        3: ["08:30", "10:00", "10:30", "16:00"],
        4: ["08:00", "11:00", "14:30", "15:00"],
        5: ["09:30", "13:30", "16:30"]
    },
    services: [
        { code: "GEN", name: "Khám tổng quát", price: 250000 },
        { code: "NEU", name: "Khám thần kinh", price: 350000 },
        { code: "PED", name: "Khám nhi", price: 200000 }
    ]
};

window.formatVND = n =>
    (n || 0).toLocaleString("vi-VN", { style: "currency", currency: "VND" });
