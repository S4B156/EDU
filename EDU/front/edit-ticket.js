(() => {
  const STATUS_MAP = {
    0: 0,
    1: 1,
    2: 2,
    3: 3,
    4: 4,
    5: 5,
    new: 0,
    planned: 1,
    inprogress: 2,
    inreview: 3,
    closed: 4,
    rejected: 5,
  };

  const STATUS_LABELS = {
    0: 'Новый',
    1: 'Запланирован',
    2: 'В работе',
    3: 'На проверке',
    4: 'Закрыт',
    5: 'Отклонён',
  };

  const PRIORITY_MAP = { 0: 0, 1: 1, 2: 2, high: 0, medium: 1, low: 2 };
  const PRIORITY_LABELS = { 0: 'Высокий', 1: 'Средний', 2: 'Низкий' };

  const SEVERITY_MAP = {
    0: 0,
    1: 1,
    2: 2,
    3: 3,
    4: 4,
    blocker: 0,
    critical: 1,
    major: 2,
    minor: 3,
    trivial: 4,
  };
  const SEVERITY_LABELS = {
    0: 'Блокер',
    1: 'Критическая',
    2: 'Значительная',
    3: 'Незначительная',
    4: 'Тривиальная',
  };

  const ROLE_MAP = { 0: 'tester', 1: 'developer', 2: 'manager', tester: 'tester', developer: 'developer', manager: 'manager' };

  const FIELD_LABELS = {
    Title: 'Название',
    Description: 'Описание',
    StepsToReproduce: 'Шаги воспроизведения',
    ExpectedResult: 'Ожидаемый результат',
    ActualResult: 'Фактический результат',
    Environment: 'Окружение',
    Severity: 'Серьёзность',
    Priority: 'Приоритет',
    Status: 'Статус',
    Deadline: 'Дедлайн',
    Justification: 'Обоснование',
    AssigneeId: 'Ответственный',
    FoundInReleaseId: 'Релиз обнаружения',
    TargetReleaseId: 'Целевой релиз',
    FixedInReleaseId: 'Релиз исправления',
  };

  const state = {
    bugId: '',
    bug: null,
    project: null,
    membersById: new Map(),
    releasesById: new Map(),
    attachments: [],
    history: [],
    myRoles: new Set(),
  };

  const els = {
    alert: () => document.getElementById('ticketAlert'),
    breadcrumbNumber: () => document.getElementById('breadcrumbNumber'),
    headerTitle: () => document.getElementById('headerTitle'),
    metaLine: () => document.getElementById('metaLine'),

    btnReject: () => document.getElementById('btnReject'),
    btnReopen: () => document.getElementById('btnReopen'),
    testerReviewActions: () => document.getElementById('testerReviewActions'),
    btnRework: () => document.getElementById('btnRework'),
    btnClose: () => document.getElementById('btnClose'),

    form: () => document.getElementById('editTicketForm'),
    title: () => document.getElementById('title'),
    description: () => document.getElementById('description'),
    steps: () => document.getElementById('steps'),
    expected: () => document.getElementById('expected'),
    actual: () => document.getElementById('actual'),

    dropzone: () => document.getElementById('dropzone'),
    editAttachments: () => document.getElementById('editAttachments'),
    attachmentsList: () => document.getElementById('attachmentsList'),

    justification: () => document.getElementById('justification'),
    deadline: () => document.getElementById('deadline'),
    targetRelease: () => document.getElementById('targetRelease'),
    managerPlanActions: () => document.getElementById('managerPlanActions'),
    btnPlanBug: () => document.getElementById('btnPlanBug'),

    commitUrl: () => document.getElementById('commitUrl'),
    mrUrl: () => document.getElementById('mrUrl'),
    fixedInRelease: () => document.getElementById('fixedInRelease'),
    fixComment: () => document.getElementById('fixComment'),
    btnTakeBug: () => document.getElementById('btnTakeBug'),
    btnSubmitFix: () => document.getElementById('btnSubmitFix'),

    projectNameDisplay: () => document.getElementById('projectNameDisplay'),
    statusGrid: () => document.getElementById('statusGrid'),
    priority: () => document.getElementById('priority'),
    severity: () => document.getElementById('severity'),
    environment: () => document.getElementById('environment'),
    foundInRelease: () => document.getElementById('foundInRelease'),
    assigneeDisplay: () => document.getElementById('assigneeDisplay'),
    btnSaveTester: () => document.getElementById('btnSaveTester'),

    commentInput: () => document.getElementById('commentInput'),
    btnSendComment: () => document.getElementById('btnSendComment'),
    activityList: () => document.getElementById('activityList'),
  };

  function normEnum(val, map, fallback = 0) {
    if (typeof val === 'number' && val in map) return map[val];
    const key = String(val ?? '').toLowerCase();
    return key in map ? map[key] : fallback;
  }

  function escapeHtml(value) {
    return String(value ?? '')
      .replace(/&/g, '&amp;')
      .replace(/</g, '&lt;')
      .replace(/>/g, '&gt;')
      .replace(/"/g, '&quot;')
      .replace(/'/g, '&#039;');
  }

  function formatDateTime(iso) {
    if (!iso) return '—';
    const date = new Date(iso);
    if (Number.isNaN(date.getTime())) return escapeHtml(iso);
    return date.toLocaleString('ru-RU', {
      day: 'numeric',
      month: 'long',
      hour: '2-digit',
      minute: '2-digit',
    });
  }

  function getInitials(name) {
    const parts = (name || '').trim().split(/\s+/).filter(Boolean);
    if (parts.length >= 2) return (parts[0][0] + parts[1][0]).toUpperCase();
    return (parts[0] || '?').slice(0, 2).toUpperCase();
  }

  function getUserName(userId) {
    if (!userId) return 'Не назначен';
    const member = state.membersById.get(String(userId).toLowerCase());
    if (member?.name) return member.name;
    if (window.currentUser && String(window.currentUser.id).toLowerCase() === String(userId).toLowerCase()) {
      return window.currentUser.name || 'Вы';
    }
    return `Пользователь ${String(userId).slice(0, 8)}`;
  }

  function getReleaseName(releaseId) {
    if (!releaseId) return '—';
    const rel = state.releasesById.get(String(releaseId).toLowerCase());
    return rel?.version || String(releaseId).slice(0, 8);
  }

  function showAlert(message, type = 'error') {
    const box = els.alert();
    if (!box) return;
    if (!message) {
      box.style.display = 'none';
      box.textContent = '';
      return;
    }
    const isSuccess = type === 'success';
    box.style.display = 'block';
    box.style.background = isSuccess ? '#ecfdf5' : '#fef2f2';
    box.style.color = isSuccess ? '#065f46' : '#b91c1c';
    box.style.borderColor = isSuccess ? '#a7f3d0' : '#fecaca';
    box.textContent = message;
    box.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
  }

  function populateReleaseSelect(selectEl, selectedId, allowEmpty = false, emptyLabel = 'Выберите релиз') {
    if (!selectEl) return;
    const releases = state.project?.releases ?? [];
    const options = [];
    if (allowEmpty) {
      options.push(`<option value="">${escapeHtml(emptyLabel)}</option>`);
    }
    releases.forEach((r) => {
      const selected = String(r.id).toLowerCase() === String(selectedId ?? '').toLowerCase() ? 'selected' : '';
      options.push(`<option value="${escapeHtml(r.id)}" ${selected}>${escapeHtml(r.version)}</option>`);
    });
    selectEl.innerHTML = options.join('');
  }

  function applyRolePermissions() {
    const bug = state.bug;
    if (!bug) return;

    const status = normEnum(bug.status, STATUS_MAP, 0);
    const isTerminal = status === 4 || status === 5;
    const isTester = state.myRoles.has('tester');
    const isDeveloper = state.myRoles.has('developer');
    const isManager = state.myRoles.has('manager');


    document.querySelectorAll('[data-edit]').forEach((el) => {
      const allowed = el.dataset.edit.split(/\s+/).filter(Boolean);
      const canEditByRole = allowed.some((r) => state.myRoles.has(r));
      el.disabled = !canEditByRole || isTerminal;
    });

    const btnSaveTester = els.btnSaveTester();
    if (btnSaveTester) {
      btnSaveTester.style.display = isTester && !isTerminal ? '' : 'none';
    }

    const dropzone = els.dropzone();
    if (dropzone) {
      dropzone.style.display = isTester && !isTerminal ? '' : 'none';
    }

    const reviewBox = els.testerReviewActions();
    if (reviewBox) {
      reviewBox.style.display = isTester && status === 3 ? '' : 'none';
    }

    const planActions = els.managerPlanActions();
    if (planActions) {
      planActions.style.display = isManager && !isTerminal && (status === 0 || status === 1) ? 'flex' : 'none';
    }

    const btnReject = els.btnReject();
    if (btnReject) {
      btnReject.style.display = isManager && !isTerminal ? '' : 'none';
    }
    const btnReopen = els.btnReopen();
    if (btnReopen) {
      btnReopen.style.display = isTester && isTerminal ? '' : 'none';
    }

    const btnTake = els.btnTakeBug();
    if (btnTake) {
      btnTake.style.display = isDeveloper && (status === 1 || status === 0) ? '' : 'none';
    }
    const btnSubmitFix = els.btnSubmitFix();
    if (btnSubmitFix) {
      btnSubmitFix.style.display = isDeveloper && status === 2 ? '' : 'none';
    }
  }

  function renderAttachments() {
    const listEl = els.attachmentsList();
    if (!listEl) return;

    if (state.attachments.length === 0) {
      listEl.innerHTML = '<div style="font-size: 13px; color: var(--muted, #6b7280); margin-top: 8px;">Вложений пока нет</div>';
      return;
    }

    const canDelete = state.myRoles.has('tester');
    listEl.innerHTML = state.attachments
      .map((att) => {
        const kb = Math.max(1, Math.round((att.size ?? 0) / 1024));
        const delBtn = canDelete
          ? `<button type="button" class="link-danger" data-delete-att="${escapeHtml(att.id)}" style="margin-left: 12px;">✕</button>`
          : '';
        return `
          <div class="file-item" style="display: flex; justify-content: space-between; align-items: center; gap: 12px;">
            <div style="display: flex; align-items: center; gap: 12px; min-width: 0;">
              <img data-preview-att="${escapeHtml(att.id)}" alt="${escapeHtml(att.fileName)}"
                style="width: 72px; height: 72px; object-fit: cover; border-radius: 6px; background: rgba(128,128,128,.15); cursor: zoom-in; flex-shrink: 0;" />
              <button type="button" class="button" data-download-att="${escapeHtml(att.id)}" data-att-name="${escapeHtml(att.fileName)}" style="padding: 4px 10px; font-size: 13px;">
                📎 ${escapeHtml(att.fileName)} · ${kb} КБ
              </button>
            </div>
            ${delBtn}
          </div>
        `;
      })
      .join('');

    loadAttachmentPreviews();
  }

  const attachmentBlobUrls = new Map();

  async function fetchAttachmentBlob(attachmentId) {
    return EduApi.request(
      `/api/bugs/${encodeURIComponent(state.bugId)}/attachments/${encodeURIComponent(attachmentId)}`,
      { responseType: 'blob' }
    );
  }

  async function getAttachmentUrl(attachmentId) {
    if (!attachmentBlobUrls.has(attachmentId)) {
      attachmentBlobUrls.set(attachmentId, fetchAttachmentBlob(attachmentId).then((b) => URL.createObjectURL(b)));
    }
    try {
      return await attachmentBlobUrls.get(attachmentId);
    } catch (err) {
      attachmentBlobUrls.delete(attachmentId);
      throw err;
    }
  }

  function loadAttachmentPreviews() {
    document.querySelectorAll('img[data-preview-att]').forEach(async (img) => {
      try {
        img.src = await getAttachmentUrl(img.dataset.previewAtt);
      } catch (err) {
        img.style.display = 'none';
        console.error('Не удалось загрузить превью вложения:', err);
      }
    });
  }

  function formatHistoryText(entry) {
    const fieldName = FIELD_LABELS[entry.field] || entry.field;
    let oldVal = entry.oldValue;
    let newVal = entry.newValue;

    if (entry.field === 'Status') {
      oldVal = oldVal != null ? STATUS_LABELS[normEnum(oldVal, STATUS_MAP, -1)] ?? oldVal : null;
      newVal = newVal != null ? STATUS_LABELS[normEnum(newVal, STATUS_MAP, -1)] ?? newVal : null;
    } else if (entry.field === 'Priority') {
      oldVal = oldVal != null ? PRIORITY_LABELS[normEnum(oldVal, PRIORITY_MAP, -1)] ?? oldVal : null;
      newVal = newVal != null ? PRIORITY_LABELS[normEnum(newVal, PRIORITY_MAP, -1)] ?? newVal : null;
    } else if (entry.field === 'Severity') {
      oldVal = oldVal != null ? SEVERITY_LABELS[normEnum(oldVal, SEVERITY_MAP, -1)] ?? oldVal : null;
      newVal = newVal != null ? SEVERITY_LABELS[normEnum(newVal, SEVERITY_MAP, -1)] ?? newVal : null;
    } else if (entry.field === 'AssigneeId') {
      oldVal = oldVal ? getUserName(oldVal) : 'не назначен';
      newVal = newVal ? getUserName(newVal) : 'не назначен';
    } else if (entry.field.endsWith('ReleaseId')) {
      oldVal = oldVal ? getReleaseName(oldVal) : '—';
      newVal = newVal ? getReleaseName(newVal) : '—';
    }

    if (oldVal && newVal) {
      return `изменил(а) «${fieldName}»: ${oldVal} → ${newVal}`;
    }
    if (newVal) {
      return `установил(а) «${fieldName}»: ${newVal}`;
    }
    return `обновил(а) поле «${fieldName}»`;
  }

  function renderActivity() {
    const container = els.activityList();
    const bug = state.bug;
    if (!container || !bug) return;

    const events = [];

    events.push({
      time: new Date(bug.createdAt).getTime() || 0,
      dateStr: formatDateTime(bug.createdAt),
      userId: bug.authorId,
      headerHtml: 'создал(а) тикет',
      bodyHtml: '',
    });

    // 2. История изменений
    state.history.forEach((h) => {
      events.push({
        time: new Date(h.createdAt).getTime() || 0,
        dateStr: formatDateTime(h.createdAt),
        userId: h.userId,
        headerHtml: escapeHtml(formatHistoryText(h)),
        bodyHtml: '',
      });
    });
    (bug.fixes || []).forEach((fix) => {
      const linksHtml = (fix.links || [])
        .map((l) => {
          const label = Number(l.type) === 1 || String(l.type).toLowerCase() === 'mergerequest' ? 'Merge Request' : 'Commit';
          return `<a href="${escapeHtml(l.url)}" target="_blank" rel="noopener noreferrer">${label}</a>`;
        })
        .join(' · ');

      const commentPart = fix.comment ? `<div>${escapeHtml(fix.comment)}</div>` : '';
      const releaseLabel = getReleaseName(fix.releaseId);

      events.push({
        time: new Date(fix.submittedAt).getTime() || 0,
        dateStr: formatDateTime(fix.submittedAt),
        userId: fix.developerId,
        headerHtml: `отправил(а) исправление (релиз ${escapeHtml(releaseLabel)})`,
        bodyHtml: `<div class="activity-comment">${commentPart}${linksHtml ? `<div>${linksHtml}</div>` : ''}</div>`,
      });
    });

    // 4. Комментарии
    (bug.comments || []).forEach((c) => {
      events.push({
        time: new Date(c.createdAt).getTime() || 0,
        dateStr: formatDateTime(c.createdAt),
        userId: c.authorId,
        headerHtml: 'оставил(а) комментарий',
        bodyHtml: `<div class="activity-comment">${escapeHtml(c.text)}</div>`,
      });
    });

    events.sort((a, b) => b.time - a.time);

    container.innerHTML = events
      .map((ev) => {
        const userName = getUserName(ev.userId);
        return `
          <div class="activity-item">
            <span class="avatar">${escapeHtml(getInitials(userName))}</span>
            <div class="activity-body">
              <div><strong>${escapeHtml(userName)}</strong> ${ev.headerHtml}</div>
              ${ev.bodyHtml}
              <span class="activity-time">${escapeHtml(ev.dateStr)}</span>
            </div>
          </div>
        `;
      })
      .join('');
  }

  function renderBug() {
    const bug = state.bug;
    if (!bug) return;

    const status = normEnum(bug.status, STATUS_MAP, 0);
    const priority = normEnum(bug.priority, PRIORITY_MAP, 1);
    const severity = normEnum(bug.severity, SEVERITY_MAP, 2);

    if (els.breadcrumbNumber()) els.breadcrumbNumber().textContent = `ID — ${bug.number}`;
    if (els.headerTitle()) els.headerTitle().textContent = bug.title;
    if (els.metaLine()) {
      const authorName = getUserName(bug.authorId);
      els.metaLine().textContent = `ID · ${bug.number} · Создал(а) ${authorName} · ${formatDateTime(
        bug.createdAt
      )} · обновлён ${formatDateTime(bug.updatedAt)}`;
    }

    if (els.title()) els.title().value = bug.title ?? '';
    if (els.description()) els.description().value = bug.description ?? '';
    if (els.steps()) els.steps().value = bug.stepsToReproduce ?? '';
    if (els.expected()) els.expected().value = bug.expectedResult ?? '';
    if (els.actual()) els.actual().value = bug.actualResult ?? '';

    if (els.projectNameDisplay()) {
      els.projectNameDisplay().value = state.project?.name || bug.projectId;
    }

    document.querySelectorAll('#statusGrid .status-option').forEach((btn) => {
      const btnStatus = Number(btn.dataset.status);
      btn.classList.toggle('is-active', btnStatus === status);
    });

    if (els.priority()) els.priority().value = String(priority);
    if (els.severity()) els.severity().value = String(severity);
    if (els.environment()) els.environment().value = bug.environment ?? '';

    populateReleaseSelect(els.foundInRelease(), bug.foundInReleaseId, false);
    populateReleaseSelect(els.targetRelease(), bug.targetReleaseId, true, 'Выберите целевой релиз');
    populateReleaseSelect(els.fixedInRelease(), bug.fixedInReleaseId || bug.targetReleaseId, true, 'Выберите релиз исправления');

    if (els.justification()) els.justification().value = bug.justification ?? '';
    if (els.deadline()) {
      els.deadline().value = bug.deadline ? String(bug.deadline).split('T')[0] : '';
    }
    if (els.assigneeDisplay()) {
      els.assigneeDisplay().value = bug.assigneeId ? getUserName(bug.assigneeId) : 'Ещё не назначен';
    }

    const lastFix = Array.isArray(bug.fixes) && bug.fixes.length > 0 ? bug.fixes[bug.fixes.length - 1] : null;
    if (lastFix) {
      const commitLink = (lastFix.links || []).find(
        (l) => Number(l.type) === 0 || String(l.type).toLowerCase() === 'commit'
      );
      const mrLink = (lastFix.links || []).find(
        (l) => Number(l.type) === 1 || String(l.type).toLowerCase() === 'mergerequest'
      );
      if (els.commitUrl() && commitLink) els.commitUrl().value = commitLink.url;
      if (els.mrUrl() && mrLink) els.mrUrl().value = mrLink.url;
      if (els.fixComment() && lastFix.comment) els.fixComment().value = lastFix.comment;
    }

    applyRolePermissions();
    renderAttachments();
    renderActivity();
  }

  async function loadAllData() {
    const params = new URLSearchParams(window.location.search);
    state.bugId = params.get('id') || '';

    if (!state.bugId) {
      showAlert('Не указан идентификатор тикета в адресе страницы (ожидается ?id=...).');
      return;
    }

    try {
      const me = window.currentUser || (await EduApi.me());
      const [bug, history, attachments] = await Promise.all([
        EduApi.request(`/api/bugs/${encodeURIComponent(state.bugId)}`),
        EduApi.request(`/api/bugs/${encodeURIComponent(state.bugId)}/history`).catch(() => []),
        EduApi.request(`/api/bugs/${encodeURIComponent(state.bugId)}/attachments`).catch(() => []),
      ]);

      state.bug = bug;
      state.history = Array.isArray(history) ? history : [];
      state.attachments = Array.isArray(attachments) ? attachments : [];

      const project = await EduApi.request(`/api/projects/${encodeURIComponent(bug.projectId)}`);
      state.project = project;

      state.membersById.clear();
      state.myRoles.clear();

      (project.members || []).forEach((m) => {
        state.membersById.set(String(m.userId).toLowerCase(), m);
        if (me?.id && String(m.userId).toLowerCase() === String(me.id).toLowerCase()) {
          (m.roles || []).forEach((r) => {
            const key = typeof r === 'string' ? r.toLowerCase() : r;
            const mapped = ROLE_MAP[key];
            if (mapped) state.myRoles.add(mapped);
          });
        }
      });

      state.releasesById.clear();
      (project.releases || []).forEach((r) => {
        state.releasesById.set(String(r.id).toLowerCase(), r);
      });

      renderBug();
    } catch (err) {
      showAlert(`Не удалось загрузить карточку тикета: ${err.message}`);
    }
  }

  async function handleSaveTester(e) {
    e.preventDefault();
    showAlert('');

    const payload = {
      title: els.title()?.value.trim(),
      description: els.description()?.value.trim(),
      stepsToReproduce: els.steps()?.value.trim(),
      expectedResult: els.expected()?.value.trim(),
      actualResult: els.actual()?.value.trim(),
      environment: els.environment()?.value.trim(),
      severity: Number(els.severity()?.value ?? 2),
      priority: Number(els.priority()?.value ?? 1),
      foundInReleaseId: els.foundInRelease()?.value,
    };

    if (
      !payload.title ||
      !payload.description ||
      !payload.stepsToReproduce ||
      !payload.expectedResult ||
      !payload.actualResult ||
      !payload.environment ||
      !payload.foundInReleaseId
    ) {
      return showAlert('Заполните все обязательные поля тикета.');
    }

    try {
      await EduApi.request(`/api/bugs/${encodeURIComponent(state.bugId)}`, {
        method: 'PUT',
        body: JSON.stringify(payload),
      });
      showAlert('Изменения тикета сохранены.', 'success');
      await loadAllData();
    } catch (err) {
      showAlert(`Ошибка сохранения: ${err.message}`);
    }
  }

  async function handlePlanBug() {
    showAlert('');
    const justification = els.justification()?.value.trim();
    const deadline = els.deadline()?.value;
    const targetReleaseId = els.targetRelease()?.value;

    if (!justification || !deadline || !targetReleaseId) {
      return showAlert('Для планирования заполните обоснование, дедлайн и целевой релиз.');
    }

    try {
      await EduApi.request(`/api/bugs/${encodeURIComponent(state.bugId)}/plan`, {
        method: 'POST',
        body: JSON.stringify({ justification, deadline, targetReleaseId }),
      });
      showAlert('Тикет запланирован.', 'success');
      await loadAllData();
    } catch (err) {
      showAlert(`Ошибка планирования: ${err.message}`);
    }
  }


  async function handleTakeBug() {
    showAlert('');
    try {
      await EduApi.request(`/api/bugs/${encodeURIComponent(state.bugId)}/take`, {
        method: 'POST',
      });
      showAlert('Вы взяли тикет в работу.', 'success');
      await loadAllData();
    } catch (err) {
      showAlert(`Не удалось взять тикет в работу: ${err.message}`);
    }
  }

  async function handleSubmitFix() {
    showAlert('');
    const releaseId = els.fixedInRelease()?.value;
    const commitUrl = els.commitUrl()?.value.trim();
    const mrUrl = els.mrUrl()?.value.trim();
    const comment = els.fixComment()?.value.trim() || null;

    if (!releaseId) {
      return showAlert('Выберите релиз исправления.');
    }

    const links = [];
    if (commitUrl) links.push({ type: 0, url: commitUrl });
    if (mrUrl) links.push({ type: 1, url: mrUrl });

    if (links.length === 0) {
      return showAlert('Укажите хотя бы одну ссылку (на коммит или Merge Request).');
    }

    try {
      await EduApi.request(`/api/bugs/${encodeURIComponent(state.bugId)}/fixes`, {
        method: 'POST',
        body: JSON.stringify({ releaseId, links, comment }),
      });
      showAlert('Исправление отправлено на проверку тестировщику.', 'success');
      await loadAllData();
    } catch (err) {
      showAlert(`Ошибка отправки исправления: ${err.message}`);
    }
  }

  async function handleReviewFix(verdict) {
    showAlert('');
    const promptTitle =
      verdict === 0
        ? 'Комментарий к закрытию тикета (необязательно):'
        : 'Укажите, что нужно доработать (комментарий):';
    const commentInput = window.prompt(promptTitle, '');
    if (commentInput === null) return;

    try {
      await EduApi.request(`/api/bugs/${encodeURIComponent(state.bugId)}/review`, {
        method: 'POST',
        body: JSON.stringify({ verdict, comment: commentInput.trim() || null }),
      });
      showAlert(verdict === 0 ? 'Исправление принято, тикет закрыт.' : 'Тикет возвращён на доработку.', 'success');
      await loadAllData();
    } catch (err) {
      showAlert(`Ошибка проверки исправления: ${err.message}`);
    }
  }

  async function handleReasonAction(endpoint, promptLabel, successMsg) {
    showAlert('');
    const reason = window.prompt(promptLabel, '');
    if (reason === null) return;
    if (!reason.trim()) {
      return showAlert('Необходимо указать причину.');
    }

    try {
      await EduApi.request(`/api/bugs/${encodeURIComponent(state.bugId)}/${endpoint}`, {
        method: 'POST',
        body: JSON.stringify({ reason: reason.trim() }),
      });
      showAlert(successMsg, 'success');
      await loadAllData();
    } catch (err) {
      showAlert(`Ошибка выполнения операции: ${err.message}`);
    }
  }

  async function handleSendComment() {
    showAlert('');
    const input = els.commentInput();
    const text = input?.value.trim();
    if (!text) return;

    try {
      await EduApi.request(`/api/bugs/${encodeURIComponent(state.bugId)}/comments`, {
        method: 'POST',
        body: JSON.stringify({ text }),
      });
      input.value = '';
      await loadAllData();
    } catch (err) {
      showAlert(`Не удалось отправить комментарий: ${err.message}`);
    }
  }

  async function handleUploadAttachments(files) {
    if (!files || files.length === 0) return;
    showAlert('');

    for (const file of Array.from(files)) {
      const formData = new FormData();
      formData.append('file', file);
      try {
        await EduApi.request(`/api/bugs/${encodeURIComponent(state.bugId)}/attachments`, {
          method: 'POST',
          body: formData,
        });
      } catch (err) {
        showAlert(`Ошибка загрузки «${file.name}»: ${err.message}`);
        return;
      }
    }

    showAlert('Вложения загружены.', 'success');
    await loadAllData();
  }

  async function downloadAttachment(attachmentId, fileName) {
    try {
      const blob = await fetchAttachmentBlob(attachmentId);
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = fileName || 'attachment';
      document.body.appendChild(a);
      a.click();
      a.remove();
      URL.revokeObjectURL(url);
    } catch (err) {
      showAlert(`Не удалось скачать файл: ${err.message}`);
    }
  }

  function bindEvents() {
    els.form()?.addEventListener('submit', handleSaveTester);
    els.btnPlanBug()?.addEventListener('click', handlePlanBug);
    els.btnTakeBug()?.addEventListener('click', handleTakeBug);
    els.btnSubmitFix()?.addEventListener('click', handleSubmitFix);
    els.btnClose()?.addEventListener('click', () => handleReviewFix(0));
    els.btnRework()?.addEventListener('click', () => handleReviewFix(1));
    els.btnReject()?.addEventListener('click', () =>
      handleReasonAction('reject', 'Укажите причину отклонения тикета:', 'Тикет отклонён.')
    );
    els.btnReopen()?.addEventListener('click', () =>
      handleReasonAction('reopen', 'Укажите причину переоткрытия тикета:', 'Тикет переоткрыт.')
    );
    els.btnSendComment()?.addEventListener('click', handleSendComment);

    els.editAttachments()?.addEventListener('change', (e) => {
      handleUploadAttachments(e.target.files);
      e.target.value = '';
    });

    els.attachmentsList()?.addEventListener('click', async (e) => {
      const preview = e.target.closest('img[data-preview-att]');
      if (preview && preview.src) {
        window.open(preview.src, '_blank', 'noopener');
        return;
      }

      const dlBtn = e.target.closest('[data-download-att]');
      if (dlBtn) {
        await downloadAttachment(dlBtn.dataset.downloadAtt, dlBtn.dataset.attName);
        return;
      }

      const delBtn = e.target.closest('[data-delete-att]');
      if (delBtn) {
        try {
          await EduApi.request(
            `/api/bugs/${encodeURIComponent(state.bugId)}/attachments/${encodeURIComponent(delBtn.dataset.deleteAtt)}`,
            { method: 'DELETE' }
          );
          showAlert('Вложение удалено.', 'success');
          await loadAllData();
        } catch (err) {
          showAlert(`Ошибка удаления вложения: ${err.message}`);
        }
      }
    });
  }

  document.addEventListener('DOMContentLoaded', async () => {
    bindEvents();
    await loadAllData();
  });
})();
