class Equipment {

    constructor() {
        this.allowOperation = false;
    }

    init() {
        this.openDocument();
        this.initShrinkPage();
        this.initUploadDocument();
        this.loadActivityTable();
        this.bindAddActivityButton();
        this.bindAddInstallation();
        this.bindDeleteInstallation();
        this.bindEditInstallation();
        this.initPageMappingInfo();
        this.initIssuesGrid();
        this.bindOffcanvasEvents();
        this.bindManagerFinalization();
    }

    bindOffcanvasEvents() {
        const offcanvasEl = document.getElementById('rightbar-offcanvas');
        if (offcanvasEl) {
            offcanvasEl.addEventListener('hidden.bs.offcanvas', () => {
                const btnAddActivity = document.getElementById('btnAddActivity');
                if (btnAddActivity && !this.btnAddActivityInitialDisabled) {
                    btnAddActivity.disabled = false;
                }
            });
        }
    }

    openDocument() {
        document.addEventListener("click", function (e) {
            const docEl = e.target.closest(".activity-document");
            if (!docEl) return;

            e.preventDefault();

            let src, alt;
            if (docEl.tagName === "A") {
                src = docEl.getAttribute("href");
                alt = docEl.getAttribute("alt") || docEl.textContent.trim() || "Untitled";
            } else if (docEl.tagName === "IMG") {
                src = docEl.getAttribute("src");
                alt = docEl.getAttribute("alt") || "Untitled";
            } else {
                return;
            }

            const isPDF = src.toLowerCase().endsWith(".pdf");

            const modalTitle = document.getElementById("modalTitle");
            const loader = document.getElementById("loader");
            const modalImage = document.getElementById("modalImage");
            const modalPDF = document.getElementById("modalPDF");

            modalTitle.textContent = alt;
            loader.style.display = "block";
            modalImage.classList.add("d-none");
            modalPDF.classList.add("d-none");

            if (isPDF) {
                modalPDF.src = src;
                modalPDF.onload = () => {
                    loader.style.display = "none";
                    modalPDF.classList.remove("d-none");
                };
                modalPDF.onerror = () => {
                    loader.style.display = "none";
                    modalPDF.classList.add("d-none");
                    this.showToast("Failed to load PDF document !", "error", "top-center");
                };
            } else {
                modalImage.src = src;
                modalImage.onload = () => {
                    loader.style.display = "none";
                    modalImage.classList.remove("d-none");
                };
                modalImage.onerror = () => {
                    loader.style.display = "none";
                    modalImage.classList.add("d-none");
                    this.showToast("Failed to load image !", "error", "top-center");
                };
            }

            const fileModal = new bootstrap.Modal(document.getElementById('fileModal'));
            fileModal.show();

            const btnClose = document.getElementById("btnCloseModal");
            btnClose.onclick = () => fileModal.hide();
        });
    }

    initIssuesGrid() {
        const el = document.getElementById('issues-grid');
        if (!el || typeof gridjs === 'undefined') return;
        const url = `?handler=IssueGrid&id=${EQUIPMENT_ID}`;
        const grid = new gridjs.Grid({
            columns: [
                { name: 'Issue', sort: false },
                { name: 'Activity', sort: true },
                { name: 'Created At', sort: true },
                { name: 'Created By', sort: true }
            ],
            server: {
                url,
                then: data => (data.items || []).map(item => [
                    item.description,
                    item.activityName,
                    item.createdAt,
                    item.createdBy
                ]),
                total: data => data.total || 0
            },
            pagination: { limit: 10 },
            search: true,
            sort: { enabled: true }
        });
        grid.render(el);
        this._issuesGrid = grid;
        this.fetchIssueCount();
    }

    refreshIssuesGrid() {
        const el = document.getElementById('issues-grid');
        if (!el || !this._issuesGrid || typeof gridjs === 'undefined') return;
        const url = `?handler=IssueGrid&id=${EQUIPMENT_ID}`;
        this._issuesGrid
            .updateConfig({
                server: {
                    url,
                    then: data => (data.items || []).map(item => [
                        item.description,
                        item.activityName,
                        item.createdAt,
                        item.createdBy
                    ]),
                    total: data => data.total || 0
                }
            })
            .forceRender();
        this.fetchIssueCount();
    }

    async fetchIssueCount() {
        try {
            const counterEl = document.getElementById('total-issues');
            if (!counterEl) return;
            const res = await fetch(`?handler=IssueCount&id=${EQUIPMENT_ID}`, { credentials: 'same-origin' });
            const json = await res.json();
            const total = (json && typeof json.total === 'number') ? json.total : 0;
            counterEl.textContent = total > 0 ? String(total) : '';
        } catch (_) { }
    }
    async showActivityOffcanvasSkeleton() {
        const titleEl = document.getElementById('offcanvas-title');
        const statusEl = document.getElementById('offcanvas-status');
        const spvDateEl = document.getElementById('offcanvas-date-spv');
        const shDateEl = document.getElementById('offcanvas-date-sh');
        const managerDateEl = document.getElementById('offcanvas-date-manager');
        const approvalDatesContainer = document.getElementById('approval-dates-container');
        const finalizationContainer = document.getElementById('finalization-date-container');
        const listEl = document.getElementById('offcanvas-installations');
        const saveBtn = document.querySelector('.activity-canvas button.btn-secondary');
        const logEl = document.getElementById('section-log');

        if (titleEl) titleEl.innerHTML = `<span class="skeleton" style="width:180px;"></span>`;
        if (statusEl) statusEl.innerHTML = `<span class="skeleton" style="width:120px;"></span>`;
        if (spvDateEl) spvDateEl.innerHTML = `<span class="skeleton" style="width:80px;"></span>`;
        if (shDateEl) shDateEl.innerHTML = `<span class="skeleton" style="width:80px;"></span>`;
        if (saveBtn) saveBtn.disabled = true;

        if (listEl) {
            listEl.innerHTML = [1, 2, 3].map(() => `
                <div class="d-flex justify-content-between align-items-center mb-2">
                    <div class="d-flex align-items-center gap-2">
                        <div class="skeleton-circle"></div>
                        <div class="skeleton" style="width:120px;"></div>
                    </div>
                    <div class="d-flex gap-2">
                        <div class="skeleton" style="width:24px; height:24px;"></div>
                        <div class="skeleton" style="width:24px; height:24px;"></div>
                    </div>
                </div>
            `).join('');
        }

        if (logEl) {
            logEl.innerHTML = [1, 2, 3].map(() => `
                <div class="mb-3 small">
                    <span class="skeleton" style="width:100%; height:14px; display:block;"></span>
                    <span class="skeleton" style="width:50%; height:12px; display:block; margin-top:2px;"></span>
                </div>
            `).join('');
        }
    }

    enableDragSort(activityId, isStaffRestricted = false) {
        // Prevent sorting for Manager (5), SPV (2), SH (3), and restricted Staff
        if (typeof CURRENT_ROLE_ID !== 'undefined' && (CURRENT_ROLE_ID === 5 || CURRENT_ROLE_ID === 2 || CURRENT_ROLE_ID === 3 || isStaffRestricted)) return;

        const listEl = document.getElementById('offcanvas-installations');
        if (!listEl) return;

        if (listEl._sortable) {
            listEl._sortable.destroy();
        }

        if (typeof Sortable !== 'undefined') {
            const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value;

            const sortableInstance = Sortable.create(listEl, {
                handle: '.handle',
                animation: 150,
                ghostClass: 'sortable-ghost',
                onEnd: async () => {
                    const orderData = Array.from(listEl.children).map((c, i) => ({
                        id: c.dataset.installId,
                        order: i + 1
                    }));

                    const payload = { ActivityId: activityId, Installations: orderData };

                    try {
                        const response = await fetch('?handler=ReorderInstallation', {
                            method: 'POST',
                            headers: {
                                'Content-Type': 'application/json',
                                'RequestVerificationToken': token
                            },
                            credentials: 'same-origin',
                            body: JSON.stringify(payload)
                        });

                        const json = await response.json();

                        if (json?.success) {
                            this.showToast("Reorder positions updated successfully!", "success", "top-right");
                            const logEl = document.getElementById('section-log');
                            if (logEl && json.log) {
                                if (logEl.innerText.includes('-- NO LOGS FOUND --')) logEl.innerHTML = '';
                                const div = document.createElement('div');
                                div.className = 'mb-3 small';
                                div.innerHTML = `${json.log.note}<br><small class="text-secondary">${json.log.date}</small>`;
                                logEl.prepend(div);
                            }
                        } else {
                            this.showToast(json?.message || "Failed to reorder data!", "danger", "top-right");
                        }
                    } catch (err) {
                        this.showToast("Error while saving reorder changes!", "danger", "top-right");
                    }
                }
            });

            listEl._sortable = sortableInstance;
        }
    }

    lockMappingUI() {
        const listEl = document.getElementById('offcanvas-installations');
        const nyCheck = document.getElementById('mapping-ny-check');
        const remark = document.getElementById('remark-input');
        const saveBtn = document.getElementById('btn-save-mapping');

        listEl.querySelectorAll('input[type="checkbox"]').forEach(cb => {
            cb.disabled = true;
        });

        nyCheck.disabled = true;
        remark.disabled = true;
        saveBtn.disabled = true;
    }

    bindCheckboxLogic(defaultStatus = 0, isStaffRestricted = false) {
        const nyCheck = document.getElementById('mapping-ny-check');
        const listEl = document.getElementById('offcanvas-installations');
        const saveBtn = document.getElementById('btn-save-mapping');
        const addBtn = document.getElementById('btnAddInstallation');
        const btnAddActivity = document.getElementById('btnAddActivity');
        const remarkInput = document.getElementById('remark-input');

        if (!nyCheck || !saveBtn) return;

        const isReadOnly = Number(defaultStatus) === 1 || Number(defaultStatus) === 3 || Number(defaultStatus) === 4;

        if (remarkInput) {
            const isManager = typeof CURRENT_ROLE_ID !== 'undefined' && CURRENT_ROLE_ID === 5;
            remarkInput.disabled = isStaffRestricted || (!isManager && isReadOnly);
        }

        const toggleState = () => {
            const items = listEl ? Array.from(listEl.querySelectorAll('input[type="checkbox"]')) : [];
            const anyMappingChecked = items.some(cb => cb.checked);
            const isManager = typeof CURRENT_ROLE_ID !== 'undefined' && CURRENT_ROLE_ID === 5;

            items.forEach(cb => {
                cb.disabled = isReadOnly || isManager || isStaffRestricted || (Number(defaultStatus) === 0 || Number(defaultStatus) === 2 ? nyCheck.checked : false);
            });

            listEl?.querySelectorAll('i[data-action], svg.handle').forEach(el => {
                if (el.classList.contains('handle')) {
                    el.style.display = (isReadOnly || isManager || isStaffRestricted) ? 'none' : '';
                } else {
                    const disabled = isReadOnly || isManager || isStaffRestricted || (Number(defaultStatus) === 0 || Number(defaultStatus) === 2 ? nyCheck.checked : false);
                    el.style.pointerEvents = disabled ? 'none' : '';
                    el.style.opacity = disabled ? 0.5 : 1;
                }
            });

            nyCheck.disabled = isReadOnly || anyMappingChecked || isManager || isStaffRestricted;
            if (addBtn) addBtn.disabled = isReadOnly || isManager || isStaffRestricted || nyCheck.checked;

            if (btnAddActivity) {
                const allChecked = items.length > 0 && items.every(cb => cb.checked);
                if (allChecked) {
                    btnAddActivity.disabled = true;
                } else if (!this.btnAddActivityInitialDisabled) {
                    btnAddActivity.disabled = false;
                }
            }

            // Since mappingGroup is removed and StatusMapping is always 1, we consider it enabled by default unless readOnly
            saveBtn.disabled = isReadOnly || isManager || isStaffRestricted;
        };

        nyCheck.addEventListener('change', toggleState);
        listEl?.addEventListener('change', toggleState);

        toggleState();
    }

