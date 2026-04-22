$(document).ready(function () {
    const token = $('input[name="__RequestVerificationToken"]').val();

    const table = $('#equipment-type-table').DataTable({
        serverSide: true,
        processing: true,
        ordering: true,
        searching: true,
        ajax: {
            url: '/equipment-type?handler=LoadData',
            type: 'POST',
            contentType: 'application/json',
            data: d => JSON.stringify(d),
            headers: { "RequestVerificationToken": token }
        },
        columns: [
            { data: 'name', name: 'Name' },
            { data: 'disciplineName', name: 'Discipline' },
            {
                data: 'status',
                name: 'Status',
                render: function (data) {
                    return data
                        ? '<span class="badge badge-soft-success">Active</span>'
                        : '<span class="badge badge-soft-danger">Inactive</span>';
                }
            },
            {
                data: null,
                orderable: false,
                className: 'text-end',
                render: function (data, type, row) {
                    return `
                        <a href="/equipment-type/edit/${row.id}" class="btn btn-sm btn-outline-primary me-1">Edit</a>
                        <button type="button" class="btn btn-sm btn-outline-danger btn-delete" data-id="${row.id}">Delete</button>
                    `;
                }
            }
        ],
        dom: "rt<'row px-2 py-3'<'col-sm-12 col-md-5'i><'col-sm-12 col-md-7'p>>",
        order: [[0, 'asc']]
    });

    $('#custom-search').on('input', function () {
        const val = $(this).val();
        const icon = $(this).prev('i');
        if (val && val.length > 0) {
            icon.hide();
            $(this).removeClass('ps-5');
        } else {
            icon.show();
            $(this).addClass('ps-5');
        }
        table.search(val).draw();
    });

    $(document).on('click', '.btn-delete', function () {
        const id = $(this).data('id');
        Swal.fire({
            title: "Are you sure?",
            text: "Deleted equipment type cannot be recovered.",
            icon: "warning",
            showCancelButton: true,
            confirmButtonText: "Yes, delete it!",
            cancelButtonText: "Cancel"
        }).then((result) => {
            if (result.isConfirmed) {
                $.ajax({
                    url: `/equipment-type?handler=Delete&id=${id}`,
                    type: 'POST',
                    headers: { "RequestVerificationToken": token },
                    success: function () {
                        table.ajax.reload();
                        Swal.fire("Deleted!", "Equipment type has been deleted.", "success");
                    },
                    error: function () {
                        Swal.fire("Error!", "Failed to delete equipment type.", "error");
                    }
                });
            }
        });
    });
});
