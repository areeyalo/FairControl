document.addEventListener("DOMContentLoaded", function () {
 
    let startDate = document.querySelector("#FAIR_START_DATE");
    let endDate = document.querySelector("#FAIR_END_DATE");
    let previousStartDate = startDate ? startDate.value : "";
    let previousEndDate = endDate ? endDate.value : "";
    var saveModalEl = document.getElementById("saveModal");
    var saveModal = new bootstrap.Modal(saveModalEl);
    let modalLoading = new bootstrap.Modal(document.getElementById("modal-loading"));
    var modalMessage = document.getElementById("modalMessage");
    var warningModalEl = document.getElementById("warningModal");
    var warningModal = new bootstrap.Modal(warningModalEl);
    let searchButton = document.getElementById("searchButton");

    
    document.querySelector('#saveModal').addEventListener('click', function () {
        var selectedBooks = [];

        document.querySelectorAll('.row-checkbox:checked').forEach(function (checkbox) {
            selectedBooks.push(checkbox.value);
        });

        if (selectedBooks.length > 0) {
            document.getElementById('selectedBookIds').value = selectedBooks.join(',');
            saveModal.show();
        } else {
            showWarningModal('Please select files to approve');
        }
    });

    document.querySelector('#ConfirmSave').addEventListener('click', function (e) {
        const selected = document.querySelectorAll('.row-checkbox:checked');
        if (selected.length === 0) {
            e.preventDefault();
            saveModal.hide();
            showWarningModal('Please select files to approve');
        } else {
            hideModalAndShowLoading(e, "Saving...");
        }
    });

    document.querySelector('#selectAllCheckbox').addEventListener("change", function () {
        const checked = this.checked;
        var rowCheckboxes = document.querySelectorAll('.row-checkbox');
        rowCheckboxes.forEach(function (checkbox) {
            checkbox.checked = checked;
        });
        setTimeout(() => modalLoading.hide(), 500);
    });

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
    $(document).ready(function () {
        $(".open-modal").click(function () {
            var fileId = $(this).data("fileid");
            var fileType = $(this).data("filetype"); 

            $("#fileDetailModal").modal("show");

            $.ajax({
                url: "/FCM/Approved/GetFileDetail",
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


