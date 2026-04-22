$(document).ready(function () {
    const tableElement = document.getElementById("unit-area-table");
    if (!tableElement) return;

    const token = $('input[name="__RequestVerificationToken"]').val();

    const table = $(tableElement).DataTable({
        serverSide: true,
        processing: true,
        searching: true, // we handle search via custom input, but keep this true for internal logic or if we want standard search
        dom: "rt<'row mx-0 px-2 py-2'<'col-sm-12 col-md-5'i><'col-sm-12 col-md-7'p>>",
        ajax: {
            url: '?handler=LoadData',
            type: 'POST',
            contentType: 'application/json',
            headers: { "RequestVerificationToken": token },
            data: function (d) {
                // Custom search input
                d.search.value = $('#search-input').val();
                return JSON.stringify(d);
            }
        },
        columns: [
            { data: 'code', name: 'Code' },
            { data: 'name', name: 'Name' },
            {
                data: 'status',
                name: 'Status',
                className: 'text-center',
                render: function (data) {
                    return data
                        ? '<span class="badge badge-soft-success">Aktif</span>'
                        : '<span class="badge badge-soft-danger">Non Aktif</span>';
                }
            },
            {
                data: 'id',
                name: 'Id',
                className: 'text-end',
                orderable: false,
                render: function (data) {
                    return `
                        <a class="btn btn-sm btn-outline-primary" href="/unit-area/edit/${data}">Edit</a>
                        <button class="btn btn-sm btn-outline-danger btn-delete" data-id="${data}">Delete</button>
                    `;
                }
            }
        ],
        order: [[0, "asc"]],
        language: {
            emptyTable: "No data available",
            info: "Showing _START_ to _END_ of _TOTAL_ entries",
            paginate: {
                previous: "<i class='bx bx-chevron-left'></i>",
                next: "<i class='bx bx-chevron-right'></i>"
            }
        }
    });

    // Custom Search
    $('#search-input').on('keyup', function () {
        table.search(this.value).draw();
    });

    // Delete Action
    $(document).on('click', '.btn-delete', function () {
        const id = $(this).data('id');
        Swal.fire({
            title: "Yakin hapus Unit Area?",
            text: "Unit area yang dihapus tidak bisa dikembalikan.",
            icon: "warning",
            showCancelButton: true,
            confirmButtonText: "Ya, hapus!",
            cancelButtonText: "Batal"
        }).then((result) => {
            if (result.isConfirmed) {
                $.ajax({
                    url: `?handler=Delete&id=${id}`,
                    type: 'POST',
                    headers: { "RequestVerificationToken": token },
                    success: function (res) {
                        if (res.success) {
                            Swal.fire("Berhasil!", "Unit Area berhasil dihapus.", "success");
                            table.ajax.reload();
                        } else {
                            Swal.fire("Gagal!", res.message || "Terjadi kesalahan.", "error");
                        }
                    },
                    error: function () {
                        Swal.fire("Error!", "Terjadi kesalahan pada server.", "error");
                    }
                });
            }
        });
    });
});
