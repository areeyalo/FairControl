
document.addEventListener('DOMContentLoaded', function () {


    const successModal = document.getElementById('successModal');
    const fileInput = document.getElementById("fileInput");
    let startDate = document.querySelector("#FAIR_START_DATE");
    let endDate = document.querySelector("#FAIR_END_DATE");
    let previousStartDate = startDate ? startDate.value : "";
    let previousEndDate = endDate ? endDate.value : "";
    
    let modalData = document.getElementById("modalData");
    let warningMessage = modalData ? modalData.getAttribute("data-warning-message") || "" : "";
    let showUploadButton = modalData ? modalData.getAttribute("data-show-upload-button") === "true" : false;
    let openUploadModalButton = document.getElementById("openUploadModal");
    let confirmUploadButton = document.getElementById("confirmUpload");
    let confirmDeleteModal = document.getElementById('confirmDeleteModal');
    let deleteButton = document.querySelector("#deleteForm button[type='submit']");
    let searchButton = document.getElementById("searchButton");
    let modalLoading = new bootstrap.Modal(document.getElementById("modal-loading"));
    var uploadButton = document.getElementById("uploadFilesToDatabase");
    var confirmSaveButton = document.getElementById("ConfirmSave");
    var saveForm = document.getElementById("saveForm");



    if (warningMessage.trim() !== "") {
        document.getElementById("modalMessage").innerText = warningMessage;
        if (showUploadButton && openUploadModalButton) {
            openUploadModalButton.style.display = "block";
        }
        let warningModal = new bootstrap.Modal(document.getElementById("warningModal"));
        warningModal.show();
    }

    if (successModal) {
        const modalInstance = new bootstrap.Modal(successModal);
        modalInstance.show();
    }


    function showModal(message) {
        document.getElementById("ModalUpload").innerText = message;
        var myModal = new bootstrap.Modal(document.getElementById("uploadModal"));
        myModal.show();
    }

    function showWarningModal(message, callback) {
        document.getElementById("modalMessage").innerText = message;
        var warningModal = new bootstrap.Modal(document.getElementById("warningModal"));
        warningModal.show();

        warningModal._element.addEventListener('hidden.bs.modal', function () {
            if (callback) callback();
        }, { once: true });
    }


    function checkEndDate() {
        if (startDate.value && endDate.value) {
            if (new Date(endDate.value) < new Date(startDate.value)) {
                showWarningModal("End Date cannot be less than Start Date.",false);
                endDate.value = previousEndDate;
            } else {
                previousEndDate = endDate.value;
            }
        }
    }

    function checkStartDate() {
        if (startDate.value && endDate.value) {
            if (new Date(startDate.value) > new Date(endDate.value)) {
                showWarningModal("Start Date cannot be greater than End Date.", false);
                startDate.value = previousStartDate;
            } else {
                previousStartDate = startDate.value;
            }
        }
    }

    startDate.addEventListener("change", checkStartDate);
    endDate.addEventListener("change", checkEndDate);

    
    function showModalLoading(text) {
        if (modalLoading) {
            modalLoading.show();
            document.getElementById("loading-text").innerText = text;
        }
    }

    function hideModalAndShowLoading(event, text) {
        let modalElement = event.target.closest(".modal");
        if (modalElement) {
            let modalInstance = bootstrap.Modal.getInstance(modalElement);
            if (modalInstance) {
                modalInstance.hide();
            }
        }

        setTimeout(() => {
            showModalLoading(text);
        }, 500);
    }


     if (confirmUploadButton && uploadButton) {
        confirmUploadButton.addEventListener("click", function (event) {
            hideModalAndShowLoading(event, "Uploading...");
            setTimeout(() => {
                uploadButton.click();
            }, 500);
        });
    }

    if (uploadButton) {
        uploadButton.addEventListener("click", function () {
            showModalLoading("Uploading...");
        });

        uploadButton.addEventListener("change", function () {
            setTimeout(() => {
                modalLoading.hide();
                document.getElementById("loading-text").innerText = "Upload Successful";
            }, 3000);
        });
    }

    if (confirmSaveButton && saveForm) {
        confirmSaveButton.addEventListener("click", function (event) {
            event.preventDefault();
            hideModalAndShowLoading(event, "Saving...");
            setTimeout(() => {
                saveForm.submit();
            }, 1000);
        });
    }

    if (deleteButton) {
        deleteButton.addEventListener("click", function (event) {
            hideModalAndShowLoading(event, "Deleting...");
        });
    }

    if (searchButton) {
        searchButton.addEventListener("click", function () {
            showModalLoading("Searching...");
        });
    }
    if (confirmDeleteModal) {
        confirmDeleteModal.addEventListener('show.bs.modal', function (event) {
            let button = event.relatedTarget;
            let bookNo = button.getAttribute('data-bookno');
            document.getElementById('bookNoInput').value = bookNo;
        });
    }

   
    if (fileInput) {
        fileInput.addEventListener("change", async function () {
            if (this.files.length === 0) return;

            let fairId = document.getElementById("SelectFairId").value;

            if (!fairId) {
                showWarningModal("Please Select FairName!");
                this.value = ""; 
                return;
            }

            try {
               
                let response = await fetch(`/FCM/Import/GetFairHeadType?fairId=${fairId}`);
                let data = await response.json();

                if (!data.success) {
                    this.value = "";
                    return;
                }

                let fairHeadType = data.fairHeadType;
                let allowedExtensions = ["fo"];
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
                    showWarningModal(`❌ ไฟล์ที่ไม่ถูกต้อง:\n${invalidFiles.join("\n")}`, () => {
                        if (fairTypeMismatchFiles.length > 0) {
                            let message = fairHeadType == "10"
                                ? `⚠️ รูปแบบชื่อไฟล์ไม่ตรงกับ TWC:\n${fairTypeMismatchFiles.join("\n")}`
                                : `⚠️ รูปแบบชื่อไฟล์ไม่ตรงกับ SRP:\n${fairTypeMismatchFiles.join("\n")}`;

                            showWarningModal(message, () => {
                                validFiles = validFiles.filter(file => !fairTypeMismatchFiles.includes(file.name));

                                if (validFiles.length === 0) {
                                    document.getElementById("fileInput").value = "";
                                } else {
                                    checkIncompleteBooks();
                                }
                            });
                        } else {
                            if (validFiles.length === 0) {
                                document.getElementById("fileInput").value = "";
                            } else {
                                checkIncompleteBooks();
                            }
                        }
                    });

                    return;
                }


                if (fairTypeMismatchFiles.length > 0) {
                    let message = fairHeadType == "10"
                        ? `⚠️ รูปแบบชื่อไฟล์ไม่ตรงกับ TWC:\n${fairTypeMismatchFiles.join("\n")}`
                        : `⚠️ รูปแบบชื่อไฟล์ไม่ตรงกับ SRP:\n${fairTypeMismatchFiles.join("\n")}`;

                    showWarningModal(message, () => {
                        validFiles = validFiles.filter(file => !fairTypeMismatchFiles.includes(file.name));

                        if (validFiles.length === 0) { 
                            document.getElementById("fileInput").value = "";
                        } else {
                            checkIncompleteBooks();
                        }
                    });

                    return;
                } else {
                    checkIncompleteBooks();
                }


                function checkIncompleteBooks() {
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
                }
            } catch (error) {
                console.error("Error fetching Fair Head Type:", error);
                showWarningModal("❌ เกิดข้อผิดพลาดในการดึงข้อมูลจากเซิร์ฟเวอร์");
                this.value = "";
            }
        });
    }

    $(document).ready(function () {
        $(".open-modal").click(function () {
            var fileId = $(this).data("fileid");
            $("#fileDetailModal").modal("show");

            $.ajax({
                url: "/FCM/Import/GetFileDetail",
                type: "GET",
                data: { fileId: fileId },
                success: function (response) {
                    $("#fileDetailContent").html(response);
                },
                error: function () {
                    $("#fileDetailContent").html("<p class='text-danger'>Error loading data.</p>");
                }
            });
        });
       
    

        $.get('/FCM/GetFileStatus', function (data) {
            if (data.success) {
                $('#totalBookNo').text(data.totalBookNo);
                $('#totalFiles').text(data.totalFiles);
                $('#totalSuccess').text(data.totalSuccess);
                $('#totalError').text(data.totalError);
            } else {
                alert(data.message || "Error fetching file status.");
            }
        }).fail(function () {
            alert("เกิดข้อผิดพลาดในการดึงข้อมูลไฟล์");
        });

        document.getElementById("toggleSidebar").addEventListener("click", function () {
            document.getElementById("sidebar").classList.toggle("active");
            document.getElementById("main-content").classList.toggle("active");
            document.getElementById("navbar").classList.toggle("active");
        });

        $('.select2').select2({ width: '100%' });
    });

});
