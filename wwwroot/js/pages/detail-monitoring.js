class Monitoring {
    constructor(allowActivity = ALLOWED_ACTIVITY, allowRepair = ALLOWED_REPAIR) {
        this.wrapper = $('.monitoring-wrapper');
        this.canvases = {
            gi: $('.gi-canvas'),
            activity: $('.activity-canvas'),
            issue: $('.issue-canvas'),
            repair: $('.repair-canvas')
        };
        this.instances = {};
        this.tables = {};

        this.activityForm = $('#formActivity');
        this.newActivity = true;
        this.issueForm = $('#formIssue');
        this.repairForm = $('#formRepair');
        this.token = $('input[name="__RequestVerificationToken"]').val();

        this.allowActivity = allowActivity;
        this.allowRepair = allowRepair;

        this.max_size = 5 * 1024 * 1024;
        this.max_upload = 2;
        this.extensions = ['pdf', 'doc', 'docx', 'xls', 'xlsx', 'jpeg', 'jpg', 'png'];
        this.file_validation = /^[a-zA-Z0-9\s._-]+$/;
        this.repairActivityId = null;
        this.repairAttachments = [];
        this.equipmentStatus = typeof EQUIPMENT_STATUS !== 'undefined' ? Number(EQUIPMENT_STATUS) : 2;
    }

    init() {
        this.initCanvasEvents();
        this.initTabTables();
        this.activateFirstTab();
        this.initEquipmentStatusDropdown();
        this.initFormSubmits();
        this.initBasicInformation();
        this.initRepairAttachment();

        if (!this.allowActivity && !this.allowRepair) {
            $('#dropdownlist-status').addClass('visually-hidden');
            $('#btnAddActivity').prop('disabled', true);
            $('#btnAddIssue').prop('disabled', true);
            $('#btnAddRepair').prop('disabled', true);
        }

    }

    initTabTables() {
        const tabMap = {
            '#tab-updates': () => this.initActivityTable(),
            '#tab-issues': () => this.initIssueTable(),
            '#tab-repairs': () => this.initRepairTable()
        };

        Object.keys(tabMap).forEach(tabId => {
            $(`[href="${tabId}"]`).on('shown.bs.tab', () => tabMap[tabId]());
        });
    }

    activateFirstTab() {
        const firstTabEl = $('#activityTab a.nav-link.active, #activityTab a.nav-link').first();
        if (firstTabEl.length) {
            bootstrap.Tab.getOrCreateInstance(firstTabEl[0]).show();
            this.initActivityTable();
        }
    }

    createDataTable(selector, options = {}) {
        const defaultOptions = {
            pageLength: 10,
            lengthChange: false,
            searching: false,
            ordering: true,
            info: true,
            dom: "rt<'row mx-0 px-2 py-2'<'col-sm-12 col-md-5'i><'col-sm-12 col-md-7'p>>",
            language: {
                emptyTable: "No entries found",
                info: "Showing _START_ to _END_ of _TOTAL_ entries",
                paginate: {
                    previous: "<i class='bx bx-chevron-left'></i>",
                    next: "<i class='bx bx-chevron-right'></i>"
                }
            }
        };
        return $(selector).DataTable($.extend(true, defaultOptions, options));
    }

    initActivityTable() {
        if (this.tables.activity) return;

        this.tables.activity = this.createDataTable('#activity-table', {
            serverSide: true,
            processing: true,
            searching: true,
            ajax: {
                url: '?handler=LoadActivityData',
                type: 'POST',
                beforeSend: (xhr) => {
                    xhr.setRequestHeader("RequestVerificationToken", this.token);
                },
                data: (d) => {
                    d.EquipmentId = Number(EQUIPMENT_ID);
                    d.StartDate = $('#activity-date-start').val();
                    d.EndDate = $('#activity-date-end').val();
                }
            },
            columns: [
                { data: 'name', name: 'Name' },
                {
                    data: 'createdAt',
                    name: 'CreatedAt',
                    className: 'text-center',
                    render: function (data) {
                        if (!data) return '-';
                        let date = new Date(data);
                        return date.toLocaleDateString('id-ID', {
                            day: '2-digit',
                            month: '2-digit',
                            year: 'numeric'
                        });
                    }
                },
                { data: 'monitoring', name: 'Monitoring' },
                { data: 'itemToBeFollowUp', name: 'ItemToBeFollowUp' },
                { data: 'pic', name: 'Pic' }
            ],
            order: [[1, 'desc']],
            createdRow: (row, data) => {
                $(row).attr('data-id', data.id);
                $(row).addClass('cursor-pointer');
            }
        });

        $('#activity-table tbody').on('click', 'tr[data-id]', (e) => {
            const id = $(e.currentTarget).data('id');
            this.activityForm.attr('data-activity', id);
            this.loadActivityToForm(id);
        });

        $('#activity-search').on('input', (e) => {
            this.tables.activity.search($(e.target).val()).draw();
        });

        $('#activity-date-start, #activity-date-end').on('change', () => {
            this.tables.activity.draw();
        });

        $('#btnAddActivity').on('click', () => {
            this.activityForm.attr('data-activity', 0);
            this.activityForm[0].reset();

            this.activityForm.find('input, textarea').prop('disabled', false);
            this.activityForm.find('.activity-date').hide();
            this.activityForm.find('input[name="date"]').prop('disabled', true);
            this.activityForm.find('#btnSaveActivity').prop('disabled', false).show();

            this.activityForm.parent().find('#section-log-activities').empty();
            this.activityForm.find('#btnSaveActivity').prop('disabled', !this.allowActivity);
            this.openCanvas('activity');
        });
    }

    loadActivityToForm(id) {
        $.ajax({
            url: `?handler=GetActivity&activityId=${id}`,
            type: 'GET',
            success: (res) => {
                if (res && res.activity) {
                    const data = res.activity;
                    this.allowActivity = res.allowActivity;
                    this.allowRepair = res.allowRepair;

                    this.activityForm.find('input[name="monitoring"]').val(data.monitoring || data.Monitoring).prop('disabled', false);
                    this.activityForm.find('input[name="item"]').val(data.itemToBeFollowUp || data.ItemToBeFollowUp).prop('disabled', false);
                    this.activityForm.find('textarea[name="description"]').val(data.description || data.Description).prop('disabled', false);

                    const createdAt = data.createdAt || data.CreatedAt;
                    this.activityForm.find('.activity-date').show();
                    this.activityForm.find('input[name="date"]').val(createdAt.split('T')[0]).prop('disabled', false);
                
                    this.activityForm.find('input[name="pic"]').val(data.pic || data.Pic).prop('disabled', false);

                    this.resetAttachmentUI();

                    // Logs
                    const logContainer = this.activityForm.parent().find('#section-log-activities');
                    logContainer.empty();

                    if (res.logs && res.logs.length > 0) {
                        res.logs.forEach(log => {
                            const date = this.formatLogDate(log.createdAt || log.CreatedAt);
                            const note = log.note || log.Note;
                            const html = `
                                <div class="mb-3 border-bottom pb-2">
                                    <div class="small text-dark mb-1">${note}</div>
                                    <div class="text-secondary small" style="font-size: 0.75rem;">${date}</div>
                                </div>
                            `;
                            logContainer.append(html);
                        });
                    } else {
                        logContainer.html('<div class="text-muted small text-center">No logs found</div>');
                    }

                    if(this.allowRepair){
                        this.repairForm.find('#btnAddRepair').prop('disabled', false);
                        this.repairForm.find('#btn-repair-attachment').prop('disabled', false).show();
                        this.repairForm.find('.btn-delete-repair-file').prop('disabled', false).show();
                        
                        this.activityForm.find('#btn-choose-attachment').prop("disabled", true).hide();
                        this.activityForm.find('#btnSaveActivity').prop('disabled', true).hide();
                        this.activityForm.find('#btn-delete-attachment').prop('disabled', true).hide(); 
                    }

                    if(this.allowActivity){
                        this.activityForm.find('#btn-choose-attachment').prop("disabled", false).show();
                        this.activityForm.find('#btnSaveActivity').prop('disabled', false).show();
                        this.activityForm.find('#btn-delete-attachment').prop('disabled', false).show();  

                        this.repairForm.find('#btnAddRepair').prop('disabled', true);
                        this.repairForm.find('#btn-repair-attachment').prop('disabled', true).hide();
                        this.repairForm.find('.btn-delete-repair-file').prop('disabled', true).hide();
                    }

                    const attachmentPath = data.attachmentPath || data.AttachmentPath;
                    if (attachmentPath) this.setAttachment(attachmentPath);
                    this.openCanvas('activity');
                }
            },
            error: (err) => {
                console.error("Failed to load activity", err);
                this.showToast('Failed to load activity details', 'error');
            }
        });
    }

    resetAttachmentUI() {
        $('#activity-attachment, #issue-attachment').val('');
        $('#attachment-filename, #attachment-issue-filename').text('');
        $('#btn-download-attachment, #btn-download-issue-attachment').addClass('d-none');

        $('#attachment-info, #attachment-issue-info').addClass('invisible');
        $('#btn-choose-attachment, #btn-issue-attachment').removeClass('d-none');

        $('#attachment-error').hide().text('');
    }

    setAttachment(path) {
        if(path){
            const fileName = path.split('/').pop();

            $('#attachment-filename').text(fileName).attr("href", path);

            $('#btn-download-attachment')
                .removeClass('d-none')
                .attr('href', path)
                .attr('download', fileName);

            $('#attachment-info').removeClass('invisible');
            $('#btn-choose-attachment').prop('disabled', true).hide();
        }else{
            $('#btn-choose-attachment').prop('disabled', false).show();
        }
    }

    initIssueTable() {
        if (this.tables.issue) return;

        this.tables.issue = this.createDataTable('#issue-table', {
            ajax: {
                url: `?handler=IssueList&id=${typeof EQUIPMENT_ID !== 'undefined' ? EQUIPMENT_ID : 0}`,
                type: 'GET'
            },
            searching: true,
            columns: [
                { data: 'description' },
                { data: 'createdByName' },
                {
                    data: 'createdAt',
                    className: 'text-center',
                    render: function (data) {
                        if (!data) return '-';
                        let date = new Date(data);
                        return date.toLocaleDateString('id-ID', {
                            day: '2-digit',
                            month: '2-digit',
                            year: 'numeric'
                        });
                    }
                },
                {
                    data: 'closedAt',
                    className: 'text-center',
                    render: function (data) {
                        if (!data) return '-';
                        let date = new Date(data);
                        return date.toLocaleDateString('id-ID', {
                            day: '2-digit',
                            month: '2-digit',
                            year: 'numeric'
                        });
                    }
                },
                {
                    data: 'status',
                    render: function (data) {
                        return data
                            ? '<span class="badge bg-warning">OPEN</span>'
                            : '<span class="badge bg-success"><i class="bx bx-check"></i> CLOSED</span>';
                    }
                }
            ],
            createdRow: (row, data, dataIndex) => {
                $(row).attr('data-id', data.id);
                $(row).addClass('cursor-pointer');
            },
            order: [[2, 'desc']]
        });

        $('#issue-table tbody').on('click', 'tr', (e) => {
            const id = $(e.currentTarget).data('id');
            if (id) {
                this.loadIssueToForm(id);
            }
        });

        $('#issue-search').on('input', (e) => {
            this.tables.issue.search($(e.target).val()).draw();
        });
    }

    formatLogDate(dateString) {
        const date = new Date(dateString);
        const year = date.getFullYear();
        const month = String(date.getMonth() + 1).padStart(2, '0');
        const day = String(date.getDate()).padStart(2, '0');
        const hours = String(date.getHours()).padStart(2, '0');
        const minutes = String(date.getMinutes()).padStart(2, '0');
        const seconds = String(date.getSeconds()).padStart(2, '0');

        return `${year}-${month}-${day} ${hours}:${minutes}:${seconds}`;
    }

    GetRepairItem(activityId) {
        let self = this;
        const skeleton = [1, 2, 3].map(() => `
            <div class="d-flex justify-content-between align-items-center mb-2">
                <div class="d-flex align-items-center gap-2">
                    <div class="skeleton-circle"></div>
                    <div class="skeleton" style="width:120px;"></div>
                </div>
                <div class="d-flex gap-2">
                    <div class="skeleton" style="width:24px; height:24px;"></div>
                </div>
            </div>
        `).join('');

        $('#installment-container').html(skeleton);

        $('.view-mode').removeClass('d-none').addClass('d-flex');
        $('.edit-mode').addClass('d-none');

        self.openCanvas('repair');

        $.get('?handler=RepairItem', {
            EquipmentId: Number(EQUIPMENT_ID),
            ItemId: Number(activityId)
        }, function (res) {
            if (!res.success) {
                self.showToast(res.message, 'error');
                return;
            }

            const itemObj = res.data;
            self.allowActivity = itemObj.allowActivity;
            self.allowRepair = itemObj.allowRepair;

            self.repairAttachments = itemObj.attachments || [];
            self.renderRepairAttachments();

            $('.view-title').text(itemObj.repair.title || "Write the title here...");
            $('.view-notes').text(itemObj.repair.notes || "Write the notes here...");

            $('input[name="Title"]')
                .val(itemObj.repair.title)
                .attr('data-id', itemObj.repair.id);

            $('textarea[name="Notes"]')
                .val(itemObj.repair.notes)
                .attr('data-id', itemObj.repair.id);

            if (self.allowRepair) {
                $(".edit-action").show();
            } else {
                $(".edit-action").hide();
            }

            let htmlInstallments = '';

            if (itemObj.installments && itemObj.installments.length > 0) {
                itemObj.installments.forEach(ins => {
                    const isChecked = ins.status ? 'checked' : '';
                    const labelClass = ins.status ? 'text-dark fw-bold' : 'text-muted';

                    htmlInstallments += `
                        <div class="form-check form-todo ps-4 mb-2">
                            <input type="checkbox"
                                class="form-check-input rounded-circle mt-0 fs-18 installment-cb"
                                data-id="${ins.id}"
                                ${isChecked}>
                            <label class="form-check-label ${labelClass}">
                                ${ins.name}
                            </label>
                        </div>
                    `;
                });

                $('#installment-container')
                    .hide()
                    .html(htmlInstallments)
                    .fadeIn(500);

                self.updateSequenceInstallmentCheck();
            } else {
                $('#installment-container').html(
                    '<small class="fst-italic text-muted">No Installments Found</small>'
                );
            }
            $('#section-log-repair').empty();
            let htmlLogs = '';

            if (itemObj.logs && itemObj.logs.length > 0) {
                itemObj.logs.forEach(log => {
                    const formattedDate = self.formatLogDate(log.createdAt);

                    htmlLogs += `
                        <div class="mb-3 small">
                            ${log.note}<br>
                            <small class="text-secondary">${formattedDate}</small>
                        </div>
                    `;
                });
            } else {
                htmlLogs = `
                    <small class="fst-italic text-muted text-center d-block">
                        No Repair Logs Found
                    </small>
                `;
            }

            $('#section-log-repair').html(htmlLogs);
        });
    }

    uploadRepairFiles(repairActivityId, files){
        const self = this;
        const formData = new FormData();
        formData.append('repairActivityId', repairActivityId);
        files.forEach(f => formData.append('files', f));

        $.ajax({
            url: '?handler=UploadRepairAttachment',
            type: 'POST',
            headers: { 'RequestVerificationToken': self.token },
            data: formData,
            processData: false,
            contentType: false,
            success: function(res){
                if(!res.success){
                    self.showToast(res.message || 'Upload failed', 'error');
                    return;
                }

                if(!Array.isArray(self.repairAttachments)) self.repairAttachments = [];
                self.repairAttachments.push(...res.data);
                self.renderRepairAttachments();
                self.showToast('File uploaded successfully', 'success');
            },
            error: function(){
                self.showToast('Internal server error, please try again later!', 'error');
            }
        });
    }

    renderRepairAttachments(){
        const container = $('#repair-attachment-info');
        container.empty();

        const btnRepairAttachment = $('#btn-repair-attachment');
        
        if(!this.repairAttachments || this.repairAttachments.length === 0 && this.allowRepair){
            container.addClass('invisible');
            btnRepairAttachment.prop("disabled", false).show();
            return;
        }

        this.repairAttachments.forEach(file => {
            console.log(file);
            container.append(`
                <div class="d-flex justify-content-between align-items-center gap-2 mt-1 ps-0 pe-0">
                    <a href="${file.path}" target="_blank" class="text-secondary small text-break">${file.name}</a>
                    <div class="gap-1">
                        ${
                            this.allowRepair ? 
                            `
                                <a href="javascript:void(0);" class="text-primary btn-delete-repair-file" data-id="${file.id}" title="Delete attachment document?">
                                    <i class="bx bx-trash fs-5"></i>
                                </a>
                            `: ``
                        }
                        ${
                            file.path ?
                            `
                                <a href="${file.path}" id="btn-download-repair-attachment" class="text-primary" title="Download attachment document">
                                    <i class="bx bx-download fs-5"></i>
                                </a>
                            `: ``
                        }
                    </div>
                </div>
            `);
        });

        container.removeClass('invisible');
    }

    initRepairAttachment() {
        const self = this;

        $(document).off('click', '#btn-repair-attachment').on('click', '#btn-repair-attachment', function(e){
            e.preventDefault();
            e.stopPropagation();
            e.stopImmediatePropagation();

            $('#repair-attachment').trigger('click');
            return false;
        });

        $(document).off('change', '#repair-attachment').on('change', '#repair-attachment', function(e){
            e.preventDefault();
            e.stopPropagation();
            e.stopImmediatePropagation();

            const files = Array.from(this.files);
            if(!self.repairActivityId){
                self.showToast('Repair activity is not defined!', 'error');
                this.value = '';
                return;
            }

            const total = (self.repairAttachments?.length || 0) + files.length;
            if(total > self.max_upload){
                self.showToast(`Maximum ${self.max_upload} attachments allowed`, 'error');
                this.value = '';
                return;
            }

            for(const file of files){
                const ext = file.name.split('.').pop().toLowerCase();
                if(!self.extensions.includes(ext)){
                    self.showToast(`Invalid file type of ${file.name}. Allowed formats : ${self.extensions.join(", ")} only.`, 'error');
                    this.value = '';
                    return;
                }
                if(file.size > self.max_size){
                    self.showToast(`File too large: ${file.name} (max 5MB)`, 'error');
                    this.value = '';
                    return;
                }
            }

            self.uploadRepairFiles(self.repairActivityId, files);
            this.value = '';
            return false;
        });

        $(document).off('click', '.btn-delete-repair-file').on('click', '.btn-delete-repair-file', function(e){
            e.preventDefault();
            e.stopPropagation();
            e.stopImmediatePropagation(); 

            const fileId = $(this).data('id');
            const $btn = $(this);

            Swal.fire({
                icon: 'warning',
                title: 'Confirm Delete',
                text: 'Are you sure you want to delete this attachment?',
                showCancelButton: true,
                reverseButtons: true,
                confirmButtonText: 'Yes, delete it!',
                buttonsStyling: false,
                customClass: { confirmButton: 'btn btn-danger', cancelButton: 'btn btn-soft-secondary' }
            }).then((result) => {
                if (result.isConfirmed) {
                    $btn.prop('disabled', true).html('<span class="spinner-border spinner-border-sm"></span>');

                    $.ajax({
                        url: '?handler=DeleteRepairAttachment',
                        type: 'POST',
                        data: { id: fileId },
                        headers: { 'RequestVerificationToken': self.token },
                        success: function(res){
                            if(res.success){
                                self.repairAttachments = self.repairAttachments.filter(x => x.id !== fileId);
                                self.renderRepairAttachments();
                                self.showToast('File deleted', 'success');
                            } else {
                                self.showToast(res.message, 'error');
                                $btn.prop('disabled', false).html('<i class="bx bx-trash fs-5"></i>');
                            }
                        },
                        error: function() {
                            self.showToast('Error deleting file', 'error');
                            $btn.prop('disabled', false).html('<i class="bx bx-trash fs-5"></i>');
                        }
                    });
                }
            });
            
            return false;
        });
    }

    initRepairTable() {
        let self = this;
        if (this.tables.repair) return;

        this.tables.repair = this.createDataTable('#repair-table', {
            serverSide: true,
            processing: true,
            searching: true,
            ajax: {
                url: '?handler=LoadRepairData',
                type: 'POST',
                beforeSend: (xhr) => {
                    xhr.setRequestHeader("RequestVerificationToken", this.token);
                },
                data: (d) => {
                    d.EquipmentId = Number(EQUIPMENT_ID);
                }
            },
            columns: [
                { data: 'title', name: 'Title' },
                {
                    data: 'startDate',
                    name: 'StartDate',
                    className: 'text-center',
                    render: function (data) {
                        if (!data) return '-';
                        let date = new Date(data);
                        return date.toLocaleDateString('id-ID', {
                            day: '2-digit',
                            month: '2-digit',
                            year: 'numeric'
                        });
                    }
                },
                {
                    data: 'endDate',
                    name: 'EndDate',
                    className: 'text-center',
                    render: function (data) {
                        if (!data) return '-';
                        let date = new Date(data);
                        return date.toLocaleDateString('id-ID', {
                            day: '2-digit',
                            month: '2-digit',
                            year: 'numeric'
                        });
                    }
                },
                { data: 'notes', name: 'Notes' },
                {
                    data: 'repairStatus',
                    name: 'RepairStatus',
                    className: 'text-center',
                    render: function (data) {
                        return `<span>${data}</span>`;
                    }
                },
                {
                    data: 'timeStatus',
                    name: 'TimeStatus',
                    className: 'text-center',
                    render: function (data) {
                        return `<span class="badge rounded-pill bg-${data === 'ONTIME' ? 'success' : data === 'LIGHT DELAY' ? 'warning': 'danger'}">${data}</span>`;
                    }
                },
                {
                    data: 'progress',
                    name: 'Progress',
                    className: 'text-center',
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
                }
            ],
            createdRow: (row, data, dataIndex) => {
                $(row).attr('data-id', data.id);
            },
            order: [[1, 'desc']]
        });

        $('#repair-search').on('input', (e) => {
            const $this = $(e.currentTarget);
            const val = $this.val();

            if (val.length > 0) {
                $this.prev('i').hide();
                $this.removeClass('ps-4');
            } else {
                $this.prev('i').show();
                $this.addClass('ps-4');
                this.tables.repair.search("").draw();
            }
        });

        $('#repair-search').on('keypress', (e) => {
            if (e.which == 13) {
                this.tables.repair.search($(e.currentTarget).val()).draw();
            }
        });

        $(document).on('click', '#repair-table tbody tr', function (e) {
            e.preventDefault();
            e.stopPropagation();
            const itemId = $(this).data("id");
            self.repairActivityId = Number(itemId);
            $("#formRepair").attr("data-repair", itemId);

            const skeleton = [1, 2, 3].map(() => `
                <div class="d-flex justify-content-between align-items-center mb-2">
                    <div class="d-flex align-items-center gap-2">
                        <div class="skeleton-circle"></div>
                        <div class="skeleton" style="width:120px;"></div>
                    </div>
                    <div class="d-flex gap-2">
                        <div class="skeleton" style="width:24px; height:24px;"></div>
                    </div>
                </div>
            `).join('');

            $('#installment-container').html(skeleton)

            $('.view-mode').removeClass('d-none').addClass('d-flex');
            $('.edit-mode').addClass('d-none');

            self.openCanvas('repair');

            $.get('?handler=RepairItem', {
                EquipmentId: Number(EQUIPMENT_ID),
                ItemId: Number(itemId)
            }, function (res) {
                if (res.success) {
                    const itemObj = res.data;
                    
                    self.allowActivity = itemObj.allowActivity;
                    self.allowRepair = itemObj.allowRepair;

                    $('.view-title').text(itemObj.repair.title || "Write the title here...");
                    $('.view-notes').text(itemObj.repair.notes || "Write the notes here...");
                    $('input[name="Title"]').val(itemObj.repair.title).attr('data-id', itemObj.repair.id);
                    $('textarea[name="Notes"]').val(itemObj.repair.notes).attr('data-id', itemObj.repair.id);

                    if(self.allowRepair){
                        $(".edit-action").show();
                    }else{
                        $(".edit-action").hide();
                    }

                    self.repairAttachments = itemObj.attachments || [];
                    self.renderRepairAttachments();

                    let htmlInstallments = '';
                    if (itemObj.installments && itemObj.installments.length > 0) {
                        itemObj.installments.forEach(ins => {
                            const isChecked = ins.status ? 'checked' : '';
                            const labelClass = ins.status ? 'text-dark fw-bold' : 'text-muted';

                            htmlInstallments += `
                                <div class="form-check form-todo ps-4 mb-2">
                                    <input type="checkbox" 
                                        class="form-check-input rounded-circle mt-0 fs-18 installment-cb" 
                                        data-id="${ins.id}" 
                                        ${isChecked}>
                                    <label class="form-check-label ${labelClass}">
                                        ${ins.name}
                                    </label>
                                </div>`;
                        });
                        $('#installment-container').hide().html(htmlInstallments).fadeIn(500);
                        self.updateSequenceInstallmentCheck()
                    } else {
                        $('#installment-container').html('<small class="fst-italic text-muted">No Installments Found</small>');
                    }

                    let htmlLogs = '';

                    if (itemObj.logs && itemObj.logs.length > 0) {
                        itemObj.logs.forEach(log => {
                            const formattedDate = self.formatLogDate(log.createdAt);

                            htmlLogs += `
                                <div class="mb-3 small">
                                    ${log.note}<br>
                                    <small class="text-secondary">
                                        ${formattedDate}
                                    </small>
                                </div>
                            `;
                        });
                    } else {
                        htmlLogs = `
                            <small class="fst-italic text-muted text-center d-block">
                                No Repair Logs Found
                            </small>
                        `;
                    }

                    document.getElementById("section-log-repair").innerHTML = htmlLogs;

                } else {
                    self.showToast(res.message, 'error');
                }
            });
        });

        $(document).on('click', '.edit-action', function () {

            if (!self.allowRepair) {
                self.showToast('Please change the equipment status to Idle or Not Running before making changes !', 'warning');
                return;
            }

            const field = $(this).closest('.editable-field');

            $('.editable-field').not(field).each(function () {
                $(this).find('.edit-mode').addClass('d-none');
                $(this).find('.view-mode').removeClass('d-none');
            });

            field.find('.view-mode').removeClass('d-flex').addClass('d-none');
            field.find('.edit-mode').removeClass('d-none');

            field.find('input, textarea').first().focus();

            const input = field.find('input, textarea').first();

            input.focus();
            const value = input.val().trim();

            field.find('.btn-save').prop('disabled', !value);
        });

        $(document).on('input', '.action-input', function () {
            const wrapper = $(this).closest('.editable-field');
            const value = $(this).val().trim();

            wrapper.find('.btn-save').prop('disabled', !value);
        });

        $(document).on('click', '.btn-cancel', function () {
            const field = $(this).closest('.editable-field');
            const input = field.find('input, textarea');

            input.val('');
            field.find('.edit-mode').addClass('d-none');
            field.find('.view-mode').removeClass('d-none').addClass('d-flex');
        });

        $(document).on('click', '.btn-save', function () {
            const saveBtn = $(this);

            if (!self.allowRepair) {
                self.showToast('Please change the equipment status to Idle or Not Running before making changes !', 'warning');
                return;
            }

            const field = $(this).closest('.editable-field');
            const input = field.find('input, textarea');
            const repairId = self.repairActivityId;
            const fieldName = input.attr('name');
            const fieldValue = input.val().trim();
            const placeholder = input.attr('placeholder') || '';

            $.ajax({
                url: '?handler=UpdateRepair',
                type: 'POST',
                headers: {
                    'RequestVerificationToken': self.token
                },
                data: {
                    EquipmentId: Number(EQUIPMENT_ID),
                    RepairId: Number(repairId),
                    [fieldName]: fieldValue
                },
                beforeSend: () => {
                    saveBtn.prop('disabled', true).html('<span class="spinner-border spinner-border-sm"></span> Saving...');
                },
                success: (res) => {
                    if (res.success) {
                        self.showToast(`Update ${fieldName} of repair successfully !`, 'success');
                        field.find('.view-text').text(fieldValue || placeholder).toggleClass('fst-italic text-muted', !fieldValue);

                        field.find('.edit-mode').addClass('d-none');
                        field.find('.view-mode').removeClass('d-none').addClass('d-flex');

                        if (res.log) {
                            const logEl = document.getElementById('section-log-repair');
                            if (logEl) {
                                const div = document.createElement('div');
                                div.className = 'mb-3 small';
                                const formattedDate = self.formatLogDate(res.log.createdAt);
                                div.innerHTML = `${res.log.note}<br><small class="text-secondary">${formattedDate}</small>`;
                                logEl.prepend(div);
                            }
                        }
                        self.refreshRepairTable();
                    } else {
                        self.showToast(`Failed to update ${fieldName} of repair !`, 'error');
                    }
                },
                error: () => this.showToast('Internal server error, please try again later !', 'error'),
                complete: () => {
                    saveBtn.prop('disabled', false).html('<i class="bx bx-save"></i> Save')
                }
            });
        });

        $(document).on('change', '.installment-cb', function () {
            const checkbox = $(this);

            if (!self.allowRepair) {
                self.showToast('Please change the equipment status to Idle or Not Running before making changes !', 'warning');
                return;
            }

            const installmentId = checkbox.data('id');
            const isChecked = checkbox.is(':checked');

            const wrapper = checkbox.closest('.form-check');
            const label = wrapper.find('.form-check-label');

            checkbox.prop('disabled', true);

            label
                .toggleClass('text-muted', !isChecked)
                .toggleClass('text-dark fw-bold', isChecked);

            $.ajax({
                url: '?handler=UpdateInstallment',
                type: 'POST',
                headers: {
                    'RequestVerificationToken': self.token
                },
                data: {
                    EquipmentId: Number(EQUIPMENT_ID),
                    RepairActivityId: Number(self.repairActivityId),
                    InstallmentId: Number(installmentId),
                    Status: isChecked
                },
                success: function (res) {
                    if (!res.success) {
                        checkbox.prop('checked', !isChecked);
                        label
                            .toggleClass('text-muted', isChecked)
                            .toggleClass('text-dark fw-bold', !isChecked);

                        self.showToast(res.message || 'Failed to update installment !', 'error');
                    } else {
                        self.showToast(res.message || 'Update installment successfully !', 'success');
                        self.refreshRepairTable();

                        if (typeof self.updateSequenceInstallmentCheck === 'function') {
                            self.updateSequenceInstallmentCheck();
                        }

                        if (res.log) {
                            const logEl = document.getElementById('section-log-repair');
                            if (logEl) {
                                const div = document.createElement('div');
                                div.className = 'mb-3 small';
                                const formattedDate = self.formatLogDate(res.log.createdAt);
                                div.innerHTML = `${res.log.note}<br><small class="text-secondary">${formattedDate}</small>`;
                                logEl.prepend(div);
                            }
                        }
                    }
                },
                error: function () {
                    checkbox.prop('checked', !isChecked);
                    label
                        .toggleClass('text-muted', isChecked)
                        .toggleClass('text-dark fw-bold', !isChecked);

                    self.showToast('Internal server error, please try again', 'error');
                },
                complete: function () {
                    checkbox.prop('disabled', false);
                }
            });
        });

    }

    refreshRepairTable() {
        if (this.tables.repair) {
            this.tables.repair.ajax.reload(null, false);
        }
    }

    refreshActivityTable() {
        if (this.tables.activity) {
            this.tables.activity.ajax.reload(null, false);
        }
    }

    updateSequenceInstallmentCheck() {
        const $checkboxes = $('.installment-cb');

        if (!this.allowRepair) {
            $(".edit-action").prop("disabled", false);
            $checkboxes.prop('disabled', true);
            $checkboxes.next('label').css('opacity', '0.5');
            return;
        }

        let firstUncheckedFound = false;

        $checkboxes.each(function () {
            const $current = $(this);
            const $label = $current.next('label');

            if (!firstUncheckedFound) {
                $current.prop('disabled', false);
                $label.css('opacity', '1');

                if (!$current.is(':checked')) {
                    firstUncheckedFound = true;
                }
            } else {
                $current.prop('disabled', true);
                $label.css('opacity', '0.5');
            }
        });
    }

    initCanvasEvents() {
        Object.keys(this.canvases).forEach(key => {
            const el = this.canvases[key][0];
            if (!el) return;
            this.instances[key] = bootstrap.Offcanvas.getOrCreateInstance(el);
            el.addEventListener('shown.bs.offcanvas', () => this.wrapper.addClass('shrink'));
            el.addEventListener('hidden.bs.offcanvas', () => this.wrapper.removeClass('shrink'));
        });
    }

    openCanvas(key) {
        Object.keys(this.instances).forEach(instanceKey => {
            if (instanceKey !== key) {
                this.instances[instanceKey].hide();
            }
        });

        if (this.instances[key]) {
            this.instances[key].show();
        }
    }

    closeCanvas(key) {
        this.instances[key]?.hide();
    }

    initFormSubmits() {

        this.activityForm.on('submit', (e) => {
            e.preventDefault();
            this.saveActivity();
            return false;
        });

        this.issueForm.on('submit', (e) => {
            e.preventDefault();
            this.saveIssue();
            return false;
        });

        this.issueForm.find('#issue-status').on('change', (e) => {
            const isChecked = $(e.target).is(':checked');
            $(e.target).next('label').text(isChecked ? 'CLOSED' : 'OPEN');
        });

        $('#formRepair').on('submit', (e) => {
            e.preventDefault();
            return false;
        });
    }

    saveActivity() {
        const activityId = this.activityForm.attr('data-activity');

        const formData = new FormData();

        formData.append('Id', activityId ? Number(activityId) : 0);
        formData.append(
            'EquipmentMappingId',
            Number(typeof EQUIPMENT_ID !== 'undefined' ? EQUIPMENT_ID : 0)
        );
        formData.append(
            'Monitoring',
            this.activityForm.find('input[name="monitoring"]').val()
        );
        formData.append(
            'ItemToBeFollowUp',
            this.activityForm.find('input[name="item"]').val()
        );
        formData.append(
            'Description',
            this.activityForm.find('textarea[name="description"]').val()
        );
        formData.append(
            'Pic',
            this.activityForm.find('input[name="pic"]').val()
        );

        formData.append(
            'Date',
            this.activityForm.find('input[name="date"]').val()
        );

        const fileInput = document.getElementById('activity-attachment');
        if (fileInput.files.length > 0) {
            formData.append('Attachment', fileInput.files[0]);
        }

        $.ajax({
            url: '?handler=SaveActivity',
            type: 'POST',
            headers: {
                'RequestVerificationToken': this.token
            },
            data: formData,
            processData: false,
            contentType: false,
            beforeSend: () =>
                this.activityForm
                    .find('button[type="submit"]')
                    .prop('disabled', true)
                    .html('Saving...'),
            success: () => {
                this.showToast('Activity saved successfully!', 'success');
                this.closeCanvas('activity');
                this.refreshActivityTable();
            },
            error: () => this.showToast('Failed to save activity', 'error'),
            complete: () =>
                this.activityForm
                    .find('button[type="submit"]')
                    .prop('disabled', false)
                    .html('Save')
        });
    }

    saveIssue() {
        const issueId = this.issueForm.attr('data-issue');
        const formData = new FormData();

        formData.append('Id', issueId ? Number(issueId) : 0);
        formData.append(
            'EquipmentMappingId',
            Number(typeof EQUIPMENT_ID !== 'undefined' ? EQUIPMENT_ID : 0)
        );
        formData.append(
            'Description',
            this.issueForm.find('#issue-description').val()
        );
        formData.append(
            'Status',
            !this.issueForm.find('#issue-status').is(':checked')
        );

        const fileInput = document.getElementById('issue-attachment');
        if (fileInput && fileInput.files.length > 0) {
            formData.append('Attachment', fileInput.files[0]);
        }

        $.ajax({
            url: '?handler=SaveIssue',
            type: 'POST',
            headers: {
                'RequestVerificationToken': this.token
            },
            data: formData,
            processData: false,
            contentType: false,

            beforeSend: () =>
                this.issueForm
                    .find('button[type="submit"]')
                    .prop('disabled', true)
                    .html('Saving...'),

            success: (resp) => {
                if (resp?.success) {
                    this.showToast('Issue saved successfully!', 'success');
                    this.closeCanvas('issue');
                    if (this.tables.issue) this.tables.issue.ajax.reload();
                } else {
                    this.showToast('Failed to save issue!', 'error');
                }
            },

            error: () => this.showToast('Failed to save issue!', 'error'),

            complete: () =>
                this.issueForm
                    .find('button[type="submit"]')
                    .prop('disabled', false)
                    .html('Save')
        });
    }

    addRepair() {

        if (!this.allowRepair) {
            this.showToast(`Ups, you don't have permission to add new repair !`, 'warning');
            return;
        }

        const addBtn = $("#btnAddRepair");
        $.ajax({
            url: '?handler=AddRepair',
            type: 'POST',
            headers: {
                'RequestVerificationToken': this.token
            },
            data: { EquipmentId: Number(EQUIPMENT_ID) },
            beforeSend: () => {
                addBtn.prop('disabled', true).html('<span class="spinner-border spinner-border-sm"></span> Saving...');
            },
            success: (res) => {
                if (res.success) {
                    this.showToast('Added new repair successfully !', 'success');
                    this.refreshRepairTable();
                    this.repairActivityId = res.repairActivityId;
                    this.GetRepairItem(res.repairActivityId);
                } else {
                    this.showToast('Failed to add new repair !', 'error');
                }
            },
            error: () => this.showToast('Internal server error, please try again later !', 'error'),
            complete: () => {
                addBtn.prop('disabled', false).html('<i class="bx bx-plus-circle"></i> Add Repair')
            }
        });
    }

    initEquipmentStatusDropdown() {
        $(document).on('click', '.ds-item', (e) => {
            this.onEquipmentChangeStatus(e, e.currentTarget);
        });
    }

    async onEquipmentChangeStatus(e, item) {
        if (e) e.preventDefault();

        const $item = $(item);
        const repairBtn = $("#btnAddRepair");
        const repairFileBtn = $("#btn-repair-attachment");
        const repairFileDelete = $(".btn-delete-repair-file");
        const repairEditBtn = $(".edit-action");

        const activityBtn = $("#btnAddActivity");
        const activitySaveBtn = $("#btnSaveActivity");
        const activityFileAddBtn = $("#btn-choose-attachment");
        const activityFileDropBtn = $("#btn-delete-attachment");

        const comboIntallments = $(".installment-cb");

        const status = $item.data('value');
        let confirmBtn, cancelBtn;

        const result = await Swal.fire({
            icon: 'warning',
            title: 'Change Equipment',
            text: 'Are you sure you want to change the equipment status?',
            showCancelButton: true,
            reverseButtons: true,
            customClass: {
                confirmButton: 'btn btn-secondary',
                cancelButton: 'btn btn-soft-secondary'
            },
            buttonsStyling: false,
            confirmButtonText: 'Submit',
            cancelButtonText: 'Cancel',
            didOpen: () => {
                confirmBtn = Swal.getConfirmButton();
                cancelBtn = Swal.getCancelButton();
            }
        });

        if (!result.isConfirmed) {
            this.showToast('Cancelled change of equipment status!', 'warning');
            return;
        }

        $.ajax({
            url: '?handler=UpdateStatusEquipment',
            type: 'POST',
            headers: { 'RequestVerificationToken': this.token },
            data: {
                EquipmentId: Number(typeof EQUIPMENT_ID !== 'undefined' ? EQUIPMENT_ID : 0),
                Status: status
            },
            beforeSend: () => {
                $(confirmBtn).prop('disabled', true).html(`<span class="spinner-border spinner-border-sm"></span> Saving...`);
                $(cancelBtn).prop('disabled', true);
            },
            success: (resp) => {
                if (resp.success) {

                    this.showToast('Equipment status updated successfully!', 'success');
                    const newStatusText = $(item).text().trim();
                    $('#selectedStatus').text(newStatusText);

                    this.allowActivity = resp.allowActivity;
                    this.allowRepair = resp.allowRepair;
                    this.equipmentStatus = Number(status);

                    if (this.allowRepair) {
                        repairBtn.prop("disabled", false);
                        repairFileBtn.prop("disabled", false).show();
                        repairFileDelete.prop("disabled", false).show();
                        repairEditBtn.prop("disabled", false).show();

                        activityBtn.prop("disabled", true);
                        activityFileAddBtn.prop("disabled", true).hide();
                        activityFileDropBtn.prop("disabled", true).hide();
                        activitySaveBtn.prop("disabled", true).show();
                        comboIntallments.prop("disabled", false);
                    }

                    if (this.allowActivity) {
                        repairBtn.prop("disabled", true);
                        repairFileBtn.prop("disabled", true).hide();
                        repairFileDelete.prop("disabled", true).hide();
                        repairEditBtn.prop("disabled", true).hide();
                        comboIntallments.prop("disabled", true);

                        activityBtn.prop("disabled", false);
                        activityFileAddBtn.prop("disabled", false).show();
                        activityFileDropBtn.prop("disabled", false).show();
                        activitySaveBtn.prop("disabled", false).show();
                    }
                    
                } else {
                    this.showToast('Failed to update equipment status !', 'error');
                }
            },
            error: (xhr) => {
                const msg = xhr.responseJSON?.message || 'Failed to update equipment status !';
                this.showToast(msg, 'error');
            },
            complete: () => {
                $(confirmBtn).prop('disabled', false).html('Submit');
                $(cancelBtn).prop('disabled', false);
            }
        });
    }

    deleteIssue(issueId) {
        Swal.fire({
            icon: 'warning',
            title: 'Confirm Delete',
            text: 'Are you sure you want to delete this issue?',
            showCancelButton: true,
            reverseButtons: true,
            confirmButtonText: 'Yes, delete it!',
            buttonsStyling: false,
            customClass: { confirmButton: 'btn btn-danger', cancelButton: 'btn btn-soft-secondary' }
        }).then((result) => {
            if (result.isConfirmed) {
                $.ajax({
                    url: '?handler=DeleteIssue',
                    type: 'POST',
                    contentType: 'application/json',
                    headers: { 'RequestVerificationToken': this.token },
                    data: JSON.stringify({ IssueId: issueId }),
                    success: (data) => {
                        this.showToast(data.message || 'Issue deleted', 'success');
                        if (this.tables.issue) {
                            this.tables.issue.ajax.reload();
                        }
                    },
                    error: () => this.showToast('Failed to delete issue', 'error')
                });
            }
        });
    }

    loadIssueToForm(issueId) {
        $.ajax({
            url: `?handler=GetIssue&issueId=${issueId}`,
            type: 'GET',
            success: (res) => {
                if (res && res.issue) {
                    const data = res.issue;
                    const attachmentPath = data.attachmentPath || data.AttachmentPath;
                    const isOpen = data.status === true;
                    const hasAttachment = !!attachmentPath;

                    this.issueForm.attr('data-issue', issueId);
                    this.issueForm.find('#issue-status').prop('checked', !data.status);
                    this.issueForm.find('#issue-status').next('label').text(!data.status ? 'CLOSED' : 'OPEN');
                    this.issueForm.find('#issue-description').val(data.description || "");

                    this.resetAttachmentUI();
                    
                    const logContainer = this.issueForm.parent().find('#section-log-issues');
                    logContainer.empty();

                    if (res.logs && res.logs.length > 0) {
                        res.logs.forEach(log => {
                            const date = this.formatLogDate(log.createdAt || log.CreatedAt);
                            const note = log.note || log.Note;
                            const html = `
                                <div class="mb-3 border-bottom pb-2">
                                    <div class="small text-dark mb-1">${note}</div>
                                    <div class="text-secondary small" style="font-size: 0.75rem;">${date}</div>
                                </div>
                            `;
                            logContainer.append(html);
                        });
                    } else {
                        logContainer.html('<div class="text-muted small text-center">No logs found</div>');
                    }

                    if (isOpen && !hasAttachment) {
                        $('#btn-issue-attachment').prop('disabled', false).show();
                    }

                    if (hasAttachment) {
                        const fileName = attachmentPath.split('/').pop();

                        $('#attachment-issue-filename')
                            .text(fileName)
                            .attr('href', attachmentPath)
                            .removeClass('d-none');

                        $('#btn-download-issue-attachment')
                            .removeClass('d-none')
                            .attr('href', attachmentPath)
                            .attr('download', fileName);

                        $('#attachment-issue-info').removeClass('invisible');
                        $('#btn-issue-attachment').hide();
                        if (isOpen) {
                            $('#btn-delete-issue-attachment').show();
                        }else{
                            $('#btn-delete-issue-attachment').hide();
                        }
                    }
                    this.issueForm.find('#btnSaveIssue').prop('disabled', !res.issue.status);
                    this.openCanvas('issue');
                }
            },
            error: () => this.showToast('Failed to load issue', 'error')
        });
    }

    /** FOR BASI INFORMATION */
    initBasicInformation() {
        const self = this;

        /** OPEN GI VIEW */
        $('#gi-view').on('click', function () {
            self.openCanvas("gi");
            self.openBasicInformation();
        });

        /** OPEN EDIT MODAL */
        $(document).on('click', '#btn-edit-info', async function () {
            const modal = new bootstrap.Modal('#modal-information');
            modal.show();

            self.renderBasicSkeleton(8);
            await self.fetchBasicItem();
        });

        /** REMOVE ADDITIONAL INFO */
        $(document).on('click', '.btn-remove-info', async function () {
            const $btn = $(this);
            const $row = $btn.closest('.info-row');
            const id = Number($btn.data('id') || 0);

            self.toggleBtnLoading($btn, true);

            if (id === 0) {
                $row.remove();
                self.showToast('Additional info deleted successfully !', 'success');
                return;
            }

            const success = await self.dropAdditionalInfo(id);
            if (success) $row.remove();
            else self.toggleBtnLoading($btn, false);
        });

        /** SUBMIT FORM */
        $(document).on('submit', '#form-information', function (e) {
            e.preventDefault();
            e.stopPropagation();
            self.submitBasicInformation($(this));
        });
    }

    toggleBtnLoading($btn, isLoading) {
        if (isLoading) {
            $btn.data('originalHtml', $btn.html());
            $btn.html(`<span class="spinner-border spinner-border-sm"></span>`);
            $btn.prop('disabled', true);
        } else {
            $btn.html($btn.data('originalHtml'));
            $btn.prop('disabled', false);
        }
    }

    renderBasicSkeleton(rows = 8) {
        const $container = $('#basic-item-container');
        if (!$container.length) return;

        let html = `<div class="placeholder-glow">`;

        for (let i = 0; i < rows; i++) {
            html += `
                <div class="row mb-2">
                    <div class="col">
                        <span class="placeholder col-6"></span>
                        <span class="placeholder col-12 placeholder-lg"></span>
                    </div>
                    <div class="col">
                        <span class="placeholder col-6"></span>
                        <span class="placeholder col-12 placeholder-lg"></span>
                    </div>
                </div>
            `;
        }

        html += `
            <div class="d-flex justify-content-end gap-2">
                <span class="placeholder col-2 placeholder-btn"></span>
                <span class="placeholder col-2 placeholder-btn"></span>
            </div>
        </div>`;

        $container.html(html);
    }

    fetchBasicItem() {
        const self = this;

        return $.ajax({
            url: `/Equipment/Mapping/${EQUIPMENT_ID}?handler=BasicInformationItem&Id=${EQUIPMENT_ID}`,
            type: 'GET',
            success(result) {
                if (!result.ok) {
                    self.showToast("Failed to retrieved basic information !", "danger", "bottom-right");
                    return;
                }
                self.renderBasicItem(result.data);
            },
            error() {
                self.showToast("Failed to retrieved basic information !", "danger", "bottom-right");
            }
        });
    }

    async renderBasicItem(data) {
        const self = this;
        const container = document.getElementById('basic-item-container');
        if (!container || !data) return;

        let titles = data?.titles ?? [];
        let extras = data?.extras ?? [];
        const nonDefaultTitles = titles.filter(t => !t.isDefault);

        console.log(nonDefaultTitles);

        let html = `<form class="form-horizontal needs-validation" id="form-information" novalidate>`;

        html += `
            <div class="form-group row mb-1">
                <div class="col">
                    <label class="form-label">Tag No</label>
                    <input type="text" id="tag_number" class="form-control" value="${data.item.tagNumber ?? ''}" required>
                    <div class="invalid-feedback">Tag Number is required</div>
                </div>
                <div class="col">
                    <label class="form-label">Discipline</label>
                    <input type="text" class="form-control" disabled value="${data.item.disciplineName ?? ''}">
                </div>
            </div>
            <div class="form-group row mb-1">
                <div class="col">
                    <label class="form-label">Equipment Type</label>
                    <select class="form-control" id="equipment_type" data-choices required>
                        <option value="">-- Choose Equipment --</option>
                        ${data.types?.map(t => `<option value="${t.id}" ${t.id === data.item.equipmentTypeId ? 'selected' : ''}>${t.name}</option>`).join('')}
                    </select>
                    <div class="error-equipment_type invalid-feedback">Equipment Type is required</div>
                </div>
                <div class="col">
                    <label class="form-label">Description</label>
                    <input type="text" id="description" class="form-control" value="${data.item.description ?? ''}" required>
                    <div class="invalid-feedback">Description is required</div>
                </div>
            </div>

            <div class="form-group row mb-1">
                <div class="col">
                    <label class="form-label">Unit Area</label>
                    <select class="form-control" id="unit_area" data-choices required>
                        <option value="">-- Choose Unit Area --</option>
                        ${data.units?.map(t => `<option value="${t.id}" ${t.id === data.item.unitId ? 'selected' : ''}>${t.name}</option>`).join('')}
                    </select>
                    <div class="error-unit_area invalid-feedback">Unit Area is required</div>
                </div>
                <div class="col">
                    <label class="form-label">Critical Rating</label>
                    <select class="form-control" id="critical_rating" data-choices>
                        <option value="1" ${data.item.criticalRating == 1 ? 'selected' : ''}>LOW</option>
                        <option value="2" ${data.item.criticalRating == 2 ? 'selected' : ''}>MEDIUM</option>
                        <option value="3" ${data.item.criticalRating == 3 ? 'selected' : ''}>HIGH</option>
                    </select>
                </div>
            </div>
        `;

        if (data.isElectrical) {
            const electricalFields = (extras && extras.length > 0)
                ? extras.filter(x => x.isDefault)
                : titles.filter(x => x.isDefault);

            html += `<div class="row mb-3 info-electrical">`;

            electricalFields.forEach(field => {
                if (field.key === "Heater") {
                    let heater_value = field.value === "-" || field.value === "" || typeof field.value === undefined ? "N/A" : field.value;
                    html += `
                    <div class="col-md-6 mt-2">
                        <label class="form-label d-block mb-1">${field.label}</label>
                        <div class="form-check form-check-inline">
                            <input class="form-check-input" 
                                data-id="${field.id ?? 0}" 
                                data-label="${field.label}" 
                                data-key="${field.key}" 
                                type="radio" 
                                name="${field.key.toLowerCase()}" 
                                value="Y"
                                ${heater_value === "Y" ? "checked" : ""}>
                            <label class="form-check-label">YES</label>
                        </div>
                        <div class="form-check form-check-inline">
                            <input class="form-check-input" 
                                data-id="${field.id ?? 0}" 
                                data-label="${field.label}" 
                                data-key="${field.key}" 
                                type="radio" 
                                name="${field.key.toLowerCase()}" 
                                value="N/A"
                                ${heater_value === "N/A" ? "checked" : ""}>
                            <label class="form-check-label">N/A</label>
                        </div>
                    </div>
                    `;
                } else {
                    html += `
                    <div class="col-md-6 mb-1">
                        <label class="form-label">${field.label}</label>
                        <input type="text" class="form-control" value="${field.value ?? '-'}" data-id="${field.id ?? 0}" data-key="${field.key}" data-label="${field.label}">
                    </div>
                    `;
                }
            });

            html += `</div>`;
        }

        html += `<hr />`;

        html += `<div class="form-group row"><div id="info-container"><h5 class="title">ADD INFORMATION</h5>`;

        const items = extras.filter(x => !x.isDefault);
        items.map((x) => {
            html += `<div class="d-flex align-items-end gap-2 mb-2 info-row">`;
            html += `
                <div class="flex-grow-1" style="max-width: 380px;">
                    <label class="form-label">Title Document</label>
                    <select class="form-control" data-choices required>
                        <option value="">-- Choose Title --</option>
                        ${nonDefaultTitles.map(t => `<option value="${t.key}" ${t.key === x.key ? "selected" : ""}>${t.label}</option>`).join('')}
                    </select>
                </div>
                <div class="flex-grow-1">
                    <label class="form-label">Document Number</label>
                    <input type="text" class="form-control" placeholder="Input number" required value="${x.value}" data-id="${x.id}">
                </div>
                <div>
                    <button type="button" class="btn btn-outline-danger bg-soft-danger btn-remove-info" data-id="${x.id}">
                        <i class="bx bx-trash"></i>
                    </button>
                </div>
            `;
            html += `</div>`;
        });

        html += `<div class="list-additional-info"></div></div></div>`;

        html += `    
            <div class="form-group row mb-2">
                <div class="col">
                    <button type="button" class="btn btn-soft-secondary w-100" id="btn-add-information">Add</button>
                </div>
            </div>

            <div class="form-group row">
                <div class="d-flex justify-content-end gap-2">
                    <button type="button" data-bs-dismiss="modal" class="btn btn-soft-secondary">Cancel</button>
                    <button type="submit" class="btn btn-secondary">Save</button>
                </div>
            </div>
        `;

        html += '</form>'
        container.innerHTML = html;

        if (window.Choices) {
            document.querySelectorAll('[data-choices]').forEach(el => {
                if (el.id === 'critical_rating') {
                    const ratingColors = { "1": "#198754", "2": "#ffc107", "3": "#dc3545" };
                    new Choices(el, {
                        searchEnabled: false,
                        shouldSort: false,
                        callbackOnCreateTemplates: function (template) {
                            return {
                                item: (item, data) => {
                                    const color = ratingColors[data.value] || "#000";
                                    return template(`
                                        <div class="${item.classNames.item} ${data.active ? item.classNames.selectedState : item.classNames.itemSelectable} ${data.disabled ? item.classNames.itemDisabled : ''}" 
                                            data-item data-id="${data.id}" data-value="${data.value}" 
                                            ${data.active ? 'aria-selected="true"' : ''} ${data.disabled ? 'aria-disabled="true"' : ''}>
                                            <span style="background-color:${color};display:inline-block;width:0.6rem;height:0.6rem;margin-right:0.5rem;border-radius:50%;vertical-align:middle;"></span>
                                            ${data.label}
                                        </div>
                                    `);
                                },
                                choice: (item, data) => {
                                    const color = ratingColors[data.value] || "#000";
                                    return template(`
                                        <div class="${item.classNames.item} ${item.classNames.itemChoice} ${data.disabled ? item.classNames.itemDisabled : item.classNames.itemSelectable}" 
                                            data-select-text="${this.config.itemSelectText}" data-choice 
                                            ${data.disabled ? 'data-choice-disabled aria-disabled="true"' : 'data-choice-selectable'} 
                                            data-id="${data.id}" data-value="${data.value}" 
                                            ${data.groupId > 0 ? 'role="treeitem"' : 'role="option"'}>
                                            <span style="background-color:${color};display:inline-block;width:0.6rem;height:0.6rem;margin-right:0.5rem;border-radius:50%;vertical-align:middle;"></span>
                                            ${data.label}
                                        </div>
                                    `);
                                }
                            };
                        }
                    });
                } else {
                    new Choices(el, { searchEnabled: true, shouldSort: false });
                }
            });
        }

        const infoContainer = container.querySelector('.list-additional-info');
        const addBtn = container.querySelector('#btn-add-information');

        function createInfoRow() {
            const currentRows = infoContainer.querySelectorAll('.info-row').length;
            if (currentRows >= nonDefaultTitles.length) {
                self.showToast(`You've reached the maximum of ${nonDefaultTitles.length} additional info rows !`, "error", "bottom-center");
                return;
            }

            const row = document.createElement('div');
            row.className = 'd-flex align-items-end gap-2 mb-2 info-row';
            row.innerHTML = `
                <div class="flex-grow-1" style="max-width: 380px;">
                    <label class="form-label">Title Document</label>
                    <select class="form-control" data-choices required>
                        <option value="">-- Choose Title --</option>
                        ${nonDefaultTitles.map(t => `<option value="${t.key}">${t.label}</option>`).join('')}
                    </select>
                </div>
                <div class="flex-grow-1">
                    <label class="form-label">Document Number</label>
                    <input type="text" class="form-control" placeholder="Input number" required>
                </div>
                <div>
                    <button type="button" class="btn btn-outline-danger bg-soft-danger btn-remove-info" data-id="0">
                        <i class="bx bx-trash"></i>
                    </button>
                </div>
            `;
            infoContainer.appendChild(row);

            const select = row.querySelector('select[data-choices]');
            if (select && window.Choices) {
                new Choices(select, { searchEnabled: true, shouldSort: false });
            }

        }

        addBtn.addEventListener('click', createInfoRow);

        const form = container.querySelector('#form-information');
        form.addEventListener('submit', async function (e) {
            e.preventDefault();
            e.stopPropagation();

            const tagNumber = form.querySelector('#tag_number').value;
            const description = form.querySelector('#description').value;
            const equipmentTypeId = form.querySelector('#equipment_type').value;
            const unitId = form.querySelector('#unit_area').value;
            const criticalRating = form.querySelector('#critical_rating').value;

            if(equipmentTypeId == "" || typeof equipmentTypeId == 'undefined'){
                self.showToast(
                    `Equipment type cannot be empty. Please fill in the equipment type !`,
                    "error",
                    "top-center"
                );
                return;
            }

            if(unitId == "" || typeof unitId == 'undefined'){
                self.showToast(
                    `Unit area cannot be empty. Please fill in the unit area !`,
                    "error",
                    "top-center"
                );
            }

            if (!form.checkValidity()) {
                form.classList.add('was-validated');
                return;
            }

            const additionalInfo = [];

            if (data.isElectrical) {
                form.querySelectorAll('.info-electrical input[type="text"]').forEach(input => {
                    const id = input.dataset.id;
                    const key = input.dataset.key;
                    const label = input.dataset.label;
                    const value = input.value;
                    const isDefault = true;
                    additionalInfo.push({ id, key, label, value, isDefault });
                });
                const heater = form.querySelector('input[name="heater"]:checked');
                additionalInfo.push({ id: Number(heater?.dataset.id ?? 0), key: "Heater", label: "Heater", value: heater?.value ?? "", isDefault: true });
            }

            form.querySelectorAll('.info-row').forEach(row => {
                const select = row.querySelector('select[data-choices]');
                const input = row.querySelector('input[type="text"]');

                if (!select || !input) return;

                const selectedOption = select.selectedOptions[0];
                if (!selectedOption) return;

                const id = Number(input.dataset?.id || 0);
                const key = selectedOption.value;
                const label = selectedOption.textContent;
                const value = input.value;
                const isDefault = false;

                additionalInfo.push({ id, key, label, value, isDefault });
            });

            const duplicateKeys = additionalInfo
                .map(item => item.key)
                .filter((key, index, arr) => arr.indexOf(key) !== index);

            const uniqueDuplicateKeys = [...new Set(duplicateKeys)];

            if (uniqueDuplicateKeys.length > 0) {
                const keysStr = uniqueDuplicateKeys.map(k => `"${k.replace(/_/g, ' ')}"`).join(', ');
                self.showToast(
                    `The additional info ${keysStr} ${uniqueDuplicateKeys.length > 1 ? 'are' : 'is'} already exists, please choose another info!`,
                    "error",
                    "bottom-center"
                );
                return;
            }

            const payload = { tagNumber, description, equipmentTypeId, unitId, criticalRating, additionalInfo };

            try {
                const response = await fetch(`/Equipment/Mapping/${EQUIPMENT_ID}?handler=UpsertBasicInformation&id=${EQUIPMENT_ID}`, {
                    method: 'POST',
                    headers: {
                        'Content-Type': 'application/json',
                        'RequestVerificationToken': document.querySelector('input[name="__RequestVerificationToken"]')?.value
                    },
                    body: JSON.stringify(payload)
                });
                if (!response.ok) {
                    const text = await response.text();
                    self.showToast(`Internal server error,  ${text} !`, "error", "bottom-center");
                    return;
                }
                const result = await response.json();

                if (result.success) {
                    self.showToast(result.message, "success", "top-center");
                    const modalEl = document.getElementById('modal-information');
                    const modalInstance = bootstrap.Modal.getInstance(modalEl);

                    if (modalInstance) modalInstance.hide();
                    self.openBasicInformation();
                } else {
                    self.showToast(result.message, "error", "top-center");
                }
            } catch (err) {
                console.error(err);
                self.showToast(`Internal server error,  ${err.message} !`, "error", "bottom-center");
            }
        });
    }

    async dropAdditionalInfo(id) {
        const self = this;
        if (!id || Number(id) === 0) return;

        try {
            const res = await fetch(`/Equipment/Mapping/${EQUIPMENT_ID}?handler=DeleteAdditionalInfo`, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                    'RequestVerificationToken': document.querySelector(
                        'input[name="__RequestVerificationToken"]'
                    )?.value
                },
                body: JSON.stringify({ mapId: parseInt(EQUIPMENT_ID), addId: parseInt(id) })
            });

            if (!res.ok) {
                throw new Error('Internal server error, failed to delete additional info !');
            }

            const result = await res.json();

            if (result.success) {
                this.showToast('Additional info deleted successfully !', 'success', 'bottom-center');
                self.openBasicInformation();
            } else {
                this.showToast(result.message ?? 'Additional info failed to delete, please try again later !', 'error', 'bottom-center');
            }

            return result.success;
        } catch (err) {
            console.error(err);
            this.showToast('Failed to delete additional info, please try again later !', 'error', 'bottom-center');
            return false;
        }
    }

    openBasicInformation() {
        const $giContent = $('#gi-content');
        if (!$giContent.length) return;

        const skeleton = Array.from({ length: 12 }).map(() => `
            <div class="mb-2">
                <span class="skeleton w-75 d-block" style="height:15px"></span>
                <span class="skeleton w-100 d-block" style="height:10px;margin-top:5px"></span>
            </div>
        `).join('');

        $giContent.html(skeleton);

        $.ajax({
            url: `/Equipment/Mapping/${EQUIPMENT_ID}?handler=BasicInformation&id=${EQUIPMENT_ID}`,
            type: 'GET',
            success: (res) => {
                if (!res.ok) return;

                const html = res.data.map(item => `
                    <div class="bi-row d-flex mb-2">
                        <div class="fw-bold" style="width:45%;">${item.label}</div>
                        <div class="mx-2">:</div>
                        <div class="text-muted" style="width:50%;">${item.value ?? '-'}</div>
                    </div>
                `).join('');

                $giContent.html(html);
                if(!this.allowRepair && !this.allowActivity){
                    $("#btn-edit-info").prop("disabled", true).hide();
                }
            }
        });
    }

    submitBasicInformation($form) {
        if (!$form[0].checkValidity()) {
            $form.addClass('was-validated');
            return;
        }

        const payload = {
            tagNumber: $('#tag_number').val(),
            description: $('#description').val(),
            equipmentTypeId: $('#equipment_type').val(),
            unitId: $('#unit_area').val(),
            criticalRating: $('#critical_rating').val(),
            additionalInfo: []
        };

        $('.info-row').each(function () {
            const $row = $(this);
            const key = $row.find('select').val();
            const label = $row.find('select option:selected').text();
            const value = $row.find('input').val();
            const id = Number($row.find('input').data('id') || 0);

            if (key && value) {
                payload.additionalInfo.push({ id, key, label, value });
            }
        });

        $.ajax({
            url: `/Equipment/Mapping/${EQUIPMENT_ID}?handler=UpsertBasicInformation&id=${EQUIPMENT_ID}`,
            type: 'POST',
            contentType: 'application/json',
            headers: { 'RequestVerificationToken': this.token },
            data: JSON.stringify(payload),
            success: (res) => {
                if (res.success) {
                    bootstrap.Modal.getInstance('#modal-information')?.hide();
                    this.showToast(res.message, 'success');
                    this.openBasicInformation();
                }
            }
        });
    }

    showToast(message, type = "success") {
        const bgClass = type === "error" ? "bg-danger" : `bg-${type}`;

        Toastify({
            text: message,
            duration: 3000,
            close: true,
            gravity: "top",
            position: "right",
            stopOnFocus: true,
            className: bgClass,
            style: {
                background: "none",
            }
        }).showToast();
    }

}

