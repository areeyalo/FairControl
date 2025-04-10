document.addEventListener("DOMContentLoaded", function () {
    const fairSelect = document.getElementById("SelectFairItem");
    const selectAllCheckbox = document.getElementById("selectAllCheckbox");
    const rowCheckboxes = document.querySelectorAll(".row-checkbox");
    var confirmSaveButton = document.getElementById("ConfirmSave");
    let startDate = document.querySelector("#FAIR_START_DATE");
    let endDate = document.querySelector("#FAIR_END_DATE");
    let previousStartDate = startDate ? startDate.value : "";
    let previousEndDate = endDate ? endDate.value : "";
    var checkboxes = document.querySelectorAll(".row-checkbox:checked");
    var saveModalEl = document.getElementById("saveModal");
    var saveModal = new bootstrap.Modal(saveModalEl);
    var modalMessage = document.getElementById("modalMessage");
    var warningModalEl = document.getElementById("warningModal");
    var warningModal = new bootstrap.Modal(warningModalEl);




   
    document.querySelector('#saveModal').addEventListener('click', function () {
        var selectedBooks = [];

        
        document.querySelectorAll('.row-checkbox:checked').forEach(function (checkbox) {
            selectedBooks.push(checkbox.value); 
        });

        if (selectedBooks.length > 0) {
            document.getElementById('selectedBookIds').value = selectedBooks.join(',');
            saveModal.show();
        }
    }); 

    document.querySelector('#ConfirmSave').addEventListener('click', function (e) {
        const selected = document.querySelectorAll('.row-checkbox:checked');
        if (selected.length === 0) {
            e.preventDefault();
            saveModal.hide();  
            showWarningModal('Please select files to approved'); 
        }
    });
    document.querySelector('#selectAllCheckbox').addEventListener("change", function () {
        
        var rowCheckboxes = document.querySelectorAll('.row-checkbox');

       
        rowCheckboxes.forEach(function (checkbox) {
            checkbox.checked = document.querySelector('#selectAllCheckbox').checked;
        });
    });

    function showWarningModal(message) {
        if (modalMessage) {
            modalMessage.textContent = message;
        }
        saveModal.hide();
        warningModal.show();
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


