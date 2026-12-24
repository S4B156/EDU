(() => {
  const API_BASE_URL = "https://edu-production-aa1b23c0.up.railway.app";

  const ACCESS_KEY = "edu_access_token";
  const REFRESH_KEY = "edu_refresh_token";

  let refreshInFlight = null;

  class ApiError extends Error {
    constructor(status, message, fieldErrors = null) {
      super(message);
      this.name = "ApiError";
      this.status = status;
      this.fieldErrors = fieldErrors;
    }
  }

  const storage = {
    getAccessToken: () => localStorage.getItem(ACCESS_KEY),
    getRefreshToken: () => localStorage.getItem(REFRESH_KEY),
    setTokens(tokens) {
      const access = tokens.accessToken ?? tokens.AccessToken;
      const refresh = tokens.refreshToken ?? tokens.RefreshToken;
      if (!access || !refresh) {
        throw new Error("Сервер вернул некорректные токены");
      }
      localStorage.setItem(ACCESS_KEY, access);
      localStorage.setItem(REFRESH_KEY, refresh);
    },
    clear() {
      localStorage.removeItem(ACCESS_KEY);
      localStorage.removeItem(REFRESH_KEY);
    },
    hasSession() {
      return Boolean(storage.getAccessToken() || storage.getRefreshToken());
    },
  };

  async function parseError(response) {
    let data = null;
    try {
      data = await response.json();
    } catch {}

    if (data) {
      if (typeof data.error === "string" && data.error.trim()) {
        return new ApiError(response.status, data.error);
      }
      if (data.errors && typeof data.errors === "object") {
        const messages = Object.values(data.errors).flat();
        if (messages.length > 0) {
          return new ApiError(response.status, messages.join(" "), data.errors);
        }
      }
      if (typeof data.title === "string") {
        return new ApiError(response.status, data.title);
      }
    }

    return new ApiError(response.status, `Ошибка сервера (${response.status})`);
  }

  async function refreshTokens() {
    if (refreshInFlight) {
      return refreshInFlight;
    }

    refreshInFlight = (async () => {
      const refreshToken = storage.getRefreshToken();
      if (!refreshToken) {
        storage.clear();
        return null;
      }

      try {
        const res = await fetch(`${API_BASE_URL}/api/auth/refresh`, {
          method: "POST",
          headers: { "Content-Type": "application/json" },
          body: JSON.stringify({ refreshToken }),
        });

        if (!res.ok) {
          storage.clear();
          return null;
        }

        const tokens = await res.json();
        storage.setTokens(tokens);
        return tokens;
      } catch {
        return null;
      } finally {
        refreshInFlight = null;
      }
    })();

    return refreshInFlight;
  }

  async function request(path, options = {}) {
    const {
      auth = true,
      _retry = false,
      responseType,
      headers = {},
      body,
      ...rest
    } = options;

    const finalHeaders = new Headers(headers);
    if (
      body &&
      !(body instanceof FormData) &&
      !finalHeaders.has("Content-Type")
    ) {
      finalHeaders.set("Content-Type", "application/json");
    }

    if (auth) {
      const token = storage.getAccessToken();
      if (token) {
        finalHeaders.set("Authorization", `Bearer ${token}`);
      }
    }

    const response = await fetch(`${API_BASE_URL}${path}`, {
      ...rest,
      headers: finalHeaders,
      body,
    });

    if (response.status === 401 && auth && !_retry) {
      const refreshed = await refreshTokens();
      if (refreshed) {
        return request(path, { ...options, _retry: true });
      }
    }

    if (!response.ok) {
      throw await parseError(response);
    }

    if (response.status === 204) {
      return null;
    }

    if (responseType === "blob") return response.blob();

    const text = await response.text();
    return text ? JSON.parse(text) : null;
  }

  window.EduApi = {
    ApiError,
    storage,
    request,
    refreshTokens,

    async register({ name, email, password }) {
      return request("/api/auth/register", {
        method: "POST",
        auth: false,
        body: JSON.stringify({ name, email, password }),
      });
    },

    async login({ email, password }) {
      const tokens = await request("/api/auth/login", {
        method: "POST",
        auth: false,
        body: JSON.stringify({ email, password }),
      });
      storage.setTokens(tokens);
      return tokens;
    },

    async logout() {
      const refreshToken = storage.getRefreshToken();
      try {
        if (refreshToken) {
          await request("/api/auth/logout", {
            method: "POST",
            auth: false,
            body: JSON.stringify({ refreshToken }),
          });
        }
      } catch {
      } finally {
        storage.clear();
      }
    },

    async me() {
      const raw = await request("/api/auth/me", {
        method: "GET",
        auth: true,
      });
      return {
        id: raw.id ?? raw.Id,
        name: raw.name ?? raw.Name ?? "",
        email: raw.email ?? raw.Email ?? "",
        registeredAt: raw.registeredAt ?? raw.RegisteredAt ?? "",
      };
    },
  };
})();
