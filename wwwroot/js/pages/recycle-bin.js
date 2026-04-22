$(document).ready(function () {
    const token = $('input[name="__RequestVerificationToken"]').val();
    let filterDiscIds = [];
    let filterTypeIds = [];
    let filterUnitIds = [];

    const initialDiscSelect = document.getElementById('filterDiscipline');
    filterDiscIds = Array.from(initialDiscSelect?.selectedOptions || []).map(o => o.value).filter(Boolean);

    const table = $('#recycle-bin-table').DataTable({
        serverSide: true,
        processing: true,
        ordering: true,
        searching: true,
        ajax: {
            url: '/equipment/recycle-bin?handler=LoadData',
            type: 'POST',
            contentType: 'application/json',
            data: d => {
                d.discIds = filterDiscIds.join(',');
                d.typeIds = filterTypeIds.join(',');
                d.unitIds = filterUnitIds.join(',');
                return JSON.stringify(d);
            },
            headers: { "RequestVerificationToken": token }
        },
        columns: [
            {
                data: 'thumb',
                name: 'Image',
                orderable: false,
                render: function (data) {
                    return data
                        ? `<img src="${data}" alt="thumbnail" class="img-thumbnail" style="max-height:60px; object-fit:cover;" />`
                        : '<span class="text-muted">-</span>';
                }
            },
            {
                data: 'tag',
                name: 'Tag No',
                render: function (data) {
                    return `<span class="text-dark fw-medium">${data}</span>`;
                }
            },
            { data: 'unitCode', name: 'Unit Area Code' },
            { data: 'unitName', name: 'Unit Area Name' },
            { data: 'type', name: 'Equipment Type' },
            {
                data: null,
                name: 'Action',
                orderable: false,
                searchable: false,
                className: 'text-center',
                render: function (data, type, row) {
                    return `<button type="button" class="btn btn-soft-success btn-sm btn-outlined-success btn-restore-mapping" data-id="${row.id}" title="Restore this Equipment?"><i class="bx bx-undo"></i></button>`;
                }
            }
        ],
        dom: "rt<'row px-2 py-3'<'col-sm-12 col-md-5'i><'col-sm-12 col-md-7'p>>"
    });

    $('#custom-search').on('input', function (e) {
        const $this = $(this);
        const val = $this.val();
        const icon = $this.prev('i');
        if (val && val.length > 0) {
            icon.hide();
            $this.removeClass('ps-5');
        } else {
            icon.show();
            $this.addClass('ps-5');
        }
        table.search(val).draw();
    });

    $('#custom-search').on('keypress', function (e) {
        if (e.which === 13) {
            e.preventDefault();
            table.search($(this).val()).draw();
        }
    });

    $('#applyFilter').on('click', function () {
        const dSel = document.getElementById('filterDiscipline');
        const tSel = document.getElementById('filterEquipmentType');
        const uSel = document.getElementById('filterUnitArea');

        filterDiscIds = Array.from(dSel?.selectedOptions || []).map(o => o.value).filter(Boolean);
        filterTypeIds = Array.from(tSel?.selectedOptions || []).map(o => o.value).filter(Boolean);
        filterUnitIds = Array.from(uSel?.selectedOptions || []).map(o => o.value).filter(Boolean);

        table.ajax.reload(null, true);
    });

    $(document).on('click', '.btn-restore-mapping', async function (e) {
        e.preventDefault();
        const id = $(this).data('id');
        if (!id) return;

        let confirmed = false;
        if (window.Swal && Swal.fire) {
            const result = await Swal.fire({
                title: "Are you sure?",
                text: "This equipment will be restored.",
                icon: "warning",
                showCancelButton: true,
                buttonStyling: false,
                customClass: {
                    confirmButton: "btn btn-secondary ms-2",
                    cancelButton: "btn btn-soft-secondary"
                },
                confirmButtonText: "Yes, restore it",
                cancelButtonText: "Cancel"
            });
            confirmed = !!result.isConfirmed;
        } else {
            confirmed = window.confirm('Restore this equipment?');
        }
        if (!confirmed) return;

        try {
            const res = await fetch(`/equipment/recycle-bin?handler=Restore&id=${id}`, {
                method: 'POST',
                headers: { "RequestVerificationToken": token },
                credentials: 'same-origin'
            });
            const json = await res.json();
            if (!json?.success) {
                const msg = json?.message || 'Restore failed';
                if (window.Swal && Swal.fire) Swal.fire({ icon: 'error', title: 'Error', text: msg });
                return;
            }

            table.ajax.reload(null, false);

            if (window.Swal && Swal.fire) {
                Swal.fire({
                    title: "Restored!",
                    text: "Equipment has been restored.",
                    icon: "success",
                    timer: 1200,
                    showConfirmButton: false
                });
            }
        } catch (err) {
            console.error(err);
            if (window.Swal && Swal.fire) Swal.fire({ icon: 'error', title: 'Error', text: 'An unexpected error occurred.' });
        }
    });
});
