document.addEventListener('DOMContentLoaded', function () {

    const successModal = document.getElementById('successModal');
    const errorModal = document.getElementById('errorModal');
    const fairNameDropdown = document.getElementById('FAIR_DESC');
    const searchButton = document.getElementById('searchButton');
    const modalMessage = document.getElementById('modalMessage');
    const fileList = document.getElementById("fileList");
    const fileInput = document.getElementById("fileInput");
    const confirmButton = document.getElementById("confirmButton");
    const searchForm = document.getElementById("#searchForm");
    let startDate = document.getElementById("FAIR_START_DATE");
    let endDate = document.getElementById("FAIR_END_DATE");
    const totalFilesElement = document.getElementById('totalFiles');
    const totalSuccessElement = document.getElementById('totalSuccess');
    const totalErrorElement = document.getElementById('totalError');
    let previousStartDate = $("#FAIR_START_DATE").val(); 
    let previousEndDate = $("#FAIR_END_DATE").val(); 
    let uploadedFiles = []; 


    if (successModal) { 
        const modalInstance = new bootstrap.Modal(successModal);
        modalInstance.show();
    }

    function checkEndDate() {
        if (startDate.value && endDate.value) {
            if (new Date(endDate.value) < new Date(startDate.value)) {
                alert("End Date cannot be less than Start Date.");
                endDate.value = previousEndDate;
            } else {
                previousEndDate = endDate.value;
            }
        }
    }

    function checkStartDate() {
        if (startDate.value && endDate.value) {
            if (new Date(startDate.value) > new Date(endDate.value)) {
                alert("Start Date cannot be greater than End Date.");
                startDate.value = previousStartDate;
            } else {
                previousStartDate = startDate.value; // อัปเดตวันที่เริ่มต้นใหม่
            }
        }
    }
    startDate.addEventListener("change", checkStartDate);
    endDate.addEventListener("change", checkEndDate);




    if (fileInput) {
        fileInput.addEventListener("change", function () {
           

            if (this.files.length === 0) return;

            const allowedExtensions = ["fo", "txt"];
            const validPrefixes = ["TOTAL", "TAX", "ORDER"];
            const newFiles = Array.from(this.files);
            let invalidFiles = [];
            let validFiles = [];
            let bookFiles = {}; // เก็บรายการประเภทไฟล์ของแต่ละ BookID

            newFiles.forEach(file => {
                const fileExtension = file.name.split('.').pop().toLowerCase();
                const match = file.name.match(/^(TOTAL|TAX|ORDER)(\d+)\./);

                if (!allowedExtensions.includes(fileExtension)) {
                    invalidFiles.push(file.name); // ❌ ไฟล์นามสกุลผิด
                } else if (!match) {
                    invalidFiles.push(file.name); // ❌ ชื่อไฟล์ไม่ตรงเงื่อนไข
                } else {
                    validFiles.push(file); // ✅ ไฟล์ที่ถูกต้อง
                    const [, type, bookId] = match;

                    if (!bookFiles[bookId]) {
                        bookFiles[bookId] = new Set();
                    }
                    bookFiles[bookId].add(type);
                }
            });

            // check filesextension
            if (invalidFiles.length > 0) {
                alert(`❌ รูปแบบนามสกุลไฟล์ไม่ถูกต้อง ต้องเป็น .fo หรือ .txt เท่านั้น\n\nไฟล์ที่ผิดพลาด:\n${invalidFiles.join("\n")}`);
                this.value = ""; // เคลียร์ไฟล์ที่เลือกทั้งหมด
                return;
            }

            // check filestype
            let completeBookIds = [];
            let incompleteBookIds = [];
            Object.keys(bookFiles).forEach(bookId => {
                const fileTypes = bookFiles[bookId];
                const missing = validPrefixes.filter(type => !fileTypes.has(type)); // หาไฟล์ที่ขาด
                if (missing.length === 0) {
                    completeBookIds.push(bookId); // ✅ ไฟล์ครบ 3 ประเภท
                } else {
                    incompleteBookIds.push(`BookID ${bookId} ขาดไฟล์: ${missing.join(", ")}`);
                }
            });

            // 🛑 แจ้งเตือนหากมี `BookID` ที่ไฟล์ไม่ครบ
            if (incompleteBookIds.length > 0) {
                alert(`⚠️ ไฟล์ไม่ครบสำหรับบาง BookID ⚠️\n\n${incompleteBookIds.join("\n")}\n\n✅ จะอัปโหลดเฉพาะไฟล์ของ BookID ที่มีไฟล์ครบ 3 ประเภท: TOTAL, TAX, ORDER`);

                // 🔄 ลบค่าของไฟล์ที่ไม่เข้าเงื่อนไข
                validFiles = validFiles.filter(file => {
                    const match = file.name.match(/^(TOTAL|TAX|ORDER)(\d+)\./);
                    if (match) {
                        const [, , bookId] = match;
                        return completeBookIds.includes(bookId); // กรองเฉพาะไฟล์ที่เกี่ยวข้องกับ BookID ที่ครบ
                    }
                    return false;
                });

            }

    });
    }

    // ฟังก์ชันเพิ่มไฟล์ลงในรายการแสดงผล
    function addFilesToList(file) {
        console.log("✅ Adding files:", file);

        const fileList = document.getElementById("fileList");
        if (!fileList) {
            console.error("❌ Error: Element with id 'fileList' not found!");
            return;
        }

        const fileItem = document.createElement("li");
        fileItem.textContent = file.name;
        fileList.appendChild(fileItem);
    }



    $(document).ready(function () {
        $.get('/GetFileStatus', function (data) {
            if (data.success) {
                $('#totalFiles').text(data.totalFiles);
                $('#totalSuccess').text(data.totalSuccess);
                $('#totalError').text(data.totalError);
            } else {
                alert(data.message || "Error fetching file status.");
            }
        }).fail(function () {
            alert("เกิดข้อผิดพลาดในการดึงข้อมูลไฟล์");
        });
    });


})
$('.select2').select2({
    width: '100%'  // ปรับ Select2 ให้กว้างเต็ม input
});