$(document).ready(() => {
    const monitoring = new Monitoring();
    monitoring.init();

    $('#btnAddIssue').on('click', (e) => {
        e.preventDefault();

        if (!monitoring.allowActivity && !monitoring.allowRepair) {
            monitoring.showToast(`You don't have permission to add new issue!`, 'warning');
            return;
        }

        monitoring.issueForm[0].reset();
        monitoring.issueForm.attr('data-issue', 0);
        monitoring.issueForm.parent().find('#section-log-issues').empty();
        monitoring.issueForm.find('#issue-status').next('label').text('OPEN');
        monitoring.issueForm.find('#btnSaveIssue').prop('disabled', false);
        monitoring.resetAttachmentUI();
        $('#btn-issue-attachment').prop('disabled', false).show();
        monitoring.openCanvas('issue');
    });

    $(document).off('click', '#btn-issue-attachment').on('click', '#btn-issue-attachment', function (e) {
        e.preventDefault();
        e.stopPropagation();
        $('#issue-attachment').trigger('click');
    });

    $(document).on('change','#issue-attachment', function (e) {
        e.preventDefault();
        e.stopPropagation();

        const file = this.files[0];
        const $error = $('#attachment-issue-error');

        $error.hide().text('');

        if (!file) return;
        const fileName = file.name;
        const ext = file.name.split('.').pop().toLowerCase();

        if (!monitoring.file_validation.test(fileName)) {
            monitoring.showToast('Filename may only contain letters (A–Z), numbers (0–9), spaces, dot (.), underscore (_), and dash (-) !','error');
            this.value = '';
            return;
        }

        if (!monitoring.extensions.includes(ext)) {
            monitoring.showToast(`Invalid file type of ${fileName}, allowed formats : ${monitoring.extensions.join(", ")} !`,'error');
            this.value = '';
            return;
        }

        if (file.size > monitoring.max_size) {
            monitoring.showToast('Maximum upload file size is 5MB !', 'error')
            this.value = '';
            return;
        }

        $('#attachment-issue-filename').text(file.name);
        $('#attachment-issue-info').removeClass('invisible');
        $('#btn-issue-attachment').addClass('d-none');
        $('#btn-download-issue-attachment').addClass('d-none');
    });

    $(document).on('click','#btn-delete-issue-attachment', function (e) {
        e.preventDefault();
        e.stopPropagation();
        const IssueId = monitoring.issueForm.attr('data-issue');
        Swal.fire({
            icon: 'warning',
            title: 'Confirm Delete',
            text: 'Are you sure you want to delete this attachment?',
            showCancelButton: true,
            reverseButtons: true,
            confirmButtonText: 'Yes, delete it!',
            buttonsStyling: false,
            customClass: { confirmButton: 'btn btn-danger', cancelButton: 'btn btn-soft-secondary' }
        }).then((result) => {
            if (result.isConfirmed) {
                if(Number(IssueId) !== 0){
                    $.ajax({
                        url: '?handler=DeleteIssueAttachment',
                        type: 'POST',
                        headers: { 'RequestVerificationToken': monitoring.token },
                        contentType: 'application/json',
                        data: JSON.stringify({ IssueId : Number(IssueId)}),
                        success: (data) => {
                            if(data.success){
                                monitoring.showToast(data.message || 'Issue attachment deleted successfully !', 'success');
                                monitoring.resetAttachmentUI();
                                $("#btn-issue-attachment").prop("disabled", false).show();
                            }
                        },
                        error: () => monitoring.showToast('Failed to delete issue attachment !', 'error')
                    });
                }else{
                    $('#attachment-issue-filename').text("");
                    $('#attachment-issue-info').addClass('invisible');
                    $('#btn-issue-attachment').removeClass('d-none');
                    $('#issue-attachment').val('');
                }
            }
        });
    });

    $(document).on('change','#activity-attachment', function (e) {
        e.preventDefault();
        e.stopPropagation();

        const file = this.files[0];
        const $error = $('#attachment-error');

        $error.hide().text('');

        if (!file) return;
        const fileName = file.name;
        const ext = file.name.split('.').pop().toLowerCase();

        if (!monitoring.file_validation.test(fileName)) {
            monitoring.showToast('Filename may only contain letters (A–Z), numbers (0–9), spaces, dot (.), underscore (_), and dash (-) !','error');
            this.value = '';
            return;
        }

        if (!monitoring.extensions.includes(ext)) {
            monitoring.showToast(`Invalid file type of ${fileName}, allowed formats : ${monitoring.extensions.join(", ")} !`,'error');
            this.value = '';
            return;
        }

        if (file.size > monitoring.max_size) {
            monitoring.showToast('Maximum upload file size is 5MB !', 'error')
            this.value = '';
            return;
        }

        $('#attachment-filename').text(file.name);
        $('#attachment-info').removeClass('invisible');
        $('#btn-choose-attachment').addClass('d-none');
    });

    $('#btnAddRepair').on('click', function (e) {
        e.preventDefault();
        monitoring.addRepair();
    });

    $('#btnAddActivity').on('click', (e) => {
        e.preventDefault();

        if (!monitoring.allowActivity) {
            monitoring.showToast(`You don't have permission to add new activity!`, 'warning');
            return;
        }

        monitoring.activityForm[0].reset();
        monitoring.activityForm.find()
        monitoring.resetAttachmentUI();
        monitoring.openCanvas('activity');
    });

    $(document).off('click', '#btn-choose-attachment').on('click', '#btn-choose-attachment', function (e) {
        e.preventDefault();
        e.stopPropagation();
        $('#activity-attachment').trigger('click');
    });
    
    $(document).on('click','#btn-delete-attachment', function (e) {
        e.preventDefault();
        e.stopPropagation();
        const activityId = monitoring.activityForm.attr('data-activity');
        Swal.fire({
            icon: 'warning',
            title: 'Confirm Delete',
            text: 'Are you sure you want to delete this attachment?',
            showCancelButton: true,
            reverseButtons: true,
            confirmButtonText: 'Yes, delete it!',
            buttonsStyling: false,
            customClass: { confirmButton: 'btn btn-danger', cancelButton: 'btn btn-soft-secondary' }
        }).then((result) => {
            if (result.isConfirmed) {
                if(Number(activityId)!==0){
                    $.ajax({
                        url: '?handler=DeleteActivityAttachment',
                        type: 'POST',
                        headers: { 'RequestVerificationToken': monitoring.token },
                        contentType: 'application/json',
                        data: JSON.stringify({ ActivityId : Number(activityId)}),
                        success: (data) => {
                            if(data.success){
                                monitoring.showToast(data.message || 'Activity attachment deleted successfully !', 'success');
                                monitoring.resetAttachmentUI();
                                $("#btn-choose-attachment").prop("disabled", false).show();
                            }
                        },
                        error: () => monitoring.showToast('Failed to delete activity attachment !', 'error')
                    });
                }else{
                    $('#attachment-filename').text("");
                    $('#attachment-info').addClass('invisible');
                    $('#btn-choose-attachment').removeClass('d-none');
                    $('#btn-choose-attachment').removeClass('d-none');
                    $('#activity-attachment').val('');
                }
            }
        });
    });

    $(document).on('change','#activity-attachment', function (e) {
        e.preventDefault();
        e.stopPropagation();

        const file = this.files[0];
        const $error = $('#attachment-error');

        $error.hide().text('');

        if (!file) return;
        const fileName = file.name;
        const ext = file.name.split('.').pop().toLowerCase();

        if (!monitoring.file_validation.test(fileName)) {
            $error.text('Filename may only contain letters (A–Z), numbers (0–9), spaces, dot (.), underscore (_), and dash (-).').show();
            this.value = '';
            return;
        }

        if (!monitoring.extensions.includes(ext)) {
            $error.text('Invalid file type').show();
            this.value = '';
            return;
        }

        if (file.size > monitoring.max_size) {
            $error.text('Maximum file size is 5MB').show();
            this.value = '';
            return;
        }

        $('#attachment-filename').text(file.name);
        $('#attachment-info').removeClass('invisible');
        $('#btn-choose-attachment').addClass('d-none');
    });

    $(document).on('click', '#attachment-filename', function(e){
        e.preventDefault();
        e.stopPropagation();

        const url = $(this).attr('href');
        if (url && url !== '#') {
            window.open(url, '_blank');
        }

        return false;
    });

    $(document).on('click', '#btn-download-attachment, #btn-download-repair-attachment, #btn-download-issue-attachment', function (e) {
        e.preventDefault();
        e.stopPropagation();
        const url = $(this).attr('href');
        if(url && url !== '#') {
            const a = document.createElement('a');
            a.href = url;
            a.download = '';
            document.body.appendChild(a);
            a.click();
            document.body.removeChild(a);
        }
        return false;
    });

});

