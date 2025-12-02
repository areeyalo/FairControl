document.addEventListener("DOMContentLoaded", function () {
 
    let startDate = document.querySelector("#FAIR_START_DATE");
    let endDate = document.querySelector("#FAIR_END_DATE");
    let previousStartDate = startDate ? startDate.value : "";
    let previousEndDate = endDate ? endDate.value : "";
    const approveButton = document.querySelector('#approveButton'); 
    const saveForm = document.querySelector('#saveForm');
    const saveModalEl = document.getElementById('saveModal');
    const saveModal = bootstrap.Modal.getOrCreateInstance(saveModalEl);
    const rejectButton = document.querySelector('#btnReject');
    const rejectModalElement = document.getElementById('rejectModal');
    const rejectModal = bootstrap.Modal.getOrCreateInstance(rejectModalElement);
    let modalLoading = new bootstrap.Modal(document.getElementById("modal-loading"));
    var modalMessage = document.getElementById("modalMessage");
    var warningModalEl = document.getElementById("warningModal");
    var warningModal = new bootstrap.Modal(warningModalEl);
    let searchButton = document.getElementById("searchButton");
    const selectAll = document.querySelector('#selectAllCheckbox');


    function getSelectedBooks() {
        return Array.from(document.querySelectorAll('.row-checkbox:checked'))
            .map(cb => cb.value);
    }

    approveButton?.addEventListener('click', function () {
        const selectedBooks = getSelectedBooks();
        if (selectedBooks.length === 0) {
            showWarningModal('Please select files to approve');
            return;
        }


        const incorrectSelected = Array.from(document.querySelectorAll('.row-checkbox:checked'))
            .filter(cb => cb.dataset.incorrect === 'true')
            .map(cb => ({
                id: cb.value,
                bookNo: cb.dataset.bookno || cb.value
            }));


        document.getElementById('selectedBookIds').value = selectedBooks.join(',');
        document.getElementById('incorrectBookIds').value = incorrectSelected.map(x => x.id).join(',');


        const noteSection = document.getElementById('noteSection');
        const incorrectWarning = document.getElementById('incorrectWarning');
        const normalApproveText = document.getElementById('normalApproveText');
        const noteInput = document.getElementById('ApprovedNote');
        const incorrectBookList = document.getElementById('incorrectBookList');

        noteSection.classList.add('d-none');
        incorrectWarning.classList.add('d-none');
        normalApproveText.classList.add('d-none');

        if (incorrectSelected.length > 0) {

            const bookNos = incorrectSelected.map(x => x.bookNo).join(', ');
            incorrectBookList.textContent = bookNos;

            noteSection.classList.remove('d-none');
            incorrectWarning.classList.remove('d-none');
            noteInput?.setAttribute('required', 'required');
        } else {
            normalApproveText.classList.remove('d-none');
            noteInput?.removeAttribute('required');
        }

        saveModal.show();
    });


    saveForm?.addEventListener('submit', function (e) {
        const selected = document.querySelectorAll('.row-checkbox:checked');
        if (selected.length === 0) {
            e.preventDefault();
            showWarningModal('Please select files to approve');
            return;
        }

        const noteInput = document.querySelector('#ApprovedNote');
        if (noteInput && noteInput.hasAttribute('required') && !noteInput.value.trim()) {
            e.preventDefault();
            showWarningModal('กรุณากรอกหมายเหตุ');
            return;
        }

        hideModalAndShowLoading(e, "Saving...");
        saveModal.hide();
    });

    rejectButton?.addEventListener('click', function () {
        const selectedBooks = getSelectedBooks();

        if (selectedBooks.length > 0) {
            document.getElementById('selectedBookIdsReject').value = selectedBooks.join(',');
            rejectModal.show();
        } else {
            showWarningModal('Please select files to reject');
        }
    });


    selectAll?.addEventListener("change", function () {
        const checked = this.checked;
        document.querySelectorAll('.row-checkbox').forEach(cb => {
            cb.checked = checked;
        });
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


