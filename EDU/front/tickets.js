(() => {
  const CONFIG = {
    apiBaseUrl: 'http://localhost:5000',
    endpoints: {
      projects: '/api/projects',
      projectBugs: (projectId) => `/api/projects/${encodeURIComponent(projectId)}/bugs`,
      refresh: '/api/auth/refresh',
    },
    selectors: {
      tbody: '#ticketsTableBody',
      totalCount: '#ticketsCount',
      searchInput: '#searchInput',
      openFilterBtn: '#openFilterBtn',
      filterModal: '#filterModal',
      closeFilterBtn: '#closeFilterBtn',
      cancelFilterBtn: '#cancelFilterBtn',
      resetFilterBtn: '#resetFilterBtn',
      applyFilterBtn: '#applyFilterBtn',
      filters: {
        ProjectId: '#filterProject',
        Status: '#filterStatus',
        Priority: '#filterPriority',
        SoftwareId: '#filterSoftware',
        AssigneeId: '#filterAssignee',
        Deadline: '#filterDeadline',
        ReleaseId: '#filterRelease',
      },
    },
  };


  const BACKEND_FILTER_KEYS = ['Status', 'Severity', 'Priority', 'AuthorId', 'AssigneeId', 'ReleaseId'];

  const state = {
    projects: [],
    projectsMap: new Map(),
    Search: '',
    filters: {
      ProjectId: '',
      Status: '',
      Priority: '',
      SoftwareId: '',
      AssigneeId: '',
      Deadline: '',
      ReleaseId: '',
    },
    searchTimer: null,
  };

  function escapeHtml(value) {
    return String(value ?? '')
      .replace(/&/g, '&amp;')
      .replace(/</g, '&lt;')
      .replace(/>/g, '&gt;')
      .replace(/"/g, '&quot;')
      .replace(/'/g, '&#039;');
  }

  function formatDate(value) {
    if (!value) return '—';
    const parts = String(value).split('T')[0].split('-');
    if (parts.length === 3) {
      return `${parts[2]}.${parts[1]}.${parts[0]}`;
    }
    const date = new Date(value);
    if (Number.isNaN(date.getTime())) return escapeHtml(value);
    const dd = String(date.getDate()).padStart(2, '0');
    const mm = String(date.getMonth() + 1).padStart(2, '0');
    const yyyy = date.getFullYear();
    return `${dd}.${mm}.${yyyy}`;
  }

  function getPriorityMeta(raw) {
    const val = String(raw ?? '').toLowerCase();
    if (val === '0' || val === '3' || val === 'high' || val === 'critical' || val === 'высокий') {
      return { label: 'Высокий', cls: 'priority-high' };
    }
    if (val === '1' || val === 'medium' || val === 'средний') {
      return { label: 'Средний', cls: 'priority-medium' };
    }
    return { label: 'Низкий', cls: 'priority-low' };
  }

  function getStatusMeta(raw) {
    // Соответствует enum на бэкенде: New=0, Planned=1, InProgress=2, InReview=3, Closed=4, Rejected=5
    const val = String(raw ?? '').toLowerCase();
    if (val === '0' || val === 'new' || val === 'новый') {
      return { label: 'Новый', cls: 'badge badge-warning' };
    }
    if (val === '1' || val === 'planned' || val === 'запланирован') {
      return { label: 'Запланирован', cls: 'badge badge-primary' };
    }
    if (val === '2' || val === 'inprogress' || val === 'в работе') {
      return { label: 'В работе', cls: 'badge badge-primary' };
    }
    if (val === '3' || val === 'inreview' || val === 'на проверке') {
      return { label: 'На проверке', cls: 'badge badge-success' };
    }
    if (val === '4' || val === 'closed' || val === 'закрыт') {
      return { label: 'Закрыт', cls: 'badge' };
    }
    if (val === '5' || val === 'rejected' || val === 'отклонён' || val === 'отклонен') {
      return { label: 'Отклонён', cls: 'badge badge-danger' };
    }
    return { label: String(raw ?? '—'), cls: 'badge' };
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
    const client = window.api || window.EduApi;
    if (client && typeof client.request === 'function') {
      return client.request(path, options);
    }

    const token = localStorage.getItem('edu_access_token');
    const headers = {
      'Content-Type': 'application/json',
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
      throw new Error('Требуется авторизация');
    }

    if (!response.ok) {
      const body = await response.json().catch(() => null);
      const error = new Error(body?.error || `HTTP ${response.status}`);
      error.status = response.status;
      throw error;
    }

    if (response.status === 204) return null;
    return response.json();
  }

  function buildQueryString() {
    const params = new URLSearchParams();
    if (state.Search.trim()) {
      params.set('Search', state.Search.trim());
    }
    BACKEND_FILTER_KEYS.forEach((key) => {
      const value = state.filters[key];
      if (value !== '' && value !== null && value !== undefined) {
        params.set(key, value);
      }
    });
    const qs = params.toString();
    return qs ? `?${qs}` : '';
  }

  function applyClientSideFilters(items) {
    return items.filter((item) => {
      if (state.filters.Deadline) {
        if (!item.deadline) return false;
        const itemDate = String(item.deadline).split('T')[0];
        if (itemDate > state.filters.Deadline) return false;
      }
      return true;
    });
  }

  function renderTable(items) {
    const tbody = document.querySelector(CONFIG.selectors.tbody);
    const totalEl = document.querySelector(CONFIG.selectors.totalCount);
    if (!tbody) return;

    if (totalEl) {
      totalEl.textContent = `Всего тикетов: ${items.length}`;
    }

    if (items.length === 0) {
      tbody.innerHTML = `
        <tr>
          <td colspan="6" style="text-align: center; padding: 24px; color: var(--muted, #6b7280);">
            Тикеты не найдены
          </td>
        </tr>
      `;
      return;
    }

    tbody.innerHTML = items
      .map((item) => {
        const guid = item.id ?? '';
        const displayNumber = item.number ?? guid;
        const title = item.title ?? 'Без названия';
        const project = item.projectName ?? '—';
        const deadline = formatDate(item.deadline);
        const priority = getPriorityMeta(item.priority);
        const status = getStatusMeta(item.status);

        return `
          <tr>
            <td>${escapeHtml(displayNumber)}</td>
            <td>
              <a href="edit-ticket.html?id=${encodeURIComponent(guid)}">${escapeHtml(title)}</a>
            </td>
            <td>${escapeHtml(project)}</td>
            <td><span class="${priority.cls}">${priority.label}</span></td>
            <td><span class="${status.cls}">${status.label}</span></td>
            <td>${deadline}</td>
          </tr>
        `;
      })
      .join('');
  }

  function renderMessage(text, isError = false) {
    const tbody = document.querySelector(CONFIG.selectors.tbody);
    const totalEl = document.querySelector(CONFIG.selectors.totalCount);
    if (totalEl) totalEl.textContent = 'Всего тикетов: 0';
    if (!tbody) return;

    tbody.innerHTML = `
      <tr>
        <td colspan="6" style="text-align: center; padding: 24px; color: ${isError ? '#dc2626' : 'var(--muted, #6b7280)'};">
          ${escapeHtml(text)}
        </td>
      </tr>
    `;
  }

  async function loadProjects() {
    const select = document.querySelector(CONFIG.selectors.filters.ProjectId);
    const projects = await apiRequest(CONFIG.endpoints.projects);
    const list = Array.isArray(projects) ? projects : projects?.items ?? [];

    state.projects = list;
    state.projectsMap.clear();

    if (select) {
      select.innerHTML = '<option value="">Все проекты</option>';
    }

    list.forEach((p) => {
      const id = p.id ?? p.projectId;
      const name = p.name ?? p.title ?? `Проект ${id}`;
      if (!id) return;

      state.projectsMap.set(String(id), name);
      if (select) {
        const opt = document.createElement('option');
        opt.value = id;
        opt.textContent = name;
        select.appendChild(opt);
      }
    });
  }

  async function loadTickets() {
    try {
      const query = buildQueryString();
      const selectedProjectId = state.filters.ProjectId;
      let mergedItems = [];

      if (selectedProjectId) {
        const data = await apiRequest(`${CONFIG.endpoints.projectBugs(selectedProjectId)}${query}`);
        const list = Array.isArray(data) ? data : [];
        const projectName = state.projectsMap.get(String(selectedProjectId)) || '—';
        mergedItems = list.map((bug) => ({ ...bug, projectName }));
      } else {
        if (state.projects.length === 0) {
          renderMessage('У вас пока нет доступных проектов');
          return;
        }

        const results = await Promise.allSettled(
          state.projects.map(async (proj) => {
            const projId = proj.id ?? proj.projectId;
            const projName = state.projectsMap.get(String(projId)) || '—';
            const data = await apiRequest(`${CONFIG.endpoints.projectBugs(projId)}${query}`);
            const list = Array.isArray(data) ? data : [];
            return list.map((bug) => ({ ...bug, projectName: projName }));
          })
        );

        results.forEach((res) => {
          if (res.status === 'fulfilled') {
            mergedItems.push(...res.value);
          }
        });

        mergedItems.sort((a, b) => (a.number ?? 0) - (b.number ?? 0));
      }

      const filtered = applyClientSideFilters(mergedItems);
      renderTable(filtered);
    } catch (err) {
      console.error('Ошибка загрузки тикетов:', err);
      renderMessage(`Не удалось загрузить тикеты: ${err.message}`, true);
    }
  }

  function setModalOpen(isOpen) {
    const modal = document.querySelector(CONFIG.selectors.filterModal);
    if (modal) modal.hidden = !isOpen;
  }

  function syncFiltersFromDom() {
    Object.entries(CONFIG.selectors.filters).forEach(([key, selector]) => {
      const el = document.querySelector(selector);
      state.filters[key] = el ? el.value : '';
    });
  }

  function resetFilters() {
    Object.entries(CONFIG.selectors.filters).forEach(([key, selector]) => {
      const el = document.querySelector(selector);
      if (el) el.value = '';
      state.filters[key] = '';
    });
  }

  function bindEvents() {
    const searchInput = document.querySelector(CONFIG.selectors.searchInput);
    if (searchInput) {
      searchInput.addEventListener('input', (e) => {
        state.Search = e.target.value;
        clearTimeout(state.searchTimer);
        state.searchTimer = setTimeout(() => loadTickets(), 300);
      });
    }

    const openBtn = document.querySelector(CONFIG.selectors.openFilterBtn);
    if (openBtn) openBtn.addEventListener('click', () => setModalOpen(true));

    [CONFIG.selectors.closeFilterBtn, CONFIG.selectors.cancelFilterBtn].forEach((sel) => {
      const btn = document.querySelector(sel);
      if (btn) btn.addEventListener('click', () => setModalOpen(false));
    });

    const modal = document.querySelector(CONFIG.selectors.filterModal);
    if (modal) {
      modal.addEventListener('click', (e) => {
        if (e.target === modal) setModalOpen(false);
      });
    }

    const applyBtn = document.querySelector(CONFIG.selectors.applyFilterBtn);
    if (applyBtn) {
      applyBtn.addEventListener('click', () => {
        syncFiltersFromDom();
        setModalOpen(false);
        loadTickets();
      });
    }

    const resetBtn = document.querySelector(CONFIG.selectors.resetFilterBtn);
    if (resetBtn) {
      resetBtn.addEventListener('click', () => {
        resetFilters();
        setModalOpen(false);
        loadTickets();
      });
    }
  }

  document.addEventListener('DOMContentLoaded', async () => {
    bindEvents();
    try {
      await loadProjects();
      await loadTickets();
    } catch (err) {
      console.error('Ошибка инициализации списка тикетов:', err);
      const hint =
        err?.status === 404
          ? 'Эндпоинт GET /api/projects не найден — проверьте ProjectsController на бэкенде.'
          : err.message;
      renderMessage(`Не удалось загрузить проекты: ${hint}`, true);
    }
  });
})();