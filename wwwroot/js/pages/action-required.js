$(document).ready(function () {
    const token = $('input[name="__RequestVerificationToken"]').val();

    let selectedEquipmentIds = new Set();
    let isStaff = undefined;

    const table = $('#table-action').DataTable({
        serverSide: true,
        processing: true,
        ordering: true,
        dom: "rt<'row px-2 py-3'<'col-sm-12 col-md-5'i><'col-sm-12 col-md-7'p>>",
        ajax: {
            url: BASE_URL + '/action-required?handler=LoadData',
            type: 'POST',
            contentType: 'application/json',
            data: d => JSON.stringify(d),
            headers: { "RequestVerificationToken": token },
            dataSrc: function (json) {
                isStaff = json.isStaff;
                return json.data;
            }
        },
        columns: [
            { 
                data: null, 
                orderable: false, 
                searchable: false,
                render: (data, type, row) => `<input type="checkbox" class="row-checkbox" value="${row.approvalId}">`
            },
            { 
                data: 'equipment', 
                name: 'Equipment' 
            },
            { 
                data: 'activity', 
                name: 'Activity' 
            },
            { 
                data: 'discipline', 
                name: 'Discipline' 
            },
            { 
                data: 'date', 
                name: 'Date',
                render: d => d ? new Date(d).toLocaleDateString('id-ID', { day: '2-digit', month: 'short', year: 'numeric' }) : "-"
            },
            { 
                data: 'status', 
                name: 'Status',
                orderable: false, 
                render: d => {
                    let cls = d.toLowerCase() === 'reject' ? 'danger' : 'warning';
                    let text = d.toLowerCase() === 'reject' ? 'Rejected' : 'Waiting for approval';
                    return `<span class="badge badge-outline-${cls} bg-soft-${cls} rounded-pill">${text}</span>`;
                }
            }
        ],
        drawCallback: function () {
            const api = this.api();
            $('.total-action').text(api.page.info().recordsTotal);

            $('.row-checkbox').each(function () {
                const id = $(this).val();
                $(this).prop('checked', selectedEquipmentIds.has(id));
            });

            updateSelectionUI();
        },
        initComplete: function () {
            const api = this.api();

            const dateHeader = isStaff ? 'Rejected Date' : 'Created Date';
            $(api.column(4).header()).text(dateHeader);

            const container = $('#colvis-container');
            container.empty();
            api.columns().every(function () {
                const column = this;
                const title = column.header().textContent;
                const idx = column.index();

                const li = $(`
                    <li>
                        <div class="dropdown-item d-flex align-items-center justify-content-between" style="cursor:pointer; min-width:200px;">
                            <span>${title}</span>
                            <div class="form-check m-0">
                                <input class="form-check-input col-toggle" type="checkbox" data-column="${idx}" ${column.visible() ? 'checked' : ''}>
                            </div>
                        </div>
                    </li>
                `).appendTo(container);

                li.on('click', function (e) {
                    e.stopPropagation();
                    const checkbox = $(this).find('.col-toggle');
                    const isChecked = !checkbox.prop('checked');
                    checkbox.prop('checked', isChecked);
                    column.visible(isChecked);
                });
            });
        }
    });

    function updateSelectionUI() {
        const total = $('.row-checkbox').length;
        const checked = $('.row-checkbox:checked').length;

        $('#select-all').prop('checked', total > 0 && total === checked);
        $('#btnApproved').toggleClass('d-none', selectedEquipmentIds.size === 0);
    }

    $('#select-all').on('change', function (e) {
        e.stopPropagation();

        const isChecked = $(this).is(':checked');

        if (!isChecked) {
            selectedEquipmentIds.clear();
            $('.row-checkbox').prop('checked', false);
            updateSelectionUI();
            return;
        }

        $('.row-checkbox').each(function () {
            const id = $(this).val();
            $(this).prop('checked', true);
            selectedEquipmentIds.add(Number(id));
        });

        updateSelectionUI();
    });

    $('#table-action tbody').on('change', '.row-checkbox', function (e) {
        e.stopPropagation();
        const id = $(this).val();

        if ($(this).is(':checked')) {
            selectedEquipmentIds.add(Number(id));
        } else {
            selectedEquipmentIds.delete(Number(id));
        }

        updateSelectionUI();
    });

    $('#table-action tbody').on('click', 'tr', function (e) {
        if ($(e.target).is('input[type="checkbox"]')) return;

        const data = table.row(this).data();
        if (data && data.id) {
            window.location.href = `/equipment/mapping/${data.id}`;
        }
    });

    $('#table-action tbody').on('click', '.row-checkbox', function (e) {
        e.stopPropagation();
    });

    $(document).on('change', '.col-toggle', function () {
        const idx = $(this).data('column');
        table.column(idx).visible($(this).is(':checked'));
    });

    $('#btnApproved').on('click', function () {
        const ids = Array.from(selectedEquipmentIds);
        if (!ids.length) return;

        Swal.fire({
            title: 'CONFIRM APPROVAL?',
            html: `Do you want to approve selected activities?<br><strong>${ids.length} activities selected</strong>`,
            icon: 'warning',
            showCancelButton: true,
            confirmButtonText: 'Yes, approve all',
            cancelButtonText: 'Cancel',
            reverseButtons: true,
            customClass: {
                confirmButton: 'btn btn-secondary',
                cancelButton: 'btn btn-soft-secondary'
            }
        }).then((result) => {
            if (result.isConfirmed) {
                Swal.fire({
                    title: 'Processing...',
                    html: 'Please wait while the activities are being approved.',
                    allowOutsideClick: false,
                    allowEscapeKey: false,
                    didOpen: () => {
                        Swal.showLoading();
                    }
                });

                $.ajax({
                    url: '?handler=GlobalApproved',
                    type: 'POST',
                    contentType: 'application/json',
                    headers: { "RequestVerificationToken": token },
                    data: JSON.stringify(ids),
                    success: function(res) {
                        Swal.close();

                        if (res.success) {
                            selectedEquipmentIds.clear();
                            $('#select-all').prop('checked', false);
                            $('.row-checkbox').prop('checked', false);
                            $('#btnApproved').addClass('d-none');
                            Toastify({
                                text: res.message,
                                duration: 5000,
                                close: true,
                                gravity: "top",
                                position: "right",
                                stopOnFocus: true,
                                className: "bg-success",
                                style: { background: "none" }
                            }).showToast();
                            table.ajax.reload();
                        } else {
                            Toastify({
                                text: res.message || 'Failed to approve activities !',
                                duration: 5000,
                                close: true,
                                gravity: "top",
                                position: "right",
                                stopOnFocus: true,
                                className: "bg-danger",
                                style: { background: "none" }
                            }).showToast();
                        }
                    },
                    error: function(err) {
                        console.log(err);
                        Swal.close();
                        Toastify({
                                text: 'Internal server error, please try again later !',
                                duration: 5000,
                                close: true,
                                gravity: "top",
                                position: "right",
                                stopOnFocus: true,
                                className: "bg-danger",
                                style: { background: "none" }
                            }).showToast();
                    }
                });
            }
        });
    });

    $('#custom-search').on('keyup', function () {
        const value = $(this).val().trim();
        const helper = $('#search-helper');

        if (value.length === 0) {
            helper.addClass('d-none');
            table.search('').draw();
        } else if (value.length < 3) {
            helper.removeClass('d-none');
        } else {
            helper.addClass('d-none');
            table.search(value).draw();
        }
    });

});
