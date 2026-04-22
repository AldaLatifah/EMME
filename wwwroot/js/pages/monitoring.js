$(document).ready(function () {
    const token = $('input[name="__RequestVerificationToken"]').val();
    let filterDiscIds = [];
    let filterTypeIds = [];
    let filterUnitIds = [];

    // Parse URL parameters for status filter
    const urlParams = new URLSearchParams(window.location.search);
    const statusFilter = urlParams.get('status');

    const table = $('#monitoring-table').DataTable({
        serverSide: true,
        processing: true,
        ordering: true,
        searching: true,
        ajax: {
            url: BASE_URL + '/equipment/monitoring?handler=LoadData',
            type: 'POST',
            contentType: 'application/json',
            data: d => {
                d.discIds = filterDiscIds.join(',');
                d.typeIds = filterTypeIds.join(',');
                d.unitIds = filterUnitIds.join(',');
                d.status = statusFilter;
                return JSON.stringify(d);
            },
            headers: { "RequestVerificationToken": token }
        },
        columns: [
            { data: 'tag_number', name: 'Tag No' },
            { data: 'unit_area', name: 'Unit Area' },
            { data: 'type', name: 'Type' },
            // { 
            //     data: 'last_update', 
            //     name: 'Date',
            //     render: d => d ? new Date(d).toLocaleDateString('id-ID') : "-" 
            // },
            {
                data: 'status',
                name: 'Status'
            },
            { data: 'total_issue', name: 'Total Issue' },
            { data: 'total_repair', name: 'Total Active Repair' },
            { 
                data: 'progress_repair', 
                name: 'Progress Repair',
                className: 'text-center',
                render: function (data) {
                    const pct = Math.round(Number(data) * 100) / 100 || 0;
                    const barClass = pct >= 100 ? 'bg-success' : 'bg-primary';
                    const textClass = pct >= 100 ? 'text-success' : 'text-muted';


                    return  pct === 0 || pct === 100 ? "" : `
                            <div class="d-flex align-items-center justify-content-between">
                                <div class="progress progress-sm flex-grow-1 me-2">
                                    <div class="progress-bar ${barClass}" role="progressbar" style="width:${pct}%;" aria-valuenow="${pct}" aria-valuemin="0" aria-valuemax="100"></div>
                                </div>
                                <span class="small ${textClass}">${pct}%</span>
                            </div>
                        `;
                } 
            }
        ],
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

    $('#monitoring-table tbody').on('click', 'tr', function () {
        const rowData = table.row(this).data();
        if (rowData) {
            window.location.href = `/equipment/monitoring/${rowData.id}`;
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

    const typeElement = document.getElementById('filterEquipmentType');
    const typeChoices = typeElement._choicesInstance;

    $('#filterDiscipline').on('change', function () {

        const selected = Array.from(this.selectedOptions)
            .map(o => o.value)
            .filter(Boolean);

        if (!selected.length) {
            typeChoices.clearChoices();
            return;
        }

        fetch(BASE_URL + `/equipment/monitoring?handler=FilterByDiscipline&disciplineIds=${selected.join("&disciplineIds=")}`)
            .then(res => res.json())
            .then(data => {

                typeChoices.clearChoices();

                typeChoices.setChoices(
                    data.equipmentTypes.map(x => ({
                        value: x.id.toString(),
                        label: x.name
                    })),
                    'value',
                    'label',
                    true
                );
            });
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

}); 
