document.addEventListener("DOMContentLoaded", function () {
    const fairSelect = document.getElementById("SelectFairItem");
    const selectAllCheckbox = document.getElementById("selectAllCheckbox");
    const rowCheckboxes = document.querySelectorAll(".row-checkbox");
    var confirmSaveButton = document.getElementById("ConfirmSave");
 

    confirmSaveButton.addEventListener("click", function (event) {
        var checkboxes = document.querySelectorAll(".row-checkbox:checked");
        var warningModalEl = document.getElementById("warningModal");
        var saveModalEl = document.getElementById("saveModal");

        var warningModal = new bootstrap.Modal(warningModalEl);
        var saveModal = new bootstrap.Modal(saveModalEl);

       
        if (checkboxes.length === 0) {
            event.preventDefault(); 
            saveModalEl.classList.remove("show"); 
            document.body.classList.remove("modal-open");
            warningModal.show(); 
        } else {
            warningModalEl.classList.remove("show"); 
            document.body.classList.remove("modal-open");
            saveModal.show(); 
        }
    });

 

    selectAllCheckbox.addEventListener("change", function () {
        rowCheckboxes.forEach(checkbox => {
            checkbox.checked = selectAllCheckbox.checked;
        });
    });

    
    rowCheckboxes.forEach(checkbox => {
        checkbox.addEventListener("change", function () {
            const allChecked = [...rowCheckboxes].every(chk => chk.checked);
            selectAllCheckbox.checked = allChecked;
        });
    });

    $(document).ready(function () {
        $(".open-modal").click(function () {
            var fileId = $(this).data("fileid");
            var fileType = $(this).data("filetype"); 

            $("#fileDetailModal").modal("show");

            $.ajax({
                url: "/Approved/GetFileDetail",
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