    async showActivityOffcanvas(activityId) {
        const offcanvasEl = document.getElementById('rightbar-offcanvas');
        offcanvasEl?.setAttribute('data-activity-id', String(activityId));
        const bsOffcanvas = new bootstrap.Offcanvas(offcanvasEl);
        bsOffcanvas.show();

        await this.showActivityOffcanvasSkeleton();

        const [detail, logs] = await Promise.all([
            fetch(`?handler=ActivityDetail&id=${EQUIPMENT_ID}&activityId=${activityId}`, { credentials: 'same-origin' })
                .then(res => res.json())
                .catch(() => null),
            fetch(`?handler=ActivityLogs&id=${EQUIPMENT_ID}&activityId=${activityId}`, { credentials: 'same-origin' })
                .then(res => res.json())
                .catch(() => [])
        ]);

        const titleEl = document.getElementById('offcanvas-title');
        const statusEl = document.getElementById('offcanvas-status');
        const spvDateEl = document.getElementById('offcanvas-date-spv');
        const shDateEl = document.getElementById('offcanvas-date-sh');
        const managerDateEl = document.getElementById('offcanvas-date-manager');
        const approvalDatesContainer = document.getElementById('approval-dates-container');
        const finalizationContainer = document.getElementById('finalization-date-container');
        const listEl = document.getElementById('offcanvas-installations');
        const remarkEl = document.getElementById('remark-input');
        const nyCheck = document.getElementById('mapping-ny-check');
        const logEl = document.getElementById('section-log');

        if (detail && detail.success) {
            if (titleEl) titleEl.textContent = detail.title || '';
            if (statusEl) {
                statusEl.textContent = detail.statusText || '';
                statusEl.className = 'fw-bold'; // Reset base classes
                if (detail.statusText === "Approved" || detail.statusText === "Approved By Manager") {
                    statusEl.classList.add("text-success");
                } else if (detail.statusText === "Rejected") {
                    statusEl.classList.add("text-danger");
                } else if (detail.statusText !== "-") {
                    statusEl.classList.add("text-secondary");
                }
            }
            if (spvDateEl) spvDateEl.textContent = detail.spvApprovedDate || '-';
            if (shDateEl) shDateEl.textContent = detail.shApprovedDate || '-';
            if (managerDateEl) managerDateEl.textContent = detail.managerApprovedDate || '-';

            if (approvalDatesContainer) {
                if (detail.statusMapping === 0 || detail.statusActivity === 0) {
                    approvalDatesContainer.style.display = 'none';
                } else {
                    approvalDatesContainer.style.display = 'block';
                }
            }

            if (finalizationContainer) {
                if (Number(detail.progress) === 100) {
                    finalizationContainer.style.display = 'block';
                } else {
                    finalizationContainer.style.display = 'none';
                }
            }

            if (remarkEl && document.activeElement !== remarkEl) {
                remarkEl.value = detail.remark || '';
                const isManager = typeof CURRENT_ROLE_ID !== 'undefined' && CURRENT_ROLE_ID === 5;
                if (detail.isStaffRestricted) remarkEl.disabled = true;
            }
            if (nyCheck && document.activeElement !== nyCheck) {
                nyCheck.checked = Boolean(detail.finalNyCheck);
                const isManager = typeof CURRENT_ROLE_ID !== 'undefined' && CURRENT_ROLE_ID === 5;
                if (isManager || detail.isStaffRestricted) nyCheck.disabled = true;
            }

            const approveBtn = document.getElementById('btn-approve');
            const rejectBtn = document.getElementById('btn-reject');
            const canApprove = typeof CURRENT_ROLE_ID !== 'undefined' && detail.currentRoleId === CURRENT_ROLE_ID;
            const hideActions = detail.statusActivity !== 1 && detail.statusActivity !== 4 && detail.statusActivity !== 3;

            // Check restriction: exclusively for MANAGER (role 5) if progress is 100
            const isManager = typeof CURRENT_ROLE_ID !== 'undefined' && CURRENT_ROLE_ID === 5;
            let restricted = false;
            if (typeof detail.progress !== 'undefined') {
                const progress = Number(detail.progress);
                // Manager restricted if progress is NOT 100
                if (isManager && progress !== 100) {
                    restricted = true;
                }
                // Other roles are NOT restricted by progress
            }

            // Check Maintenance Area match
            if (detail.isMaMatch === false && !isManager) {
                restricted = true;
            }

            if (approveBtn) {
                if (hideActions || restricted) {
                    approveBtn.classList.add('d-none');
                } else {
                    approveBtn.disabled = !canApprove;
                    approveBtn.classList.remove('d-none');
                }
            }
            if (rejectBtn) {
                if (hideActions || restricted) {
                    rejectBtn.classList.add('d-none');
                } else {
                    rejectBtn.disabled = !canApprove;
                    rejectBtn.classList.remove('d-none');
                }
            }

            // Manager Section Visibility Logic
            const managerSection = document.getElementById('manager-section');
            if (managerSection) {
                const isManager = typeof CURRENT_ROLE_ID !== 'undefined' && CURRENT_ROLE_ID === 5;
                const isProgressComplete = Number(detail.progress) === 100;
                if (isManager && isProgressComplete) {
                    managerSection.classList.remove('d-none');
                } else {
                    managerSection.classList.add('d-none');
                }
            }

            if (listEl) {
                listEl.innerHTML = '';
                const sorted = (detail.installations || []).sort((a, b) => a.order - b.order);
                const isManager = typeof CURRENT_ROLE_ID !== 'undefined' && CURRENT_ROLE_ID === 5;
                const isSPV = typeof CURRENT_ROLE_ID !== 'undefined' && CURRENT_ROLE_ID === 2;
                const isSH = typeof CURRENT_ROLE_ID !== 'undefined' && CURRENT_ROLE_ID === 3;
                const disableInteractions = isManager || isSPV || isSH || detail.isStaffRestricted;

                sorted.forEach(ins => {
                    const block = document.createElement('div');
                    block.className = 'd-flex justify-content-between align-items-center mb-2 draggable-item';
                    block.setAttribute('data-install-id', String(ins.id));

                    block.innerHTML = `
                        <div class="d-flex align-items-center">
                            <svg class="handle cursor-pointer" xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 16 16" style="${disableInteractions ? 'display:none;' : ''}">
                                <path fill="currentColor" fill-rule="evenodd"
                                    d="M5.5 4.75a.75.75 0 1 1 1.5 0 0.75.75 0 0 1-1.5 0
                                    m3.5 0a.75.75 0 1 1 1.5 0 0.75.75 0 0 1-1.5 0
                                    M5.5 7.995a.75.75 0 1 1 1.5 0 0.75.75 0 0 1-1.5 0
                                    m3.5 0a.75.75 0 1 1 1.5 0 0.75.75 0 0 1-1.5 0
                                    M5.5 11.25a.75.75 0 1 1 1.5 0 0.75.75 0 0 1-1.5 0
                                    m3.5 0a.75.75 0 1 1 1.5 0 0.75.75 0 0 1-1.5 0"/>
                            </svg>
                            <div class="form-check form-todo ps-4">
                                <input type="checkbox" class="form-check-input rounded-circle mt-0 fs-18" 
                                    data-install-status="${ins.status ? 'true' : ''}" ${ins.status ? 'checked' : ''} ${disableInteractions ? 'disabled' : ''}>
                                <label class="form-check-label">${ins.name}</label>
                            </div>
                        </div>
                        <div>
                            <i class="bx bx-pencil text-warning fs-4 cursor-pointer" data-action="edit-installation" data-id="${ins.id}" style="${disableInteractions ? 'pointer-events:none; opacity:0.5;' : ''}"></i>
                            <i class="bx bx-trash text-danger fs-4 cursor-pointer" data-action="delete-installation" data-id="${ins.id}" style="${disableInteractions ? 'pointer-events:none; opacity:0.5;' : ''}"></i>
                        </div>
                    `;
                    listEl.appendChild(block);
                });
            }

        } else {
            if (listEl)
                listEl.innerHTML = `<div class="text-center text-muted py-3">-- NO INSTALLATIONS FOUND --</div>`;
        }

        if (logEl) {
            logEl.innerHTML = '';
            if (logs && logs.length > 0) {
                logs.forEach(lg => {
                    const div = document.createElement('div');
                    div.className = 'mb-3 small';
                    div.innerHTML = `${lg.note}<br><small class="text-secondary">${lg.date}</small>`;
                    logEl.appendChild(div);
                });
            } else {
                logEl.innerHTML = `<div class="alert alert-light bg-light mb-0 text-center" role="alert">-- NO LOGS FOUND --</div>`;
            }
        }

        this.bindCheckboxLogic(detail.statusActivity, detail.isStaffRestricted);

        this.enableDragSort(activityId, detail.isStaffRestricted);
        this.bindPostMapping();

        const approveBtn = document.getElementById('btn-approve');
        if (approveBtn) {
            const cleanApprove = approveBtn.cloneNode(true);
            approveBtn.parentNode.replaceChild(cleanApprove, approveBtn);
            const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value;
            cleanApprove.addEventListener('click', async () => {
                const original = cleanApprove.textContent;
                cleanApprove.disabled = true;
                cleanApprove.textContent = 'Approving...';

                // Disable reject button while approving
                const rejectBtn = document.getElementById('btn-reject');
                if (rejectBtn) rejectBtn.disabled = true;

                try {
                    const res = await fetch('?handler=ApproveActivity', {
                        method: 'POST',
                        headers: {
                            'Content-Type': 'application/json',
                            'RequestVerificationToken': token
                        },
                        credentials: 'same-origin',
                        body: JSON.stringify({ ActivityId: activityId })
                    });
                    const json = await res.json();
                    if (json?.success) {
                        this.showToast('Approved successfully', 'success', 'top-right');
                        const progressEl = document.querySelector('#mapping-progress');
                        if (progressEl && typeof json.progress !== 'undefined') {
                            progressEl.style.width = `${json.progress}%`;
                        }
                        const progressValEl = document.getElementById('summary-progress-val');
                        if (progressValEl && typeof json.progress !== 'undefined') {
                            // Only update summary progress if NOT SPV (Role 2)
                            if (typeof CURRENT_ROLE_ID !== 'undefined' && CURRENT_ROLE_ID !== 2) {
                                progressValEl.textContent = json.progress;
                            }
                        }
                        if (typeof json.statusActivity !== 'undefined' && typeof json.activityId !== 'undefined') {
                            const row = document.querySelector(`#activity-body tr[data-activity-id="${json.activityId}"]`);
                            if (row && row.children && row.children.length >= 3) {
                                const statusCell = row.children[2];
                                if (json.statusActivity === 3) {
                                    statusCell.innerHTML = '<span class="badge rounded-pill bg-success badge-status">Approved</span>';
                                } else if (json.statusActivity === 4) {
                                    statusCell.innerHTML = '<span class="badge rounded-pill bg-success badge-status">Approved By Manager</span>';
                                }
                            }
                        }

                        // Add approval log
                        const logEl = document.getElementById('section-log');
                        if (logEl && json.log) {
                            if (logEl.innerText.includes('-- NO LOGS FOUND --')) logEl.innerHTML = '';
                            const div = document.createElement('div');
                            div.className = 'mb-3 small';
                            div.innerHTML = `${json.log.note}<br><small class="text-secondary">${json.log.date}</small>`;
                            logEl.prepend(div);
                        }

                        // Update Finalization Date UI if status is 4 (ApproveByManager)
                        if (json.statusActivity === 4) {
                            if (finalizationContainer) finalizationContainer.style.display = 'block';
                            if (managerDateEl && json.log && json.log.date) {
                                managerDateEl.textContent = json.log.date;
                            }
                        }

                        cleanApprove.textContent = original;
                        cleanApprove.disabled = true;
                        cleanApprove.classList.add('d-none');
                        const rejectBtn = document.getElementById('btn-reject');
                        if (rejectBtn) {
                            rejectBtn.disabled = true;
                            rejectBtn.classList.add('d-none');
                        }
                    } else {
                        this.showToast(json?.message || 'Approve failed', 'danger', 'top-right');
                        cleanApprove.textContent = original;
                        cleanApprove.disabled = false;
                        if (rejectBtn) rejectBtn.disabled = false;
                    }
                    new ActionCounter().update();
                } catch {
                    this.showToast('Network error', 'danger', 'top-right');
                    cleanApprove.textContent = original;
                    cleanApprove.disabled = false;
                    if (rejectBtn) rejectBtn.disabled = false;
                }
            });
        }

        const rejectBtn = document.getElementById('btn-reject');
        if (rejectBtn) {
            const cleanReject = rejectBtn.cloneNode(true);
            rejectBtn.parentNode.replaceChild(cleanReject, rejectBtn);

            // Locate the modal - first check if we already moved it to body
            let rejectModalEl = document.querySelector('body > #rejectModal');

            // If not in body, look in offcanvas and move it
            if (!rejectModalEl) {
                const offcanvasModal = document.querySelector('#rightbar-offcanvas #rejectModal');
                if (offcanvasModal) {
                    document.body.appendChild(offcanvasModal);
                    rejectModalEl = offcanvasModal;
                }
            }

            if (rejectModalEl) {
                const rejectModal = new bootstrap.Modal(rejectModalEl);
                const confirmRejectBtn = rejectModalEl.querySelector('#btn-confirm-reject');
                const rejectReasonInput = rejectModalEl.querySelector('#rejectReason');

                // Ensure close buttons work by manually attaching listeners if needed
                rejectModalEl.querySelectorAll('[data-bs-dismiss="modal"]').forEach(btn => {
                    btn.addEventListener('click', () => rejectModal.hide());
                    btn.disabled = false; // Ensure it's not disabled
                });

                cleanReject.addEventListener('click', () => {
                    if (rejectReasonInput) rejectReasonInput.value = '';

                    // Disable approve button when opening reject modal
                    const approveBtn = document.getElementById('btn-approve');
                    if (approveBtn) approveBtn.disabled = true;

                    rejectModal.show();
                });

                // Re-enable approve button if reject modal is closed without confirming
                rejectModalEl.addEventListener('hidden.bs.modal', () => {
                    const approveBtn = document.getElementById('btn-approve');
                    if (approveBtn && !cleanReject.classList.contains('d-none')) {
                        approveBtn.disabled = false;
                    }
                });

                if (confirmRejectBtn) {
                    // Remove existing listeners if any by cloning
                    const cleanConfirm = confirmRejectBtn.cloneNode(true);
                    confirmRejectBtn.parentNode.replaceChild(cleanConfirm, confirmRejectBtn);

                    const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value;

                    cleanConfirm.addEventListener('click', async () => {
                        const original = cleanConfirm.textContent;
                        const reason = rejectReasonInput?.value || '';

                        cleanConfirm.disabled = true;
                        cleanConfirm.textContent = 'Rejecting...';

                        try {
                            const res = await fetch('?handler=RejectActivity', {
                                method: 'POST',
                                headers: {
                                    'Content-Type': 'application/json',
                                    'RequestVerificationToken': token
                                },
                                credentials: 'same-origin',
                                body: JSON.stringify({ ActivityId: activityId, Reason: reason })
                            });
                            const json = await res.json();
                            if (json?.success) {
                                this.showToast('Rejected successfully', 'success', 'top-right');
                                const progressEl = document.querySelector('#mapping-progress');
                                if (progressEl && typeof json.progress !== 'undefined') {
                                    progressEl.style.width = `${json.progress}%`;
                                }
                                if (typeof json.statusActivity !== 'undefined' && typeof json.activityId !== 'undefined') {
                                    const row = document.querySelector(`#activity-body tr[data-activity-id="${json.activityId}"]`);
                                    if (row && row.children && row.children.length >= 3) {
                                        const statusCell = row.children[2];
                                        if (json.statusActivity === 2) {
                                            statusCell.innerHTML = '<span class="badge rounded-pill bg-danger badge-status">Rejected</span>';
                                        }
                                    }
                                }

                                rejectModal.hide();
                                cleanReject.disabled = true;
                                cleanReject.classList.add('d-none');

                                const approveBtn2 = document.getElementById('btn-approve');
                                if (approveBtn2) {
                                    approveBtn2.disabled = true;
                                    approveBtn2.classList.add('d-none');
                                }

                                // Add rejection log
                                const logEl = document.getElementById('section-log');
                                if (logEl && json.log) {
                                    if (logEl.innerText.includes('-- NO LOGS FOUND --')) logEl.innerHTML = '';
                                    const div = document.createElement('div');
                                    div.className = 'mb-3 small';
                                    div.innerHTML = `${json.log.note}<br><small class="text-secondary">${json.log.date}</small>`;
                                    logEl.prepend(div);
                                }

                                new ActionCounter().update();
                            } else {
                                this.showToast(json?.message || 'Reject failed', 'danger', 'top-right');
                            }
                        } catch {
                            this.showToast('Network error', 'danger', 'top-right');
                        } finally {
                            cleanConfirm.textContent = original;
                            cleanConfirm.disabled = false;
                        }
                    });
                }
            }

            if (Number(detail.statusActivity) === 1 || Number(detail.statusActivity) === 3 || Number(detail.statusActivity) === 4) this.lockMappingUI();
        }
    }

