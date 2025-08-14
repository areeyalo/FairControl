document.addEventListener("DOMContentLoaded", function () {
    let startDate = document.querySelector("#FAIR_START_DATE");
    let endDate = document.querySelector("#FAIR_END_DATE");
    let previousStartDate = startDate ? startDate.value : "";
    let previousEndDate = endDate ? endDate.value : "";
    var modalMessage = document.getElementById("modalMessage");
    var warningModalEl = document.getElementById("warningModal");
    var warningModal = new bootstrap.Modal(warningModalEl);
    let searchButton = document.getElementById("searchButton");
    let modalLoading = new bootstrap.Modal(document.getElementById("modal-loading"));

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


    startDate.addEventListener("change", checkStartDate);
    endDate.addEventListener("change", checkEndDate);


    $(document).ready(function () {
    $(".open-modal").click(function () {
        var fileId = $(this).data("fileid");
        var fileType = $(this).data("filetype");

        $("#fileDetailModal").modal("show");

        $.ajax({
            url: "/FCM/Status/GetFileDetail",
            type: "GET",
            data: { fileId: fileId, fileType: fileType },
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
   

    $('.select2').select2({ width: '100%' });

    });
});
