$(document).ready(function () {
    const token = $('input[name="__RequestVerificationToken"]').val();

    const table = $('#users-table').DataTable({
        serverSide: true,
        processing: true,
        ordering: true,
        searching: true,
        ajax: {
            url: BASE_URL + '/user-management?handler=LoadData',
            type: 'POST',
            contentType: 'application/json',
            data: d => JSON.stringify(d),
            headers: { "RequestVerificationToken": token }
        },
        columns: [
            { data: 'name', name: 'Name' },
            { data: 'email', name: 'Email' },
            { data: 'role', name: 'Role' },
            { data: 'maintenance_area', name: 'Maintenance Area' },
            { data: 'discipline', name: 'Discipline' },
            {
                data: 'status',
                name: 'Status',
                render: function (data) {
                    return data
                        ? '<span class="badge bg-success">Active</span>'
                        : '<span class="badge bg-danger">Inactive</span>';
                }
            },
            {
                data: 'id',
                name: 'Actions',
                orderable: false,
                className: 'text-end',
                render: function (data) {
                    return `
                        <a asp-page="/user-management/edit/${data}" class="btn btn-sm btn-soft-primary me-1">
                            <i class="bx bx-edit"></i>
                        </a>
                        <button class="btn btn-sm btn-soft-danger btn-delete" data-id="${data}">
                            <i class="bx bx-trash"></i>
                        </button>
                    `;
                }
            }
        ],
        dom: "rt<'row px-2 py-3'<'col-sm-12 col-md-5'i><'col-sm-12 col-md-7'p>>",
        language: {
            processing: '<div class="spinner-border text-primary" role="status"><span class="visually-hidden">Loading...</span></div>'
        }
    });

    // Custom Search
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

    // Delete Action
    $('#users-table').on('click', '.btn-delete', function () {
        const id = $(this).data('id');
        Swal.fire({
            title: 'Are you sure?',
            text: "You won't be able to revert this!",
            icon: 'warning',
            showCancelButton: true,
            confirmButtonColor: '#3085d6',
            cancelButtonColor: '#d33',
            confirmButtonText: 'Yes, delete it!'
        }).then((result) => {
            if (result.isConfirmed) {
                $.ajax({
                    url: BASE_URL + '/user-management?handler=Delete',
                    type: 'POST',
                    data: { id: id },
                    headers: { "RequestVerificationToken": token },
                    success: function (response) {
                        if (response.success) {
                            Swal.fire(
                                'Deleted!',
                                'User has been deleted.',
                                'success'
                            );
                            table.ajax.reload();
                        } else {
                            Swal.fire(
                                'Error!',
                                response.message || 'Something went wrong.',
                                'error'
                            );
                        }
                    },
                    error: function () {
                        Swal.fire(
                            'Error!',
                            'Something went wrong.',
                            'error'
                        );
                    }
                });
            }
        });
    });
});
