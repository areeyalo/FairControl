document.addEventListener("DOMContentLoaded", function () {
    const fairSelect = document.getElementById("SelectFairItem");
    const selectAllCheckbox = document.getElementById("selectAllCheckbox");
    const rowCheckboxes = document.querySelectorAll(".row-checkbox");

    if (fairSelect) {
        const initialFairId = fairSelect.value;
        if (initialFairId) {
            updateFairSummary(initialFairId);
            
        }
    }

   
    $(document).on("change", "#SelectFairId", function () {
        const selectedFairId = this.value;
        if (selectedFairId) {
            updateFairSummary(selectedFairId);
           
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
    function updateFairSummary(fairId) {

        fetch(`/Approved/GetFairSummary?fairId=${fairId}`)
            .then(response => response.json())
            .then(data => {
    
                if (data) {
                    document.getElementById("totalBill").innerText = data.totalBill || 0;
                    document.getElementById("totalQty").innerText = data.totalQty || 0;
                    document.getElementById("totalAmount").innerText = data.totalAmount || 0;
                    document.getElementById("totalBillTax").innerText = data.totalBillTax || 0;

                    
                } else {
                    console.error("Invalid data received:", data);
                }
            })
            .catch(error => {
                console.error("Error fetching data:", error);
            });
    }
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
    

        $('.select2').select2({ width: '100%' });
    });
});


