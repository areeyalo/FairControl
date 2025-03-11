document.addEventListener('DOMContentLoaded', function () {

    const successModal = document.getElementById('successModal');
    const errorModal = document.getElementById('errorModal');
    const fairNameDropdown = document.getElementById('FAIR_DESC');
    const searchButton = document.getElementById('searchButton');
    const modalMessage = document.getElementById('modalMessage');
    const fileList = document.getElementById("fileList");
    const fileInput = document.getElementById("fileInput");
    let startDate = document.getElementById("FAIR_START_DATE");
    let endDate = document.getElementById("FAIR_END_DATE");
    
    let previousStartDate = $("#FAIR_START_DATE").val();
    let previousEndDate = $("#FAIR_END_DATE").val();
    var warningMessage = "@ViewBag.WarningMessage";





    if (successModal) {
        const modalInstance = new bootstrap.Modal(successModal);
        modalInstance.show();
    }


    function showModal(message) {
        document.getElementById("ModalUpload").innerText = message;
        var myModal = new bootstrap.Modal(document.getElementById("uploadModal"));
        myModal.show();
    }

    function showWarningModal(message) {
        document.getElementById("modalMessage").innerText = message;
        var warningModal = new bootstrap.Modal(document.getElementById("warningModal"));
        warningModal.show();
    }

    function checkEndDate() {
        if (startDate.value && endDate.value) {
            if (new Date(endDate.value) < new Date(startDate.value)) {
                showModal("End Date cannot be less than Start Date.",false);
                endDate.value = previousEndDate;
            } else {
                previousEndDate = endDate.value;
            }
        }
    }

    function checkStartDate() {
        if (startDate.value && endDate.value) {
            if (new Date(startDate.value) > new Date(endDate.value)) {
                showModal("Start Date cannot be greater than End Date.", false);
                startDate.value = previousStartDate;
            } else {
                previousStartDate = startDate.value;
            }
        }
    }

    startDate.addEventListener("change", checkStartDate);
    endDate.addEventListener("change", checkEndDate);



    if (fileInput) {
        fileInput.addEventListener("change", async function () {
            if (this.files.length === 0) return;

            let fairId = document.getElementById("SelectFairId").value;

            if (!fairId) {
                this.value = ""; 
                return;
            }

            try {
               
                let response = await fetch(`/Index/GetFairHeadType?fairId=${fairId}`);
                let data = await response.json();

                if (!data.success) {
                    this.value = "";
                    return;
                }

                let fairHeadType = data.fairHeadType;
                let allowedExtensions = ["fo", "txt"];
                let validPrefixes = [];

                if (fairHeadType == "10") {
                    validPrefixes = ["TOTAL", "TAX", "ORDER"];
                } else if (fairHeadType == "20") {
                    validPrefixes = ["SORD", "STAX", "STOT"];
                } else {
                    
                    this.value = "";
                    return;
                }

                const newFiles = Array.from(this.files);
                let invalidFiles = [];
                let fairTypeMismatchFiles = [];
                let validFiles = [];
                let bookFiles = {}; 

                newFiles.forEach(file => {
                    const fileExtension = file.name.split('.').pop().toLowerCase();
                    const match = file.name.match(new RegExp(`^(${validPrefixes.join("|")})(\\d+)\\.`));

                    if (!allowedExtensions.includes(fileExtension)) {
                        invalidFiles.push(file.name); 
                    } else if (!match) {
                        fairTypeMismatchFiles.push(file.name); 
                    } else {
                        validFiles.push(file); 
                        const [, type, bookId] = match;

                        if (!bookFiles[bookId]) {
                            bookFiles[bookId] = new Set();
                        }
                        bookFiles[bookId].add(type);
                    }
                });

              
                if (invalidFiles.length > 0) {
                    showWarningModal(`❌ ไฟล์ที่ไม่ถูกต้อง:\n${invalidFiles.join("\n")}`);
                    this.value = ""; 
                    return;
                }
                 if (fairTypeMismatchFiles.length > 0) {
                let message = fairHeadType == "10" 
                    ? `⚠️ รูปแบบชื่อไฟล์ไม่ตรงกับ TWC:\n${fairTypeMismatchFiles.join("\n")}`
                    : `⚠️ รูปแบบชื่อไฟล์ไม่ตรงกับ SRP:\n${fairTypeMismatchFiles.join("\n")}`;

                showWarningModal(message);
                this.value = ""; 
                return;
            }

               
                let completeBookIds = [];
                let incompleteBookIds = [];

                Object.keys(bookFiles).forEach(bookId => {
                    const fileTypes = bookFiles[bookId];
                    const missing = validPrefixes.filter(type => !fileTypes.has(type)); 

                    if (missing.length === 0) {
                        completeBookIds.push(`BOOKID ${bookId} มีไฟล์ครบ: ${validPrefixes.join(", ")}`);
                    } else {
                        incompleteBookIds.push(`BOOKID ${bookId} ขาดไฟล์: ${missing.join(", ")}`);
                    }
                });

                
                if (incompleteBookIds.length > 0) {
                    showModal(`⚠️ BOOKID ที่ไฟล์ไม่ครบ:\n\n${incompleteBookIds.join("\n")}\n\n✅ BOOKID ที่ไฟล์ครบ:\n\n${completeBookIds.join("\n")}`);

                    
                 
                    validFiles = validFiles.filter(file => {
                        const match = file.name.match(new RegExp(`^(${validPrefixes.join("|")})(\\d+)\\.`));
                        if (match) {
                            const [, , bookId] = match;
                            return completeBookIds.some(msg => msg.includes(`BOOKID ${bookId}`));
                        }
                        return false;
                    });
                }

            } catch (error) {
                console.error("Error fetching Fair Head Type:", error);
                showModal("❌ เกิดข้อผิดพลาดในการดึงข้อมูลจากเซิร์ฟเวอร์");
                this.value = "";
            }
        });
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


});
$('.select2').select2({
    width: '100%'  
});

