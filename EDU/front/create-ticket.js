(() => {
  const CONFIG = {
    apiBaseUrl: 'http://localhost:5000',
    endpoints: {
      projects: '/api/projects',
      projectReleases: (projectId) => `/api/projects/${encodeURIComponent(projectId)}/releases`,
      createBug: (projectId) => `/api/projects/${encodeURIComponent(projectId)}/bugs`,
      bugAttachments: (bugId) => `/api/bugs/${encodeURIComponent(bugId)}/attachments`,
      refresh: '/api/auth/refresh',
    },
  };

  const els = {
    form: () => document.getElementById('createTicketForm'),
    errorBox: () => document.getElementById('formError'),
    submitBtn: () => document.getElementById('submitBtn'),
    title: () => document.getElementById('title'),
    description: () => document.getElementById('description'),
    steps: () => document.getElementById('steps'),
    expected: () => document.getElementById('expected'),
    actual: () => document.getElementById('actual'),
    project: () => document.getElementById('project'),
    priority: () => document.getElementById('priority'),
    severity: () => document.getElementById('severity'),
    environment: () => document.getElementById('environment'),
    release: () => document.getElementById('release'),
    attachments: () => document.getElementById('attachments'),
    attachmentsList: () => document.getElementById('attachmentsList'),
    dropzone: () => document.getElementById('dropzone'),
  };

  function showError(message) {
    const box = els.errorBox();
    if (!box) return;
    if (!message) {
      box.style.display = 'none';
      box.textContent = '';
      return;
    }
    box.textContent = message;
    box.style.display = 'block';
    box.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
  }

  async function tryRefreshTokens() {
    const refreshToken = localStorage.getItem('edu_refresh_token');
    if (!refreshToken) return false;

    const response = await fetch(`${CONFIG.apiBaseUrl}${CONFIG.endpoints.refresh}`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ refreshToken }),
    });

    if (!response.ok) return false;
    const tokens = await response.json();
    const access = tokens.accessToken ?? tokens.AccessToken;
    const refresh = tokens.refreshToken ?? tokens.RefreshToken;
    if (!access || !refresh) return false;

    localStorage.setItem('edu_access_token', access);
    localStorage.setItem('edu_refresh_token', refresh);
    return true;
  }

  async function apiRequest(path, options = {}, retried = false) {
    const isFormData = options.body instanceof FormData;
    const client = window.api || window.EduApi;
    if (client && typeof client.request === 'function') {
      return client.request(path, options);
    }

    const token = localStorage.getItem('edu_access_token');
    const headers = {
      ...(isFormData ? {} : { 'Content-Type': 'application/json' }),
      ...(options.headers || {}),
    };
    if (token) {
      headers.Authorization = `Bearer ${token}`;
    }

    const response = await fetch(`${CONFIG.apiBaseUrl}${path}`, {
      ...options,
      headers,
    });

    if (response.status === 401 && !retried) {
      const refreshed = await tryRefreshTokens();
      if (refreshed) {
        return apiRequest(path, options, true);
      }
      window.location.href = 'login.html';
      throw new Error('Сессия истекла, войдите снова');
    }

    if (!response.ok) {
      const body = await response.json().catch(() => null);
      let msg = body?.error || body?.title || `Ошибка HTTP ${response.status}`;
      if (body?.errors) {
        const details = Object.values(body.errors).flat().join('; ');
        if (details) msg = `${msg}: ${details}`;
      }
      const error = new Error(msg);
      error.status = response.status;
      throw error;
    }

    if (response.status === 204) return null;
    return response.json();
  }

  async function loadProjects() {
    const select = els.project();
    if (!select) return;

    try {
      const data = await apiRequest(CONFIG.endpoints.projects);
      const list = Array.isArray(data) ? data : data?.items ?? [];

      if (list.length === 0) {
        select.innerHTML = '<option value="" disabled selected>Нет доступных проектов</option>';
        showError('У вас нет доступных проектов. Создайте проект или попросите менеджера добавить вас в участники.');
        return;
      }

      select.innerHTML = '<option value="" disabled selected>Выберите проект</option>';
      list.forEach((proj) => {
        const id = proj.id ?? proj.projectId;
        const name = proj.name ?? proj.title ?? `Проект ${id}`;
        if (!id) return;
        const opt = document.createElement('option');
        opt.value = id;
        opt.textContent = name;
        select.appendChild(opt);
      });

      if (select.options.length > 1) {
        select.selectedIndex = 1;
        await loadReleases(select.value);
      }
    } catch (err) {
      select.innerHTML = '<option value="" disabled selected>Ошибка загрузки проектов</option>';
      showError(`Не удалось загрузить проекты: ${err.message}`);
    }
  }

  async function loadReleases(projectId) {
    const select = els.release();
    if (!select) return;

    if (!projectId) {
      select.disabled = true;
      select.innerHTML = '<option value="" disabled selected>Сначала выберите проект</option>';
      return;
    }

    select.disabled = true;
    select.innerHTML = '<option value="" disabled selected>Загрузка релизов...</option>';

    try {
      const data = await apiRequest(CONFIG.endpoints.projectReleases(projectId));
      const list = Array.isArray(data) ? data : data?.items ?? [];

      if (list.length === 0) {
        select.innerHTML = '<option value="" disabled selected>В проекте нет релизов</option>';
        showError('У выбранного проекта нет ни одного релиза — добавьте релиз в панели управления или через Swagger (POST /api/projects/{id}/releases).');
        return;
      }

      showError('');
      select.innerHTML = '<option value="" disabled selected>Выберите релиз</option>';
      list.forEach((rel) => {
        const id = rel.id ?? rel.releaseId;
        const label = rel.version ?? rel.name ?? rel.title ?? `Релиз ${id}`;
        if (!id) return;
        const opt = document.createElement('option');
        opt.value = id;
        opt.textContent = label;
        select.appendChild(opt);
      });

      select.disabled = false;
      if (select.options.length === 2) {
        select.selectedIndex = 1;
      }
    } catch (err) {
      select.innerHTML = '<option value="" disabled selected>Ошибка загрузки релизов</option>';
      showError(`Не удалось загрузить релизы проекта: ${err.message}`);
    }
  }

  function renderSelectedFiles(files) {
    const listEl = els.attachmentsList();
    if (!listEl) return;
    listEl.innerHTML = '';
    Array.from(files || []).forEach((file) => {
      const li = document.createElement('li');
      const kb = Math.max(1, Math.round(file.size / 1024));
      li.textContent = `${file.name} (${kb} КБ)`;
      listEl.appendChild(li);
    });
  }

  async function uploadAttachmentsIfAny(bugId, files) {
    if (!bugId || !files || files.length === 0) return;

    const failed = [];
    for (const file of Array.from(files)) {
      const formData = new FormData();
      formData.append('file', file);
      try {
        await apiRequest(CONFIG.endpoints.bugAttachments(bugId), {
          method: 'POST',
          body: formData,
        });
      } catch (err) {
        console.warn(`Вложение "${file.name}" не загружено:`, err.message);
        failed.push(`${file.name}: ${err.message}`);
      }
    }

    if (failed.length) {
      window.alert(`Тикет создан, но файлы не загрузились:\n${failed.join('\n')}`);
    }
  }

  async function handleSubmit(event) {
    event.preventDefault();
    showError('');

    const projectId = els.project()?.value;
    const foundInReleaseId = els.release()?.value;
    const title = els.title()?.value.trim();
    const description = els.description()?.value.trim();
    const stepsToReproduce = els.steps()?.value.trim();
    const expectedResult = els.expected()?.value.trim();
    const actualResult = els.actual()?.value.trim();
    const environment = els.environment()?.value.trim();
    const priority = Number(els.priority()?.value ?? 1);
    const severity = Number(els.severity()?.value ?? 1);

    if (!projectId) return showError('Выберите проект.');
    if (!foundInReleaseId) return showError('Выберите релиз обнаружения.');
    if (!title || !description || !stepsToReproduce || !expectedResult || !actualResult || !environment) {
      return showError('Заполните все обязательные поля, отмеченные звёздочкой (*).');
    }

    const payload = {
      title,
      description,
      stepsToReproduce,
      expectedResult,
      actualResult,
      environment,
      severity,
      priority,
      foundInReleaseId,
    };

    const btn = els.submitBtn();
    const originalText = btn ? btn.textContent : '';
    if (btn) {
      btn.disabled = true;
      btn.textContent = 'Создание...';
    }

    try {
      const created = await apiRequest(CONFIG.endpoints.createBug(projectId), {
        method: 'POST',
        body: JSON.stringify(payload),
      });

      const files = els.attachments()?.files;
      await uploadAttachmentsIfAny(created?.id, files);

      window.location.href = 'tickets.html';
    } catch (err) {
      showError(err.message);
    } finally {
      if (btn) {
        btn.disabled = false;
        btn.textContent = originalText;
      }
    }
  }

  function bindEvents() {
    const projectSelect = els.project();
    if (projectSelect) {
      projectSelect.addEventListener('change', (e) => loadReleases(e.target.value));
    }

    const fileInput = els.attachments();
    if (fileInput) {
      fileInput.addEventListener('change', (e) => renderSelectedFiles(e.target.files));
    }

    const dropzone = els.dropzone();
    if (dropzone && fileInput) {
      dropzone.addEventListener('dragover', (e) => {
        e.preventDefault();
        dropzone.style.borderColor = 'var(--primary, #4f46e5)';
      });
      dropzone.addEventListener('dragleave', () => {
        dropzone.style.borderColor = '';
      });
      dropzone.addEventListener('drop', (e) => {
        e.preventDefault();
        dropzone.style.borderColor = '';
        if (e.dataTransfer?.files?.length) {
          fileInput.files = e.dataTransfer.files;
          renderSelectedFiles(fileInput.files);
        }
      });
    }

    const form = els.form();
    if (form) {
      form.addEventListener('submit', handleSubmit);
    }
  }

  document.addEventListener('DOMContentLoaded', async () => {
    bindEvents();
    await loadProjects();
  });
})();