    initShrinkPage() {
        document.addEventListener("click", async (e) => {
            const row = e.target.closest("#activity-body tr");
            if (!row) return;
            const activityId = parseInt(row.getAttribute('data-activity-id') || '0', 10);
            if (!activityId) return;

            document.querySelector('.mapping-wrapper')?.classList.add('shrink');

            if (typeof this.showActivityOffcanvas === 'function') {
                this.showActivityOffcanvas(activityId);
            }
        });

        document.addEventListener("hidden.bs.offcanvas", function () {
            document.querySelector('.mapping-wrapper')?.classList.remove('shrink');
        });
    }

    initUploadDocument() {
        const MAX_IMAGE_MB = 5;
        const MAX_FILE_MB = 20;
        const dropzone = document.getElementById("uploadDropzone");
        const fileInput = document.getElementById("imageUploadInput");
        dropzone?.addEventListener("click", () => fileInput?.click());
        dropzone?.addEventListener("dragover", e => { e.preventDefault(); dropzone.style.background = "#eee"; });
        dropzone?.addEventListener("dragleave", () => dropzone.style.background = "#fafafa");
        dropzone?.addEventListener("drop", e => { e.preventDefault(); fileInput.files = e.dataTransfer.files; dropzone.style.background = "#fafafa"; renderSelectionList(fileInput, 'imageUploadList', { imagesOnly: true, maxMb: MAX_IMAGE_MB }); });

        function formatBytes(bytes) {
            const mb = bytes / (1024 * 1024);
            return `${mb.toFixed(2)} MB`;
        }
        function formatDate(ms) {
            const d = new Date(ms);
            const dd = String(d.getDate()).padStart(2, '0');
            const mm = String(d.getMonth() + 1).padStart(2, '0');
            const yyyy = d.getFullYear();
            return `${dd}/${mm}/${yyyy}`;
        }
        const ALLOWED_DOC_EXT = ['xls', 'xlsx', 'csv', 'docx', 'pdf'];
        function renderSelectionList(inputEl, containerId, opts) {
            const imagesOnly = !!(opts && opts.imagesOnly);
            const allowedExt = opts && opts.allowedExt ? opts.allowedExt : null;
            const maxMb = opts && typeof opts.maxMb === 'number' ? opts.maxMb : MAX_FILE_MB;
            const container = document.getElementById(containerId);
            if (!container || !inputEl) return;
            container.innerHTML = '';
            const renameMapKeyPrefix = inputEl.id + ':';
            Array.from(inputEl.files || []).forEach((file, idx) => {
                const isImage = !!file.type?.startsWith('image/');
                const tooLarge = file.size > maxMb * 1024 * 1024;
                const extLower = (file.name.split('.').pop() || '').toLowerCase();
                const invalidType = (imagesOnly && !isImage) || (allowedExt && !allowedExt.includes(extLower));
                const status = invalidType || tooLarge ? 'error' : 'ok';
                const icon = status === 'ok' ? 'bx bx-check text-success' : 'bx bx-x text-danger';
                const msg = tooLarge ? `Maximum file size is ${maxMb}MB` : (invalidType ? 'Unsupported file type' : '');
                const baseName = file.name.replace(/\.[^\.]+$/, '');
                const row = document.createElement('div');
                row.className = 'border rounded p-2 d-flex align-items-start justify-content-between mb-2';
                row.innerHTML = `
                    <div class="d-flex align-items-start gap-2 w-100">
                        <i class="${icon}"></i>
                        <div class="flex-grow-1">
                            <div class="d-flex align-items-center gap-2">
                                <input type="text" class="form-control form-control-sm" value="${baseName}" data-rename-index="${idx}" data-rename-target="${inputEl.id}" style="max-width:240px;">
                                <span class="text-muted">.${extLower}</span>
                            </div>
                            <div class="fs-12 ${status === 'error' ? 'text-danger' : 'text-muted'} mt-1">${formatBytes(file.size)} | ${formatDate(file.lastModified)}${msg ? ' | ' + msg : ''}</div>
                        </div>
                    </div>
                    <a href="#" class="text-decoration-none ms-2" data-action="remove-selected" data-target="${inputEl.id}" data-index="${idx}">${status === 'error' ? '<i class="bx bx-trash"></i>' : 'Cancel'}</a>`;
                container.appendChild(row);
                const input = row.querySelector('[data-rename-index]');
                if (input) {
                    const k = renameMapKeyPrefix + idx;
                    window.__uploadRenameMap = window.__uploadRenameMap || {};
                    window.__uploadRenameMap[k] = baseName;
                    input.addEventListener('input', (e) => {
                        window.__uploadRenameMap[k] = e.target.value || '';
                    });
                }
            });
        }

        fileInput?.addEventListener('change', e => {
            renderSelectionList(fileInput, 'imageUploadList', { imagesOnly: true, maxMb: MAX_IMAGE_MB });
        });

        document.getElementById("uploadForm")?.addEventListener("submit", async (e) => {
            e.preventDefault();
            const form = e.target;
            const files = Array.from(fileInput?.files || []);
            const hasInvalid = files.some(f => f.size > MAX_IMAGE_MB * 1024 * 1024 || !f.type?.startsWith('image/'));
            if (hasInvalid) { Swal.fire({ icon: 'error', title: 'Error', text: 'Image max 5MB. Please remove invalid files.' }); return; }
            const submitBtn = form.querySelector("button[type='submit']");
            const originalText = submitBtn ? submitBtn.innerHTML : '';
            if (submitBtn) {
                submitBtn.disabled = true;
                submitBtn.innerHTML = '<span class="spinner-border spinner-border-sm me-1" role="status" aria-hidden="true"></span>Uploading...';
            }
            const dt = new DataTransfer();
            const prefix = (fileInput?.id || '') + ':';
            files.forEach((f, i) => {
                const extLower = (f.name.split('.').pop() || '').toLowerCase();
                const key = prefix + i;
                const base = (window.__uploadRenameMap && window.__uploadRenameMap[key]) ? window.__uploadRenameMap[key].trim() : '';
                const safeBase = base.replace(/[\\/:*?"<>|]/g, '') || f.name.replace(/\.[^\.]+$/, '');
                const newName = `${safeBase}.${extLower}`;
                const renamed = new File([f], newName, { type: f.type, lastModified: f.lastModified });
                dt.items.add(renamed);
            });
            fileInput.files = dt.files;
            const data = new FormData(form);
            const res = await fetch(form.action, { method: 'POST', body: data });
            const ct = res.headers.get('content-type') || '';
            if (ct.includes('application/json')) {
                const json = await res.json();
                if (!json.success) {
                    const msg = json.message || 'Upload failed';
                    Swal.fire({ icon: 'error', title: 'Error', text: msg });
                    if (submitBtn) { submitBtn.disabled = false; submitBtn.innerHTML = originalText; }
                    return;
                }
                const images = Array.isArray(json.images) ? json.images : [];
                const tbody = document.getElementById('imagesTbody');
                if (tbody) {
                    const noRow = tbody.querySelector('tr td[colspan="5"]');
                    if (noRow) tbody.innerHTML = '';
                    images.forEach(img => {
                        const sizeMb = img.size ? (img.size / (1024 * 1024)).toFixed(2) : null;
                        const tr = document.createElement('tr');
                        tr.innerHTML = `
                            <td>
                                <img src="${img.path}" alt="${img.name}" class="img-thumbnail" style="max-height:60px; object-fit:cover;" />
                                ${img.isThumbnail ? '<span class="badge badge-soft-info ms-1">Thumbnail</span>' : ''}
                            </td>
                            <td>${img.name}</td>
                            <td>${new Date(img.updatedAt).toLocaleDateString('en-GB')}</td>
                            <td>${sizeMb ? `${Number(sizeMb).toFixed(2)} MB` : '-'}</td>
                            <td class="text-end">
                                <div class="dropdown">
                                    <button class="btn btn-link text-muted" type="button" data-bs-toggle="dropdown" aria-expanded="false">
                                        <i class="bx bx-dots-vertical-rounded"></i>
                                    </button>
                                    <ul class="dropdown-menu dropdown-menu-end">
                                        <li><a class="dropdown-item" href="#" data-action="thumbnail" data-id="${img.id}">Set as Thumbnail</a></li>
                                        <li><a class="dropdown-item" href="#" data-action="rename" data-id="${img.id}" data-name="${img.name}">Rename</a></li>
                                        <li><a class="dropdown-item" href="${img.path}" target="_blank" rel="noopener noreferrer">View Image</a></li>
                                        <li><a class="dropdown-item" href="${img.path}" download="${img.name}">Download</a></li>
                                        <li><a class="dropdown-item text-danger" href="#" data-action="delete" data-id="${img.id}">Delete</a></li>
                                    </ul>
                                </div>
                            </td>`;
                        tbody.prepend(tr);
                    });
                }
                const modalEl = document.getElementById('uploadModal');
                if (modalEl) {
                    const modal = bootstrap.Modal.getInstance(modalEl) || new bootstrap.Modal(modalEl);
                    modal.hide();
                }
                if (submitBtn) submitBtn.disabled = false;
                if (submitBtn) submitBtn.innerHTML = originalText;
                if (fileInput) { fileInput.value = ''; }
                const list = document.getElementById('imageUploadList');
                if (list) list.innerHTML = '';
                return;
            }
            if (submitBtn) submitBtn.disabled = false;
            if (submitBtn) submitBtn.innerHTML = originalText;
        });

        document.addEventListener('click', async (e) => {
            const el = e.target.closest('[data-action="thumbnail"]');
            if (!el) return;
            e.preventDefault();
            const imageId = el.getAttribute('data-id');
            const form = document.getElementById('thumbnailForm');
            form.querySelector('[name="imageId"]').value = imageId || '';
            const fd = new FormData(form);
            const res = await fetch(form.action, { method: 'POST', body: fd });
            const ct = res.headers.get('content-type') || '';
            if (ct.includes('application/json')) {
                const json = await res.json();
                if (!json.success) {
                    const msg = json.message || 'Failed to set thumbnail';
                    Swal.fire({ icon: 'error', title: 'Error', text: msg });
                    return;
                }
                Swal.fire({ icon: 'success', title: 'Success', text: 'Thumbnail updated' }).then(() => window.location.reload());
                return;
            }
            window.location.reload();
        });

        document.addEventListener('click', (e) => {
            const el = e.target.closest('[data-action="rename"]');
            if (!el) return;
            e.preventDefault();
            const id = el.getAttribute('data-id');
            const name = el.getAttribute('data-name') || '';
            const form = document.getElementById('renameForm');
            form.querySelector('[name="imageId"]').value = id || '';
            form.querySelector('[name="name"]').value = name;
            const modal = new bootstrap.Modal(document.getElementById('renameModal'));
            modal.show();
        });

        document.getElementById('renameForm')?.addEventListener('submit', async (e) => {
            e.preventDefault();
            const form = e.target;
            const fd = new FormData(form);
            const imageId = fd.get('imageId');
            const newName = fd.get('name');

            const res = await fetch(form.action, { method: 'POST', body: fd });
            const ct = res.headers.get('content-type') || '';
            if (ct.includes('application/json')) {
                const json = await res.json();
                if (!json.success) {
                    const msg = json.message || 'Rename failed';
                    Swal.fire({ icon: 'error', title: 'Error', text: msg });
                    return;
                }

                // Update DOM without reload
                const renameBtn = document.querySelector(`[data-action="rename"][data-id="${imageId}"]`);
                if (renameBtn) {
                    renameBtn.setAttribute('data-name', newName);
                    const row = renameBtn.closest('tr');
                    if (row) {
                        // Assuming the second column contains the name, but safer to find by content logic if possible
                        // Or if we check the structure in MappingDetail.cshtml:
                        // <td><img ...></td>
                        // <td>@img.Name</td>
                        const cells = row.querySelectorAll('td');
                        if (cells.length > 1) {
                            cells[1].textContent = newName;
                        }

                        // Also update download link name if exists
                        const downloadLink = row.querySelector('a[download]');
                        if (downloadLink) {
                            downloadLink.setAttribute('download', newName);
                        }
                    }
                }

                const modalEl = document.getElementById('renameModal');
                const modal = bootstrap.Modal.getInstance(modalEl);
                if (modal) modal.hide();

                Swal.fire({ icon: 'success', title: 'Success', text: 'Image renamed' });
                return;
            }
            window.location.reload();
        });

        document.addEventListener('click', async (e) => {
            const el = e.target.closest('[data-action="delete"]');
            if (!el) return;
            e.preventDefault();
            const imageId = el.getAttribute('data-id');
            const confirm = await Swal.fire({
                icon: 'warning',
                title: 'Delete Image?',
                text: 'This action cannot be undone.',
                showCancelButton: true,
                confirmButtonText: 'Delete',
                cancelButtonText: 'Cancel'
            });
            if (!confirm.isConfirmed) return;
            const form = document.getElementById('deleteForm');
            form.querySelector('[name="imageId"]').value = imageId || '';
            const fd = new FormData(form);
            const res = await fetch(form.action, { method: 'POST', body: fd });
            const ct = res.headers.get('content-type') || '';
            if (ct.includes('application/json')) {
                const json = await res.json();
                if (!json.success) {
                    const msg = json.message || 'Delete failed';
                    Swal.fire({ icon: 'error', title: 'Error', text: msg });
                    return;
                }
                const row = el.closest('tr');
                if (row) row.remove();
                const tbody = document.getElementById('imagesTbody');
                if (tbody && tbody.querySelectorAll('tr').length === 0) {
                    const empty = document.createElement('tr');
                    empty.innerHTML = '<td colspan="5" class="text-muted">No images found.</td>';
                    tbody.appendChild(empty);
                }
                Swal.fire({ icon: 'success', title: 'Deleted', text: 'Image deleted' });
                return;
            }
        });

        document.addEventListener('click', (e) => {
            const el = e.target.closest('[data-action="file-rename"]');
            if (!el) return;
            e.preventDefault();
            const id = el.getAttribute('data-id');
            const name = el.getAttribute('data-name') || '';
            const form = document.getElementById('renameFileForm');
            form.querySelector('[name="fileId"]').value = id || '';
            form.querySelector('[name="name"]').value = name;
            const modal = new bootstrap.Modal(document.getElementById('renameFileModal'));
            modal.show();
        });

        document.getElementById('renameFileForm')?.addEventListener('submit', async (e) => {
            e.preventDefault();
            const form = e.target;
            const fd = new FormData(form);
            const fileId = fd.get('fileId');
            const newName = fd.get('name');

            const res = await fetch(form.action, { method: 'POST', body: fd });
            const ct = res.headers.get('content-type') || '';
            if (ct.includes('application/json')) {
                const json = await res.json();
                if (!json.success) {
                    const msg = json.message || 'Rename failed';
                    Swal.fire({ icon: 'error', title: 'Error', text: msg });
                    return;
                }

                // Update DOM without reload
                const renameBtn = document.querySelector(`[data-action="file-rename"][data-id="${fileId}"]`);
                if (renameBtn) {
                    renameBtn.setAttribute('data-name', newName);
                    const row = renameBtn.closest('tr');
                    if (row) {
                        const nameLink = row.querySelector('.activity-document');
                        if (nameLink) nameLink.textContent = newName;
                    }
                }

                const modalEl = document.getElementById('renameFileModal');
                const modal = bootstrap.Modal.getInstance(modalEl);
                if (modal) modal.hide();

                Swal.fire({ icon: 'success', title: 'Success', text: 'File renamed' });
                return;
            }
            window.location.reload();
        });

        document.addEventListener('click', async (e) => {
            const el = e.target.closest('[data-action="file-delete"]');
            if (!el) return;
            e.preventDefault();
            const fileId = el.getAttribute('data-id');
            const confirm = await Swal.fire({
                icon: 'warning',
                title: 'Delete File?',
                text: 'This action cannot be undone.',
                showCancelButton: true,
                confirmButtonText: 'Delete',
                cancelButtonText: 'Cancel'
            });
            if (!confirm.isConfirmed) return;
            const form = document.getElementById('deleteFileForm');
            form.querySelector('[name="fileId"]').value = fileId || '';
            const fd = new FormData(form);
            const res = await fetch(form.action, { method: 'POST', body: fd });
            const ct = res.headers.get('content-type') || '';
            if (ct.includes('application/json')) {
                const json = await res.json();
                if (!json.success) {
                    const msg = json.message || 'Delete failed';
                    Swal.fire({ icon: 'error', title: 'Error', text: msg });
                    return;
                }
                Swal.fire({ icon: 'success', title: 'Deleted', text: 'File deleted' });

                // Update DOM without reload
                const row = el.closest('tr');
                if (row) row.remove();

                const tbody = document.getElementById('filesTbody');
                if (tbody && tbody.querySelectorAll('tr').length === 0) {
                    const empty = document.createElement('tr');
                    empty.innerHTML = '<td colspan="5" class="text-muted">No files found.</td>';
                    tbody.appendChild(empty);
                }
                return;
            }
            window.location.reload();
        });

        document.getElementById('uploadFileForm')?.addEventListener('submit', async (e) => {
            e.preventDefault();
            const form = e.target;
            const files = Array.from(fileUploadInput?.files || []);
            const hasInvalidSize = files.some(f => f.size > MAX_FILE_MB * 1024 * 1024);
            const hasInvalidExt = files.some(f => !ALLOWED_DOC_EXT.includes((f.name.split('.').pop() || '').toLowerCase()));
            if (hasInvalidExt) { Swal.fire({ icon: 'error', title: 'Error', text: 'Unsupported file type. Allowed: XLS, XLSX, CSV, DOCX, PDF' }); return; }
            if (hasInvalidSize) { Swal.fire({ icon: 'error', title: 'Error', text: `Please remove oversized files (max ${MAX_FILE_MB}MB).` }); return; }
            const submitBtn = form.querySelector("button[type='submit']");
            if (submitBtn) { submitBtn.disabled = true; submitBtn.innerHTML = '<span class=\"spinner-border spinner-border-sm me-1\" role=\"status\" aria-hidden=\"true\"></span>Uploading...'; }
            const dt = new DataTransfer();
            const prefix = (fileUploadInput?.id || '') + ':';
            files.forEach((f, i) => {
                const extLower = (f.name.split('.').pop() || '').toLowerCase();
                const key = prefix + i;
                const base = (window.__uploadRenameMap && window.__uploadRenameMap[key]) ? window.__uploadRenameMap[key].trim() : f.name.replace(/\.[^\.]+$/, '');
                const safeBase = base.replace(/[\\/:*?"<>|]/g, '') || f.name.replace(/\.[^\.]+$/, '');
                const newName = `${safeBase}.${extLower}`;
                const renamed = new File([f], newName, { type: f.type, lastModified: f.lastModified });
                dt.items.add(renamed);
            });
            fileUploadInput.files = dt.files;
            const data = new FormData(form);
            let res;
            try {
                res = await fetch(form.action, { method: 'POST', body: data });
            } catch (err) {
                if (submitBtn) { submitBtn.disabled = false; submitBtn.innerHTML = 'Upload'; }
                Swal.fire({ icon: 'error', title: 'Error', text: 'Network error during upload.' });
                return;
            }
            const ct = res.headers.get('content-type') || '';
            if (ct.includes('application/json')) {
                const json = await res.json();
                if (!json.success) {
                    const msg = json.message || 'Upload failed';
                    Swal.fire({ icon: 'error', title: 'Error', text: msg });
                    if (submitBtn) { submitBtn.disabled = false; submitBtn.innerHTML = 'Upload'; }
                    return;
                }
                const filesResp = Array.isArray(json.files) ? json.files : [];
                const tbody = document.querySelector('#filesTbody');
                if (tbody) {
                    const noRow = tbody.querySelector('tr td[colspan="5"]');
                    if (noRow) tbody.innerHTML = '';
                    filesResp.forEach(f => {
                        const tr = document.createElement('tr');
                        tr.innerHTML = `
                            <td><a href="${f.path}" class="activity-document">${f.name}</a></td>
                            <td>${new Date(f.updatedAt).toLocaleDateString('en-GB')}</td>
                            <td>${f.extension}</td>
                            <td>${f.size ? (Number(f.size / (1024 * 1024)).toFixed(2) + ' MB') : '-'}</td>
                            <td class="text-end">
                                <div class="dropdown">
                                    <button class="btn btn-link text-muted" type="button" data-bs-toggle="dropdown" aria-expanded="false">
                                        <i class="bx bx-dots-vertical-rounded"></i>
                                    </button>
                                    <ul class="dropdown-menu dropdown-menu-end">
                                        <li><a class="dropdown-item" href="#" data-action="file-rename" data-id="${f.id}" data-name="${f.name}">Rename</a></li>
                                        <li><a class="dropdown-item" href="${f.path}" target="_blank" rel="noopener noreferrer">View File</a></li>
                                        <li><a class="dropdown-item" href="${f.path}" download="${f.name}">Download</a></li>
                                        <li><a class="dropdown-item text-danger" href="#" data-action="file-delete" data-id="${f.id}">Delete</a></li>
                                    </ul>
                                </div>
                            </td>`;
                        tbody.prepend(tr);
                    });
                }
                const modalEl = document.getElementById('uploadFileModal');
                if (modalEl) {
                    const modal = bootstrap.Modal.getInstance(modalEl) || new bootstrap.Modal(modalEl);
                    modal.hide();
                }
                const submitBtn = form.querySelector("button[type='submit']");
                if (submitBtn) submitBtn.disabled = false;
                if (submitBtn) submitBtn.innerHTML = 'Upload';
                if (fileUploadInput) fileUploadInput.value = '';
                const list = document.getElementById('filePreviewList');
                if (list) list.innerHTML = '';
                Swal.fire({ icon: 'success', title: 'Success', text: 'Files uploaded' });
                return;
            }
            window.location.reload();
        });

        const fileDropzone = document.getElementById('fileDropzone');
        const fileUploadInput = document.getElementById('fileUploadInput');
        fileDropzone?.addEventListener('click', () => fileUploadInput?.click());
        fileDropzone?.addEventListener('dragover', e => { e.preventDefault(); fileDropzone.style.background = '#eee'; });
        fileDropzone?.addEventListener('dragleave', () => { fileDropzone.style.background = '#fafafa'; });
        fileDropzone?.addEventListener('drop', e => { e.preventDefault(); if (fileUploadInput) { fileUploadInput.files = e.dataTransfer.files; renderSelectionList(fileUploadInput, 'filePreviewList', { imagesOnly: false, allowedExt: ALLOWED_DOC_EXT, maxMb: MAX_FILE_MB }); } fileDropzone.style.background = '#fafafa'; });
        fileUploadInput?.addEventListener('change', () => { renderSelectionList(fileUploadInput, 'filePreviewList', { imagesOnly: false, allowedExt: ALLOWED_DOC_EXT, maxMb: MAX_FILE_MB }); });

        document.addEventListener('click', (e) => {
            const btn = e.target.closest('[data-action="remove-selected"]');
            if (!btn) return;
            e.preventDefault();
            const targetId = btn.getAttribute('data-target');
            const idx = parseInt(btn.getAttribute('data-index') || '0', 10);
            const input = document.getElementById(targetId);
            if (!input || !input.files) return;
            const dt = new DataTransfer();
            Array.from(input.files).forEach((f, i) => { if (i !== idx) dt.items.add(f); });
            input.files = dt.files;
            const container = targetId === 'imageUploadInput' ? 'imageUploadList' : 'filePreviewList';
            const opts = targetId === 'imageUploadInput' ? { imagesOnly: true, maxMb: MAX_IMAGE_MB } : { imagesOnly: false, allowedExt: ALLOWED_DOC_EXT, maxMb: MAX_FILE_MB };
            renderSelectionList(input, container, opts);
        });
    }

    bindAddActivityButton() {
        const btnAdd = document.getElementById("btnAddActivity");
        if (!btnAdd) return;

        this.btnAddActivityInitialDisabled = btnAdd.disabled;
        btnAdd.addEventListener("click", () => this.createActivity());
    }

    bindAddInstallation() {
        const btn = document.getElementById('btnAddInstallation');
        const modalEl = document.getElementById('installationModal');
        if (!btn || !modalEl) return;
        const bsModal = new bootstrap.Modal(modalEl);
        btn.addEventListener('click', () => {
            const input = document.getElementById('installNameInput');
            if (input) input.value = '';
            bsModal.show();
        });

        const saveBtn = document.getElementById('installSaveBtn');
        saveBtn?.addEventListener('click', async () => {
            const offcanvasEl = document.getElementById('rightbar-offcanvas');
            const activityIdStr = offcanvasEl?.getAttribute('data-activity-id');
            const activityId = activityIdStr ? parseInt(activityIdStr, 10) : NaN;
            if (!activityId || Number.isNaN(activityId)) return;
            const nameInput = document.getElementById('installNameInput');
            const name = nameInput && nameInput.value ? nameInput.value.trim() : '';
            if (!name) { Swal?.fire?.({ icon: 'error', title: 'Error', text: 'Name is required.' }); return; }
            const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value;
            try {
                const fd = new FormData();
                fd.append('name', name);
                const res = await fetch(`?handler=AddInstallation&id=${EQUIPMENT_ID}&activityId=${activityId}`, { method: 'POST', credentials: 'same-origin', headers: token ? { 'RequestVerificationToken': token } : {}, body: fd });
                const json = await res.json();
                if (!json.success) { Swal?.fire?.({ icon: 'error', title: 'Error', text: json.message || 'Failed to add installation.' }); return; }
                bsModal.hide();
                const listEl = document.getElementById('offcanvas-installations');
                if (listEl) {
                    const ins = json.installation;
                    const block = document.createElement('div');
                    block.className = 'd-flex justify-content-between align-items-center mb-2 draggable-item';
                    block.setAttribute('data-install-id', String(ins.id));
                    block.innerHTML = `
                        <div class="d-flex align-items-center">
                            <svg class="handle cursor-pointer" xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 16 16">
                                <path fill="currentColor" fill-rule="evenodd"
                                    d="M5.5 4.75a.75.75 0 1 1 1.5 0 0.75.75 0 0 1-1.5 0
                                        m3.5 0a.75.75 0 1 1 1.5 0 0.75.75 0 0 1-1.5 0
                                        M5.5 7.995a.75.75 0 1 1 1.5 0 0.75.75 0 0 1-1.5 0
                                        m3.5 0a.75.75 0 1 1 1.5 0 0.75.75 0 0 1-1.5 0
                                        M5.5 11.25a.75.75 0 1 1 1.5 0 0.75.75 0 0 1-1.5 0
                                        m3.5 0a.75.75 0 1 1 1.5 0 0.75.75 0 0 1-1.5 0"/>
                            </svg>
                            <div class="form-check form-todo ps-4">
                                <input type="checkbox" class="form-check-input rounded-circle mt-0 fs-18" 
                                    data-install-status="${ins.status ? 'true' : ''}" ${ins.status ? 'checked' : ''}>
                                <label class="form-check-label">${ins.name}</label>
                            </div>
                        </div>
                        <div>
                            <i class="bx bx-pencil text-warning fs-4 cursor-pointer" data-action="edit-installation" data-id="${ins.id}"></i>
                            <i class="bx bx-trash text-danger fs-4 cursor-pointer" data-action="delete-installation" data-id="${ins.id}"></i>
                        </div>
                    `;
                    listEl.appendChild(block);
                    listEl.dispatchEvent(new Event('change', { bubbles: true }));
                }

                const logEl = document.getElementById('section-log');
                if (logEl && json.log) {
                    if (logEl.innerText.includes('-- NO LOGS FOUND --')) logEl.innerHTML = '';
                    const div = document.createElement('div');
                    div.className = 'mb-3 small';
                    div.innerHTML = `${json.log.note}<br><small class="text-secondary">${json.log.date}</small>`;
                    logEl.prepend(div);
                }
            } catch (err) {
                Swal?.fire?.({ icon: 'error', title: 'Error', text: 'Unexpected error.' });
            }
        });
    }

    bindDeleteInstallation() {
        document.addEventListener('click', async (e) => {
            const btn = e.target.closest('[data-action="delete-installation"]');
            if (!btn) return;
            e.preventDefault();
            const installId = parseInt(btn.getAttribute('data-id') || '0', 10);
            if (!installId) return;
            const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value;
            try {
                const fd = new FormData();
                fd.append('installationId', String(installId));
                const res = await fetch(`?handler=DeleteInstallation&id=${EQUIPMENT_ID}&installationId=${installId}`, { method: 'POST', credentials: 'same-origin', headers: token ? { 'RequestVerificationToken': token } : {} });
                const json = await res.json();
                if (!json.success) { Swal?.fire?.({ icon: 'error', title: 'Error', text: json.message || 'Failed to delete.' }); return; }
                const block = btn.closest('[data-install-id]');
                block?.remove();

                const listEl = document.getElementById('offcanvas-installations');
                if (listEl) listEl.dispatchEvent(new Event('change', { bubbles: true }));

                const logEl = document.getElementById('section-log');
                if (logEl && json.log) {
                    if (logEl.innerText.includes('-- NO LOGS FOUND --')) logEl.innerHTML = '';
                    const div = document.createElement('div');
                    div.className = 'mb-3 small';
                    div.innerHTML = `${json.log.note}<br><small class="text-secondary">${json.log.date}</small>`;
                    logEl.prepend(div);
                }
            } catch (err) {
                Swal?.fire?.({ icon: 'error', title: 'Error', text: 'Unexpected error.' });
            }
        });
    }

    bindEditInstallation() {
        const modalEl = document.getElementById('installationEditModal');
        if (!modalEl) return;
        const bsModal = new bootstrap.Modal(modalEl);
        document.addEventListener('click', (e) => {
            const btn = e.target.closest('[data-action="edit-installation"]');
            if (!btn) return;
            e.preventDefault();
            const block = btn.closest('[data-install-id]');
            const installId = parseInt(btn.getAttribute('data-id') || '0', 10);
            if (!block || !installId) return;
            const label = block.querySelector('.form-check-label');
            const input = document.getElementById('installEditNameInput');
            if (input && label) input.value = label.textContent || '';
            modalEl.setAttribute('data-install-id', String(installId));
            bsModal.show();
        });

        const saveBtn = document.getElementById('installEditSaveBtn');
        saveBtn?.addEventListener('click', async () => {
            const installIdStr = modalEl.getAttribute('data-install-id');
            const installId = installIdStr ? parseInt(installIdStr, 10) : NaN;
            const nameInput = document.getElementById('installEditNameInput');
            const name = nameInput && nameInput.value ? nameInput.value.trim() : '';
            if (!installId || Number.isNaN(installId) || !name) { Swal?.fire?.({ icon: 'error', title: 'Error', text: 'Name is required.' }); return; }
            const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value;
            try {
                const fd = new FormData();
                fd.append('name', name);
                const res = await fetch(`?handler=UpdateInstallation&id=${EQUIPMENT_ID}&installationId=${installId}`, { method: 'POST', credentials: 'same-origin', headers: token ? { 'RequestVerificationToken': token } : {}, body: fd });
                const json = await res.json();
                if (!json.success) { Swal?.fire?.({ icon: 'error', title: 'Error', text: json.message || 'Failed to update installation.' }); return; }
                const block = document.querySelector(`[data-install-id="${installId}"]`);
                const label = block?.querySelector('.form-check-label');
                if (label) label.textContent = name;
                bsModal.hide();

                const logEl = document.getElementById('section-log');
                if (logEl && json.log) {
                    if (logEl.innerText.includes('-- NO LOGS FOUND --')) logEl.innerHTML = '';
                    const div = document.createElement('div');
                    div.className = 'mb-3 small';
                    div.innerHTML = `${json.log.note}<br><small class="text-secondary">${json.log.date}</small>`;
                    logEl.prepend(div);
                }
            } catch (err) {
                Swal?.fire?.({ icon: 'error', title: 'Error', text: 'Unexpected error.' });
            }
        });
    }

    bindPostMapping() {
        const addBtn = document.getElementById('btnAddInstallation');
        const saveBtn = document.getElementById('btn-save-mapping');
        const listEl = document.getElementById('offcanvas-installations');
        const nyCheck = document.getElementById('mapping-ny-check');
        const remark = document.getElementById('remark-input');
        const offcanvasEl = document.getElementById('rightbar-offcanvas');

        if (!saveBtn || !listEl || !nyCheck) return;

        const cleanSaveBtn = saveBtn.cloneNode(true);
        saveBtn.parentNode.replaceChild(cleanSaveBtn, saveBtn);

        const saveButton = document.getElementById('btn-save-mapping');
        saveButton.disabled = true;

        function enableSave() {
            // Mapping is always considered checked (StatusMapping=1)
            const shouldEnable = true;
            saveButton.disabled = !shouldEnable;
        }

        listEl.addEventListener('change', enableSave);
        nyCheck.addEventListener('change', enableSave);
        if (remark) remark.addEventListener('input', enableSave);

        saveButton.addEventListener('click', async () => {
            const activityId = offcanvasEl?.dataset.activityId;
            if (!activityId) return;

            const originalText = saveButton.textContent;
            saveButton.textContent = 'Saving...';
            saveButton.disabled = true;

            const items = Array.from(listEl.querySelectorAll('input[type="checkbox"]'))
                .map(cb => {
                    const container = cb.closest('[data-install-id]');
                    const installId = container ? parseInt(container.getAttribute('data-install-id') || '0', 10) : 0;
                    return { InstallationId: installId, Checked: cb.checked };
                })
                .filter(x => x.InstallationId > 0);

            const payload = {
                ActivityId: parseInt(activityId),
                MappingStatus: true,
                NyCheck: nyCheck.checked,
                Remark: remark?.value || '',
                Items: items
            };

            const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value;

            try {
                const res = await fetch('?handler=SaveMapping', {
                    method: 'POST',
                    headers: {
                        'Content-Type': 'application/json',
                        'RequestVerificationToken': token
                    },
                    credentials: 'same-origin',
                    body: JSON.stringify(payload)
                });

                const json = await res.json();

                if (json?.success) {
                    this.showToast(`The project progress will be updated to ${json.progress}% once this activity is approved by the SPV and SH.`, 'success', 'top-right');

                    const progressEl = document.querySelector('#mapping-progress');
                    if (progressEl) progressEl.style.width = `${json.progress}%`;

                    const nyIcon = document.getElementById('ny-check-icon');
                    if (nyIcon && typeof json.statusNyCheck !== 'undefined') {
                        if (json.statusNyCheck === 0) {
                            nyIcon.className = 'bx bx-loader fs-5 spin';
                        } else if (json.statusNyCheck === 1) {
                            nyIcon.className = 'bx bx-check text-success fs-5';
                        } else {
                            nyIcon.className = 'bx bx-x-circle fs-5 text-danger';
                        }
                    }

                    const readyIcon = document.getElementById('ready-icon');
                    if (readyIcon && typeof json.statusReady !== 'undefined') {
                        if (json.statusReady === 0) {
                            readyIcon.className = 'bx bx-loader fs-5 spin';
                        } else if (json.statusReady === 1) {
                            readyIcon.className = 'bx bx-check text-success fs-5';
                        } else {
                            readyIcon.className = 'bx bx-x-circle fs-5 text-danger';
                        }
                        const readyDateEl = document.getElementById('ready-date');
                        if (readyDateEl) {
                            if (json.statusReady === 1) {
                                readyDateEl.classList.remove('d-none');
                                if (typeof json.latestInstallationUpdatedAt !== 'undefined') {
                                    readyDateEl.innerText = json.latestInstallationUpdatedAt;
                                }
                            } else {
                                readyDateEl.classList.add('d-none');
                            }
                        }
                    }

                    const mappingIcon = document.getElementById('mapping-icon');
                    if (mappingIcon && typeof json.statusMapping !== 'undefined') {
                        if (json.statusMapping === 0) {
                            mappingIcon.className = 'bx bx-loader fs-5 spin';
                        } else if (json.statusMapping === 1) {
                            mappingIcon.className = 'bx bx-check text-success fs-5';
                        } else {
                            mappingIcon.className = 'bx bx-x-circle fs-5 text-danger';
                        }
                        const mappingDateEl = document.getElementById('mapping-date');
                        if (mappingDateEl) {
                            if (json.statusMapping === 1) {
                                mappingDateEl.classList.remove('d-none');
                                if (typeof json.latestMappingStatusUpdatedAt !== 'undefined') {
                                    mappingDateEl.innerText = json.latestMappingStatusUpdatedAt;
                                }
                            } else {
                                mappingDateEl.classList.add('d-none');
                            }
                        }
                    }

                    if (typeof json.statusActivity !== 'undefined' && typeof json.activityId !== 'undefined') {
                        const row = document.querySelector(`#activity-body tr[data-activity-id="${json.activityId}"]`);
                        if (row && row.children && row.children.length >= 3) {
                            const statusCell = row.children[2];
                            if (json.statusActivity === 1) {
                                statusCell.innerHTML = '<span class="badge rounded-pill bg-secondary badge-status">Waiting For Approval</span>';
                            }
                        }

                        if (addBtn) {
                            addBtn.disabled = json.statusActivity !== 0 || json.statusActivity !== 2;
                        }
                    }

                    const approvalDatesContainer = document.getElementById('approval-dates-container');
                    if (approvalDatesContainer) {
                        const statusMapping = (typeof json.realStatusMapping !== 'undefined') ? json.realStatusMapping : json.statusMapping;
                        if (statusMapping === 1) {
                            approvalDatesContainer.style.display = 'block';
                        } else {
                            approvalDatesContainer.style.display = 'none';
                        }
                    }

                    const finalizationContainer = document.getElementById('finalization-date-container');
                    if (finalizationContainer) {
                        if (Number(json.progress) === 100) {
                            finalizationContainer.style.display = 'block';
                        } else {
                            finalizationContainer.style.display = 'none';
                        }
                    }

                    const statusEl = document.getElementById('offcanvas-status');
                    if (statusEl && json.statusText) {
                        statusEl.textContent = json.statusText;
                        statusEl.className = 'ms-2 fw-bold'; // Reset base classes
                        if (json.statusText === "Approved" || json.statusText === "Approved By Manager") {
                            statusEl.classList.add("text-success");
                        } else if (json.statusText === "Rejected") {
                            statusEl.classList.add("text-danger");
                        } else if (json.statusText !== "-") {
                            statusEl.classList.add("text-secondary");
                        }
                    }

                    const spvDateEl = document.getElementById('offcanvas-date-spv');
                    if (spvDateEl && typeof json.spvApprovedDate !== 'undefined') spvDateEl.textContent = json.spvApprovedDate;

                    const shDateEl = document.getElementById('offcanvas-date-sh');
                    if (shDateEl && typeof json.shApprovedDate !== 'undefined') shDateEl.textContent = json.shApprovedDate;

                    const managerDateEl = document.getElementById('offcanvas-date-manager');
                    if (managerDateEl && typeof json.managerApprovedDate !== 'undefined') managerDateEl.textContent = json.managerApprovedDate;

                    const logEl = document.getElementById('section-log');
                    if (logEl && json.log) {
                        if (logEl.innerText.includes('-- NO LOGS FOUND --')) logEl.innerHTML = '';
                        const div = document.createElement('div');
                        div.className = 'mb-3 small';
                        div.innerHTML = `${json.log.note}<br><small class="text-secondary">${json.log.date}</small>`;
                        logEl.prepend(div);
                    }

                    const remarkView = document.getElementById('remark-text');
                    if (remarkView) {
                        if (typeof json.latestRemark !== 'undefined' && json.latestRemark && json.latestRemark.trim() !== '') {
                            remarkView.innerText = json.latestRemark.trim();
                        } else {
                            remarkView.innerText = '-';
                        }
                    }

                    saveButton.textContent = originalText;
                    saveButton.disabled = true;
                    this.lockMappingUI();
                    if (typeof this.refreshIssuesGrid === 'function') {
                        this.refreshIssuesGrid();
                    }
                    const readyDateEl = document.getElementById('ready-date');
                    if (readyDateEl && typeof json.latestInstallationUpdatedAt !== 'undefined') {
                        readyDateEl.innerText = json.latestInstallationUpdatedAt;
                    }

                    new ActionCounter().update();
                } else {
                    this.showToast(json?.message || 'Failed to save mapping!', 'danger', 'top-right');
                    saveButton.textContent = originalText;
                    saveButton.disabled = false;
                }
            } catch (err) {
                console.error(err);
                this.showToast('Error while saving mapping!', 'danger', 'top-right');
                saveButton.textContent = originalText;
                saveButton.disabled = false;
            }
        });
    }

    async createActivity() {
        const btn = document.getElementById('btnAddActivity');
        const tbody = document.getElementById('activity-body');
        const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value;
        if (!btn || !tbody) return;
        if (btn.disabled) return;

        const original = btn.innerHTML;
        btn.disabled = true;
        btn.innerHTML = '<span class="spinner-border spinner-border-sm me-1"></span> Adding...';

        try {

            const rows = Array.from(tbody.querySelectorAll("tr"));

            if (rows.length > 0) {
                const lastOne = rows.slice(0, 1);
                const submitActivities = lastOne
                    .map(r => {
                        const name = r.children[0]?.innerText?.trim() || '-';
                        const date = r.children[1]?.innerText?.trim() || '-';
                        const badge = r.querySelector(".badge-status")?.innerText?.trim() || '';
                        return { name, date, status: badge };
                    })
                    .filter(a => a.status.includes("-"));

                const lastFive = rows.slice(0, 5);
                const waitingActivities = lastFive
                    .map(r => {
                        const name = r.children[0]?.innerText?.trim() || '-';
                        const date = r.children[1]?.innerText?.trim() || '-';
                        const badge = r.querySelector(".badge-status")?.innerText?.trim() || '';
                        return { name, date, status: badge };
                    })
                    .filter(a => a.status.includes("Waiting For Approval"));

                if (waitingActivities.length === 5) {

                    let itemsHtml = waitingActivities.map((w, idx) => `
                        <div class="swal-approval-item">
                            <div class="swal-approval-index">${idx + 1}</div>

                            <div class="swal-approval-body">
                                <div class="swal-approval-name">${w.name}</div>
                                <div class="swal-approval-date">Created: ${w.date}</div>
                            </div>

                            <div class="swal-approval-status">
                                <span class="swal-approval-badge">${w.status}</span>
                            </div>
                        </div>
                    `).join('');

                    const title = "WARNING"

                    const footerNote = `
                        <div class="swal-approval-footer">
                            <div class="footer-message">
                                <b>${waitingActivities.length}</b> pending approval${waitingActivities.length > 1 ? 's' : ''}.<br/>
                                Please save your current activity before creating a new one.
                            </div>
                        </div>
                    `;

                    Swal.fire({
                        title: `<div class="swal-title-approval">${title}</div>`,
                        html: `
                            <div class="swal-approval-wrapper">
                                ${itemsHtml}
                            </div>
                            ${footerNote}
                        `,
                        width: '580px',
                        padding: '22px',
                        showCloseButton: true,
                        focusConfirm: true,
                        confirmButtonText: 'Ok, I Understand !',
                        buttonsStyling: false,
                        customClass: {
                            htmlContainer: 'swal-popup-font',
                            confirmButton: 'btn btn-warning w-100'
                        }
                    });

                    btn.disabled = false;
                    btn.innerHTML = original;
                    return;
                }

                if (submitActivities.length === 1) {

                    let itemsHtml = submitActivities.map((w, idx) => `
                        <div class="swal-approval-item">
                            <div class="swal-approval-index">${idx + 1}</div>

                            <div class="swal-approval-body">
                                <div class="swal-approval-name">${w.name}</div>
                                <div class="swal-approval-date">Created: ${w.date}</div>
                            </div>

                            <div class="swal-approval-status">
                                <span class="swal-approval-badge">${w.status}</span>
                            </div>
                        </div>
                    `).join('');

                    const title = "WARNING"

                    const footerNote = `
                        <div class="swal-approval-footer">
                            <div class="footer-message">
                                <b>${submitActivities.length}</b> pending approval${submitActivities.length > 1 ? 's' : ''}.<br/>
                                Please save your current activity before creating a new one.
                            </div>
                        </div>
                    `;

                    Swal.fire({
                        title: `<div class="swal-title-approval">${title}</div>`,
                        html: `
                            <div class="swal-approval-wrapper">
                                ${itemsHtml}
                            </div>
                            ${footerNote}
                        `,
                        width: '580px',
                        padding: '22px',
                        showCloseButton: true,
                        focusConfirm: true,
                        confirmButtonText: 'Ok, I Understand !',
                        buttonsStyling: false,
                        customClass: {
                            htmlContainer: 'swal-popup-font',
                            confirmButton: 'btn btn-warning w-100'
                        }
                    });

                    btn.disabled = false;
                    btn.innerHTML = original;
                    return;
                }
            }

            const res = await fetch('?handler=AddActivity', {
                method: 'POST',
                credentials: 'same-origin',
                headers: token ? { 'RequestVerificationToken': token } : {}
            });

            const json = await res.json();

            if (!json.success) {
                this.showToast(json.message || 'Failed to add activity', 'danger', 'bottom-center');
                return;
            }

            const a = json.activity;
            const tr = document.createElement('tr');
            const dateStr = new Date(a.date).toLocaleDateString('en-GB');
            const statusText = (a.statusActivity === 0)
                ? '-'
                : (a.statusActivity === 1
                    ? 'Waiting For Approval'
                    : (a.statusActivity === 2 ? 'Rejected'
                        : (a.statusActivity === 3 ? 'Approved' : 'Approved By Manager')));

            tr.setAttribute('data-activity-id', a.id);
            tr.setAttribute('class', 'cursor-pointer');

            const badgeColor = (statusText === "Approved" || statusText === "Approved By Manager")
                ? "bg-success"
                : statusText === "Rejected"
                    ? "bg-danger"
                    : "bg-secondary";

            tr.innerHTML = `
                <td>${a.name}</td>
                <td>${dateStr}</td>
                <td>
                    ${statusText !== '-'
                    ? `<span class="badge rounded-pill ${badgeColor} badge-status">${statusText}</span>`
                    : `<span class="badge-status">-</span>`
                }
                </td>
            `;


            if (tbody.innerText.includes('-- NO ACTIVITY FOUND --') || tbody.innerText.includes('LOADING...')) {
                tbody.innerHTML = '';
            }

            tbody.prepend(tr);

            const scheduleBadge = document.getElementById('schedule-badge');
            if (scheduleBadge && typeof json.scheduleText !== 'undefined' && typeof json.scheduleBadgeClass !== 'undefined') {
                if (json.scheduleText && json.scheduleText.trim() !== '') {
                    scheduleBadge.innerText = json.scheduleText;
                    scheduleBadge.className = `badge rounded-pill ${json.scheduleBadgeClass}`;
                } else {
                    scheduleBadge.innerText = '';
                    scheduleBadge.classList.add('d-none');
                }
            }

            const mappingIcon = document.getElementById('mapping-icon');
            if (mappingIcon && typeof json.mappingStatus !== 'undefined') {
                if (json.mappingStatus === 1) {
                    mappingIcon.className = 'bx bx-check text-success fs-5';
                } else if (json.mappingStatus === 0) {
                    mappingIcon.className = 'bx bx-loader fs-5 spin';
                } else {
                    mappingIcon.className = 'bx bx-x-circle fs-5 text-danger';
                }
            }
            const mappingDate = document.getElementById('mapping-date');
            if (mappingDate && typeof json.mappingDate !== 'undefined') {
                mappingDate.innerText = json.mappingDate;
                if (json.mappingStatus === 1) mappingDate.classList.remove('d-none');
                else mappingDate.classList.add('d-none');
            }

            this.showToast('Activity successfully added!', 'success', 'bottom-center');

        } catch (err) {
            this.showToast('Unexpected error', 'danger', 'bottom-center');
        } finally {
            btn.disabled = false;
            btn.innerHTML = original;
        }
    }

    loadActivityTable() {
        const tbody = document.getElementById("activity-body");
        tbody.innerHTML = `
            <tr>
                <td colspan="3" class="text-center py-3 text-muted">
                    LOADING...
                </td>
            </tr>
        `;

        fetch(`?handler=ActivityList&id=${EQUIPMENT_ID}`, { credentials: 'same-origin' })
            .then(res => res.json())
            .then(list => {

                tbody.innerHTML = "";

                if (!list || list.length === 0) {
                    tbody.innerHTML = `
                        <tr>
                            <td colspan="3" class="text-center py-3 text-muted">
                                -- NO ACTIVITY FOUND --
                            </td>
                        </tr>
                    `;
                    return;
                }

                list.forEach(item => {

                    const badgeColor = (item.status === "Approved" || item.status === "Approved By Manager")
                        ? "bg-success"
                        : item.status === "Rejected"
                            ? "bg-danger"
                            : "bg-secondary";

                    const tr = document.createElement("tr");
                    tr.classList.add("cursor-pointer");
                    tr.dataset.activityId = item.id;

                    tr.innerHTML = `
                        <td>${item.activityName}</td>
                        <td>${item.date}</td>
                        <td>
                            ${item.status !== '-'
                            ? `<span class="badge rounded-pill ${badgeColor} badge-status">${item.status}</span>`
                            : `<span class="badge-status">-</span>`
                        }
                        </td>
                    `;

                    tbody.appendChild(tr);
                });
            })
            .catch(() => {
                tbody.innerHTML = `
                    <tr>
                        <td colspan="3" class="text-center py-3 text-danger">
                            -- NO ACTIVITY FOUND --
                        </td>
                    </tr>
                `;
            });
    }

    /** GENERAL INFORMATION SECTION */
    initPageMappingInfo() {
        const gi = document.getElementById('gi-view');
        if (!gi) return;

        gi.addEventListener('click', () => {
            document.querySelector('.mapping-wrapper')?.classList.add('shrink');

            const canvas = new bootstrap.Offcanvas('#gi-canvas');
            canvas.show();

            this.awaitingGIOpen();
            this.fetchGI();
        });

        function toggleBtnLoading(btn, isLoading) {
            if (isLoading) {
                btn.dataset.originalHtml = btn.innerHTML;
                btn.innerHTML = `<span class="spinner-border spinner-border-sm"></span>`;
                btn.disabled = true;
            } else {
                btn.innerHTML = btn.dataset.originalHtml;
                btn.disabled = false;
            }
        }

        document.addEventListener('click', async (e) => {
            if (e.target.closest('#btn-edit-info')) {
                const modal = new bootstrap.Modal('#modal-information');
                modal.show();

                this.renderBasicSkeleton(8);

                this.fetchBasicItem();
                await this.renderBasicItem();
            }

            if (e.target.closest('.btn-remove-info')) {
                const btn = e.target.closest('.btn-remove-info');
                const row = btn.closest('.info-row');
                const id = Number(btn?.dataset.id ?? 0);

                toggleBtnLoading(btn, true);

                if (id === 0) {
                    row.remove();
                    this.showToast('Additional info deleted successfully !', 'success', 'bottom-center');
                    return;
                }

                const success = await this.dropAdditionalInfo(id);

                if (success) {
                    row.remove();
                } else {
                    toggleBtnLoading(btn, false);
                }
            }
        });
    }

    async awaitingGIOpen() {
        const giContent = document.getElementById('gi-content');
        if (!giContent) return;

        const skeletonList = Array.from({ length: 8 }).map(() => `
            <div class="mb-2">
                <span class="skeleton w-75 d-block" style="height: 15px;"></span>
                <span class="skeleton w-100 d-block" style="height: 10px;margin-top: 5px;"></span>
            </div>
        `).join('');

        const appendSkeleton = `
            <div class="mb-3">
                <span class="skeleton w-100 d-block" style="height: 38px;"></span>
            </div>
        `;

        giContent.innerHTML = skeletonList + appendSkeleton;
    }

    async fetchGI() {
        try {
            const res = await fetch(`?handler=BasicInformation&id=${EQUIPMENT_ID}`, { credentials: 'same-origin' })
            const result = await res.json();

            if (!result.ok) throw Error("Failed response");
            this.allowOperation = result.allowOperation;
            this.renderGI(result.data);

        } catch (err) {
            this.showToast("Failed to retrieved basic information !", "danger", "bottom-right");
        }
    }

    renderGI(data) {
        const giContent = document.getElementById('gi-content');
        if (!giContent) return;
        const contentHtml = data.map(item => `
            <div class="bi-row d-flex mb-2">
                <div class="bi-label flex-shrink-0 fw-bold" style="width: 160px;">
                    ${item.label}
                </div>

                <div class="bi-separator flex-shrink-0 mx-2">:</div>

                <div class="bi-value text-muted flex-grow-1">
                    ${item.value ?? '-'}
                </div>
            </div>
        `).join('');

        giContent.innerHTML = contentHtml;

        if (!this.allowOperation) {
            $("#btn-edit-info").prop("disabled", true).hide();
        }
    }
    /** END OF GENERAL INFORMATION */

    /** INIT FORM BASIC INFORMATION */
    async fetchBasicItem() {
        try {
            const res = await fetch(`?handler=BasicInformationItem&Id=${EQUIPMENT_ID}`, { credentials: 'same-origin' })
            const result = await res.json();

            if (!result.ok) throw Error("Failed response");

            this.allowOperation = result.allowOperation;
            this.renderBasicItem(result.data);

        } catch (err) {
            this.showToast("Failed to retrieved basic information !", "danger", "bottom-right");
        }
    }

    async renderBasicSkeleton(rows = 8) {
        const container = document.getElementById('basic-item-container');
        if (!container) return;

        let html = `<div class="placeholder-glow">`;

        for (let i = 0; i < rows; i++) {
            html += `
                <div class="row mb-2">
                    <div class="col">
                        <span class="placeholder col-6 "></span>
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
            <div class="form-group row mb-2">
                <div class="col">
                    <span class="placeholder col-12 placeholder-btn"></span>
                </div>
            </div>
        `;

        html += `
            <div class="form-group row">
                <div class="d-flex justify-content-end gap-2">
                    <span class="placeholder col-2 placeholder-btn"></span>
                    <span class="placeholder col-2 placeholder-btn"></span>
                </div>
            </div>
        `;

        html += `</div>`;

        container.innerHTML = html;
    }

    async renderBasicItem(data) {
        const self = new Equipment();
        const container = document.getElementById('basic-item-container');
        if (!container || !data) return;

        let titles = data?.titles ?? [];
        let extras = data?.extras ?? [];
        const nonDefaultTitles = titles.filter(t => !t.isDefault);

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
                const response = await fetch(`?handler=UpsertBasicInformation&id=${EQUIPMENT_ID}`, {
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
                    self.awaitingGIOpen();
                    self.fetchGI();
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
        if (!id || Number(id) === 0) return;

        try {
            const res = await fetch(`?handler=DeleteAdditionalInfo`, {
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
                this.awaitingGIOpen();
                this.fetchGI();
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
    /** END OF INIT FORM BASIC INFORMATION */

    showToast(message, type = "success", position = "top-right") {

        const [gravityRaw, alignRaw] = position.split("-");
        const gravity = gravityRaw === "bottom" ? "bottom" : "top";

        let align = "right";
        if (alignRaw === "left") align = "left";
        else if (alignRaw === "center") align = "center";

        Toastify({
            text: message,
            gravity: gravity,
            position: align,
            className: "bg-" + (type === "error" ? "danger" : type),
            duration: 2000,
            close: true,
            stopOnFocus: true
        }).showToast();
    }

    bindManagerFinalization() {
        document.body.addEventListener('click', async (e) => {
            if (e.target && e.target.id === 'btn-manager-save') {
                const btnSave = e.target;
                const offcanvasEl = document.getElementById('rightbar-offcanvas');
                const activityId = offcanvasEl ? offcanvasEl.getAttribute('data-activity-id') : null;

                if (!activityId) {
                    this.showToast("Activity ID not found!", "error", "top-center");
                    return;
                }

                const approveRadio = document.getElementById('mgr-approve');
                const decision = approveRadio.checked ? 'approve' : 'reject';

                const remarkInput = document.getElementById('remark-input');
                const reason = remarkInput ? remarkInput.value : '';

                if (decision === 'reject' && !reason.trim()) {
                    this.showToast("Please provide a reason in the Remark field for rejection.", "warning", "top-center");
                    return;
                }

                const originalText = btnSave.innerHTML;

                // Disable all elements in manager section
                const managerSection = document.getElementById('manager-section');
                if (managerSection) {
                    const elements = managerSection.querySelectorAll('input, button, select, textarea');
                    elements.forEach(el => el.disabled = true);
                }

                btnSave.innerHTML = '<span class="spinner-border spinner-border-sm" role="status" aria-hidden="true"></span> Saving...';

                try {
                    const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value;
                    const response = await fetch('?handler=ManagerFinalization', {
                        method: 'POST',
                        headers: {
                            'Content-Type': 'application/json',
                            'RequestVerificationToken': token
                        },
                        body: JSON.stringify({
                            activityId: parseInt(activityId),
                            decision: decision,
                            reason: reason
                        })
                    });

                    const json = await response.json();

                    if (json.success) {
                        this.showToast("Activity finalized successfully!", "success", "top-center");

                        // Update Logs
                        const logEl = document.getElementById('section-log');
                        if (logEl && json.log) {
                            if (logEl.innerText.includes('-- NO LOGS FOUND --')) logEl.innerHTML = '';
                            const div = document.createElement('div');
                            div.className = 'mb-3 small';
                            div.innerHTML = `${json.log.note}<br><small class="text-secondary">${json.log.date}</small>`;
                            logEl.prepend(div);
                        }

                        // Update Status UI
                        const statusEl = document.getElementById('offcanvas-status');
                        if (statusEl) {
                            statusEl.textContent = decision === 'approve' ? "Approved By Manager" : "Rejected";
                            statusEl.className = 'fw-bold ' + (decision === 'approve' ? 'text-success' : 'text-danger');
                        }

                        // Update Finalization Date if approved
                        if (json.log) {
                            const mgrDateEl = document.getElementById('offcanvas-date-manager');
                            if (mgrDateEl) mgrDateEl.textContent = json.log.date;
                        }

                        // Refresh table
                        this.loadActivityTable();

                    } else {
                        this.showToast(json.message || "Failed to finalize activity.", "error", "top-center");
                    }
                } catch (error) {
                    this.showToast("An error occurred.", "error", "top-center");
                    console.error(error);
                } finally {
                    if (managerSection) {
                        const elements = managerSection.querySelectorAll('input, button, select, textarea');
                        elements.forEach(el => el.disabled = false);
                    }
                    btnSave.innerHTML = originalText;
                }
            }
        });
    }
}

document.addEventListener('DOMContentLoaded', function (e) {
    new Equipment().init();
});
