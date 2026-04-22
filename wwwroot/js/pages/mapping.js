$(document).ready(function () {
    const token = $('input[name="__RequestVerificationToken"]').val();
    const canDelete = ($('#can-delete-mapping').val() || '0') === '1';
    let filterDiscIds = [];
    let filterTypeIds = [];
    let filterUnitIds = [];
    let filterProgress = '';

    const initialDiscSelect = document.getElementById('filterDiscipline');
    filterDiscIds = Array.from(initialDiscSelect?.selectedOptions || []).map(o => o.value).filter(Boolean);

    const typeElement = document.getElementById('filterEquipmentType');
    const typeChoices = typeElement?._choicesInstance;

    async function refreshEquipmentTypesByDiscipline(disciplineIds) {
        if (!typeChoices) return;

        const prevSelected = Array.from(typeElement?.selectedOptions || [])
            .map(o => o.value)
            .filter(Boolean);

        const qs = (Array.isArray(disciplineIds) && disciplineIds.length)
            ? `&disciplineIds=${disciplineIds.join('&disciplineIds=')}`
            : '';

        let data;
        try {
            const res = await fetch(BASE_URL + `/equipment/mapping?handler=FilterByDiscipline${qs}`);
            data = await res.json();
        } catch {
            return;
        }

        const types = Array.isArray(data?.equipmentTypes) ? data.equipmentTypes : [];
        typeChoices.clearChoices();
        typeChoices.setChoices(
            types.map(x => ({ value: x.id.toString(), label: x.name })),
            'value',
            'label',
            true
        );

        const allowed = new Set(types.map(t => t.id.toString()));
        prevSelected
            .filter(v => allowed.has(v.toString()))
            .forEach(v => typeChoices.setChoiceByValue(v.toString()));
    }

    $('#filterDiscipline').on('change', function () {
        const selected = Array.from(this.selectedOptions).map(o => o.value).filter(Boolean);
        refreshEquipmentTypesByDiscipline(selected);
    });

    refreshEquipmentTypesByDiscipline(filterDiscIds);

    const initialProgress = new URLSearchParams(window.location.search).get('progress');
    if (initialProgress) {
        filterProgress = initialProgress;
        const progressSelect = document.getElementById('filterProgress');
        if (progressSelect) {
            progressSelect.value = initialProgress;
            progressSelect.dispatchEvent(new Event('change', { bubbles: true }));
        }
    }

    const columns = [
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
            render: function (data, type, row) {
                return `<a class="text-primary" href="/equipment/mapping/${row.id}" target="_blank" rel="noopener noreferrer">${data}</a>`;
            }
        },
        { data: 'unitCode', name: 'Unit Area Code' },
        { data: 'unit', name: 'Unit Area' },
        { data: 'type', name: 'Equipment Type' },
        {
            data: 'totalIssues',
            name: 'Total Issues',
            className: 'text-center',
            render: function (data) {
                const val = Number(data) || 0;
                return `<span class="badge rounded-pill ${val > 0 ? 'bg-danger' : 'bg-secondary'}">${val}</span>`;
            }
        },
        {
            data: 'progress',
            name: 'Progress Mapping',
            render: function (data) {
                const pct = Math.floor(Number(data) || 0);
                const barClass = pct >= 100 ? 'bg-success' : 'bg-primary';
                const textClass = pct >= 100 ? 'text-success' : 'text-muted';
                return `
                        <div class="d-flex align-items-center justify-content-between">
                            <div class="progress progress-sm flex-grow-1 me-2">
                                <div class="progress-bar ${barClass}" role="progressbar" style="width:${pct}%;" aria-valuenow="${pct}" aria-valuemin="0" aria-valuemax="100"></div>
                            </div>
                            <span class="small ${textClass}">${pct}%</span>
                        </div>
                    `;
            }
        },
        { data: 'managerDate', name: 'Finalization Date by Manager', className: 'text-center' }
    ];

    if (canDelete) {
        columns.push({
            data: null,
            name: '#',
            orderable: false,
            searchable: false,
            className: 'text-center',
            render: function (data, type, row) {
                return `<button type="button" class="btn btn-soft-danger btn-sm btn-outlined-danger btn-delete-mapping" data-id="${row.id}" title="Delete this Equipment?"><i class="bx bx-trash"></i></button>`;
            }
        });
    }

    const table = $('#mapping-table').DataTable({
        serverSide: true,
        processing: true,
        ordering: true,
        searching: true,
        ajax: {
            url: '/equipment/mapping?handler=LoadData',
            type: 'POST',
            contentType: 'application/json',
            data: d => {
                d.discIds = filterDiscIds.join(',');
                d.typeIds = filterTypeIds.join(',');
                d.unitIds = filterUnitIds.join(',');
                d.progress = filterProgress;
                return JSON.stringify(d);
            },
            headers: { "RequestVerificationToken": token }
        },
        columns,
        dom: "rt<'row px-2 py-3'<'col-sm-12 col-md-5'i><'col-sm-12 col-md-7'p>>",
        initComplete: function () {
            const api = this.api();
            const container = $('#colvis-container');
            if (!container.length) return;

            container.empty();
            api.columns().every(function () {
                const column = this;
                const title = column.header().textContent;
                const idx = column.index();

                // Skip Image column for visibility toggle if desired, but standard is to show all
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

    $(document).on('change', '.col-toggle', function () {
        const idx = $(this).data('column');
        table.column(idx).visible($(this).is(':checked'));
    });

    $('#mapping-table tbody').on('click', 'tr', function (e) {
        // Prevent navigation if clicking on a link or button inside the row
        if ($(e.target).closest('a, button').length) return;

        const rowData = table.row(this).data();
        if (rowData) {
            const url = `/equipment/mapping/${rowData.id}`;
            const link = document.createElement('a');
            link.href = url;
            link.target = '_blank';
            link.rel = 'noopener noreferrer';
            document.body.appendChild(link);
            link.click();
            link.remove();
        }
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
        const pSel = document.getElementById('filterProgress');

        filterDiscIds = Array.from(dSel?.selectedOptions || []).map(o => o.value).filter(Boolean);
        filterTypeIds = Array.from(tSel?.selectedOptions || []).map(o => o.value).filter(Boolean);
        filterUnitIds = Array.from(uSel?.selectedOptions || []).map(o => o.value).filter(Boolean);
        filterProgress = pSel?.value || '';

        table.ajax.reload(null, true);
    });

    $(document).on('click', '.btn-delete-mapping', async function (e) {
        e.preventDefault();
        const id = $(this).data('id');
        if (!id) return;

        let confirmed = false;
        if (window.Swal && Swal.fire) {
            const result = await Swal.fire({
                title: "Are you sure?",
                text: "This equipment will be deleted.",
                icon: "warning",
                showCancelButton: true,
                buttonStyling: false,
                customClass: {
                    confirmButton: "btn btn-secondary ms-2",
                    cancelButton: "btn btn-soft-secondary"
                },
                confirmButtonText: "Yes, delete it",
                cancelButtonText: "Cancel"
            });
            confirmed = !!result.isConfirmed;
        } else {
            confirmed = window.confirm('Delete this equipment?');
        }
        if (!confirmed) return;

        try {
            const res = await fetch(`/equipment/mapping?handler=Delete&id=${id}`, {
                method: 'POST',
                headers: { "RequestVerificationToken": token },
                credentials: 'same-origin'
            });
            const json = await res.json();
            if (!json?.success) {
                const msg = json?.message || 'Delete failed';
                if (window.Swal && Swal.fire) Swal.fire({ icon: 'error', title: 'Error', text: msg });
                return;
            }

            table.ajax.reload(null, false);

            if (window.Swal && Swal.fire) {
                Swal.fire({
                    title: "Deleted!",
                    text: "Equipment has been deleted.",
                    icon: "success",
                    timer: 1200,
                    showConfirmButton: false
                });
            }
        } catch (err) {
            if (window.Swal && Swal.fire) Swal.fire({ icon: 'error', title: 'Error', text: 'Failed to delete equipment.' });
        }
    });
});
