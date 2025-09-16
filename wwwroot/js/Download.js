document.addEventListener("DOMContentLoaded", function () {
    let startDate = document.querySelector("#FAIR_START_DATE");
    let endDate = document.querySelector("#FAIR_END_DATE");
    let previousStartDate = startDate ? startDate.value : "";
    let previousEndDate = endDate ? endDate.value : "";
    var saveModalEl = document.getElementById("saveModal");
    var saveModal = new bootstrap.Modal(saveModalEl);
    let modalData = document.getElementById("modalData");
    let warningMessage = modalData ? modalData.getAttribute("data-warning-message") || "" : "";
    let showUploadButton = modalData ? modalData.getAttribute("data-show-upload-button") === "true" : false;
    let modalLoading = new bootstrap.Modal(document.getElementById("modal-loading"));
    var modalMessage = document.getElementById("modalMessage");
    var warningModalEl = document.getElementById("warningModal");
    var warningModal = new bootstrap.Modal(warningModalEl);
    let searchButton = document.getElementById("searchButton");
    const checkboxes = document.querySelectorAll(".row-checkbox");

    if (warningMessage.trim() !== "") {
        document.getElementById("modalMessage").innerText = warningMessage;
        if (showUploadButton && openUploadModalButton) {
            openUploadModalButton.style.display = "block";
        }
        let warningModal = new bootstrap.Modal(document.getElementById("warningModal"));
        warningModal.show();
    }
    function checkEndDate() {
        if (startDate.value && endDate.value) {
            if (new Date(endDate.value) < new Date(startDate.value)) {
                showWarningModal("End Date cannot be less than Start Date.");
                endDate.value = previousEndDate;
            } else {
                previousEndDate = endDate.value;

                setTimeout(() => modalLoading.hide(), 500);
            }
        }
    }

    function checkStartDate() {
        if (startDate.value && endDate.value) {
            if (new Date(startDate.value) > new Date(endDate.value)) {
                showWarningModal("Start Date cannot be greater than End Date.");
                startDate.value = previousStartDate;
            } else {
                previousStartDate = startDate.value;

                setTimeout(() => modalLoading.hide(), 500);
            }
        }
    }

    startDate.addEventListener("change", checkStartDate);
    endDate.addEventListener("change", checkEndDate);

    function showModalLoading(text) {
        if (modalLoading) {
            document.getElementById("loading-text").innerText = text;
            modalLoading.show();
        }
    }
    function showWarningModal(message) {
        if (modalMessage) {
            modalMessage.textContent = message;
        }
        saveModal.hide();
        warningModal.show();
    }
    if (searchButton) {
        searchButton.addEventListener("click", function () {
            showModalLoading("Searching...");
        });
    }

    const grouped = {};
    checkboxes.forEach(cb => {
        const statement = cb.getAttribute("data-statement");
        if (!grouped[statement]) {
            grouped[statement] = [];
        }
        grouped[statement].push(cb);
    });

 
    Object.values(grouped).forEach(group => {
        if (group.some(cb => cb.disabled)) {
            group.forEach(cb => cb.disabled = true);
        }
    });
    document.querySelector('#selectAllCheckbox').addEventListener("change", function () {
        const checked = this.checked;
        var rowCheckboxes = document.querySelectorAll('.row-checkbox:not([disabled])'); 
        rowCheckboxes.forEach(function (checkbox) {
            checkbox.checked = checked;
        });
        setTimeout(() => modalLoading.hide(), 500);
    });


    document.querySelector('#ConfirmSave').addEventListener('click', function (e) {
        e.preventDefault();
        var selectedCust = [];

        document.querySelectorAll('.row-checkbox:checked').forEach(function (checkbox) {
            selectedCust.push(checkbox.value);
        });

        if (selectedCust.length > 0) {
            document.getElementById('selectedFairId').value = selectedCust.join(',');
            document.getElementById('saveForm').submit();
        } else {
            showWarningModal('Please select files to Download');
        }
    });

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
    document.querySelector('#ConfirmSave').addEventListener('click', function (e) {
        const selected = document.querySelectorAll('.row-checkbox:checked');
        if (selected.length === 0) {
            e.preventDefault();
            saveModal.hide();
            showWarningModal('Please select files to Download');
        } else {
            hideModalAndShowLoading(e, "Downloading...");
        }
    });

        document.getElementById("toggleSidebar").addEventListener("click", function () {
            document.getElementById("sidebar").classList.toggle("active");
            document.getElementById("main-content").classList.toggle("active");
            document.getElementById("navbar").classList.toggle("active");
        });
        $('.select2').select2({ width: '100%' });
    
});


