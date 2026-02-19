document.addEventListener("DOMContentLoaded", function () {
    let startDate = document.querySelector("#FAIR_START_DATE");
    let endDate = document.querySelector("#FAIR_END_DATE");
    let billStart = document.querySelector("#BILL_START_DATE");
    let billEnd = document.querySelector("#BILL_END_DATE");
    let previousStartDate = startDate ? startDate.value : "";
    let previousEndDate = endDate ? endDate.value : "";
    let previousbillStart = billStart ? billStart.value : "";
    let previousbillEnd = billEnd ? billEnd.value : "";
    var modalMessage = document.getElementById("modalMessage");
    var warningModalEl = document.getElementById("warningModal");
    var warningModal = new bootstrap.Modal(warningModalEl);
    let searchButton = document.getElementById("searchButton");
    let modalLoading = new bootstrap.Modal(document.getElementById("modal-loading"));
    const toggles = document.querySelectorAll(".toggle-form");
    const billCheckbox = document.getElementById("selectBillDate");
    const fairCheckbox = document.getElementById("selectFairDate");


    disableForm("#formFair", !fairCheckbox.checked);
    disableForm("#formBill", !billCheckbox.checked);

    toggles.forEach(chk => {
        chk.addEventListener("change", function () {
            toggles.forEach(other => {
                if (other !== this) {
                    other.checked = false;
                    disableForm(other.dataset.target, true);
                }
            });
            disableForm(this.dataset.target, !this.checked);
        });
    });

    function disableForm(formSelector, isDisabled) {
        const form = document.querySelector(formSelector);
        form.querySelectorAll("input, button").forEach(el => {
            if (el.type !== "checkbox") {
                el.disabled = isDisabled;
            }
        });
    }


    document.querySelectorAll('[data-bs-toggle="tooltip"]').forEach(function (tooltipTriggerEl) {
        new bootstrap.Tooltip(tooltipTriggerEl);
    });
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
     
        warningModal.show();
    }
    if (searchButton) {
        searchButton.addEventListener("click", function () {
            showModalLoading("Searching...");
        });
    }
    function checkEndDate() {
        if (startDate.value && endDate.value) {
            if (new Date(endDate.value) < new Date(startDate.value)) {
                showWarningModal("End Date cannot be less than Start Date.");
                endDate.value = previousEndDate;
            } else {
                previousEndDate = endDate.value;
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
            }
        }
    }

    function checkBillEnd() {
        if (billStart.value && billEnd.value) {
            if (new Date(billEnd.value) < new Date(billStart.value)) {
                showWarningModal("End Date cannot be less than Start Date.");
                billEnd.value = previousbillEnd;
            } else {
                previousbillEnd = billEnd.value;
            }
        }
    }

    function checkBillStart() {
        if (billStart.value && billEnd.value) {
             if (new Date(billStart.value) > new Date(billEnd.value)) {
                 showWarningModal("Start Date cannot be greater than End Date.");
                 billStart.value = previousbillStart;
             } else {
                 previousbillStart = billStart.value;
             }
        }
    }

    billStart.addEventListener("change", checkBillStart);
    billEnd.addEventListener("change", checkBillEnd);
    startDate.addEventListener("change", checkStartDate);
    endDate.addEventListener("change", checkEndDate);


    $(document).ready(function () {
        $(".open-modal").click(function () {

            var fileId = $(this).data("fileid");
            var bookId = $(this).data("bookid");    
            var fileType = $(this).data("filetype");

            $("#fileDetailModal").modal("show");

            $.ajax({
                url: "/FCM/Status/GetFileDetail",
                type: "GET",
                data: {
                    fileId: fileId,
                    bookId: bookId,  
                    fileType: fileType
                },
                success: function (response) {
                    $("#fileDetailContent").html(response);
                },
                error: function () {
                    $("#fileDetailContent").html("<p class='text-danger'>Error loading data.</p>");
                }
            });
        });


   
        document.getElementById("toggleSidebar").addEventListener("click", function () {
        document.getElementById("sidebar").classList.toggle("active");
        document.getElementById("main-content").classList.toggle("active");
        document.getElementById("navbar").classList.toggle("active");
        });
   

      
        $('.select2').select2({
          placeholder: "Select Fair Name",
          allowClear: true,
          width: '100%'
        });


        window.exportExcelSum = function () {
            processExport('/FCM/Status/ExportSummaryTableToExcel', "Generating Summary Excel...");
        };

        window.exportExcelDetail = function () {
            processExport('/FCM/Status/ExportDatailTableToExcel', "Generating Detail Excel...");
        };

        function processExport(url, loadingMessage) {
            const fairIds = $('.select2').val();
            const isBillDateChecked = $('#selectBillDate').is(':checked');
            const isFairDateChecked = $('#selectFairDate').is(':checked');
            const status = $('#statusSelect').val();

            const params = {
                status: status,
                fairIds: fairIds,
                startDate: isFairDateChecked ? $('#FAIR_START_DATE').val() : "",
                endDate: isFairDateChecked ? $('#FAIR_END_DATE').val() : "",
                billStart: isBillDateChecked ? $('#BILL_START_DATE').val() : "",
                billEnd: isBillDateChecked ? $('#BILL_END_DATE').val() : "",
                fairDesc: $('#fairDesc').val()?.trim() || "",
                selectedBillDate: isBillDateChecked,
                selectedFairDate: isFairDateChecked
            };

            const queryString = $.param(params, true);

            if (typeof showModalLoading === "function") {
                showModalLoading(loadingMessage);
            }

            window.location.href = url + '?' + queryString;

            setTimeout(() => {
                if (typeof modalLoading !== 'undefined' && modalLoading) {
                    modalLoading.hide();
                }
            }, 2000);
        }
    });
});
