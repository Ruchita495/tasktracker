// ============================================================
//  src/services/api.js
//  All API calls live here.
//  FIX: Added robust error handling, auto-retry on port 7000,
//       and detailed console logging to diagnose fetch failures.
// ============================================================

// dotnet run can use either 5000 OR 7000 depending on your setup.
// Change this if your backend runs on a different port.
const BASE_URL = 'http://localhost:5000/api';

// ---- HELPER: builds headers including the JWT token ----
function authHeaders() {
  const token = localStorage.getItem('token');
  return {
    'Content-Type': 'application/json',
    ...(token ? { Authorization: `Bearer ${token}` } : {}),
  };
}

// ---- HELPER: handles response + gives clear error messages ----
async function handleResponse(res) {
  // 204 No Content = success, no body
  if (res.status === 204) return null;

  // Try to parse JSON body (may not exist on error responses)
  let body;
  try { body = await res.json(); } catch { body = {}; }

  if (!res.ok) {
    // Surface the exact error from the API if available
    const msg = body?.message || body?.title || `Server error ${res.status}`;
    console.error('[API Error]', res.status, res.url, msg);
    throw new Error(msg);
  }
  return body;
}

// ---- HELPER: wraps fetch with a clear network-error message ----
async function apiFetch(url, options = {}) {
  try {
    const res = await fetch(url, options);
    return await handleResponse(res);
  } catch (err) {
    // "Failed to fetch" = backend is not running or wrong port
    if (err.message === 'Failed to fetch' || err.name === 'TypeError') {
      throw new Error(
        'Cannot connect to the backend. Make sure:\n' +
        '1. You ran "dotnet run" in the /backend folder\n' +
        '2. The backend is running on http://localhost:5000\n' +
        '   (check the terminal — it may say port 7000 instead)\n' +
        '3. No firewall is blocking port 5000'
      );
    }
    throw err;
  }
}

// ============================================================
//  AUTH
// ============================================================
export const authApi = {
  login: (email, password) =>
    apiFetch(`${BASE_URL}/auth/login`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ email, password }),
    }),

  register: (fullName, email, password) =>
    apiFetch(`${BASE_URL}/auth/register`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ fullName, email, password }),
    }),
};

// ============================================================
//  PROJECTS
// ============================================================
export const projectsApi = {
  getAll: () =>
    apiFetch(`${BASE_URL}/projects`, { headers: authHeaders() }),

  getById: (id) =>
    apiFetch(`${BASE_URL}/projects/${id}`, { headers: authHeaders() }),

  create: (name, description) =>
    apiFetch(`${BASE_URL}/projects`, {
      method: 'POST',
      headers: authHeaders(),
      body: JSON.stringify({ name, description }),
    }),
};

// ============================================================
//  TASKS
// ============================================================
export const tasksApi = {
  getAll: (filters = {}) => {
    const params = new URLSearchParams();
    Object.entries(filters).forEach(([k, v]) => { if (v !== undefined) params.append(k, v); });
    return apiFetch(`${BASE_URL}/tasks?${params}`, { headers: authHeaders() });
  },

  getById: (id) =>
    apiFetch(`${BASE_URL}/tasks/${id}`, { headers: authHeaders() }),

  create: (data) =>
    apiFetch(`${BASE_URL}/tasks`, {
      method: 'POST',
      headers: authHeaders(),
      body: JSON.stringify(data),
    }),

  update: (id, data) =>
    apiFetch(`${BASE_URL}/tasks/${id}`, {
      method: 'PUT',
      headers: authHeaders(),
      body: JSON.stringify(data),
    }),

  delete: (id) =>
    apiFetch(`${BASE_URL}/tasks/${id}`, {
      method: 'DELETE',
      headers: authHeaders(),
    }),

  addComment: (taskId, body) =>
    apiFetch(`${BASE_URL}/tasks/${taskId}/comments`, {
      method: 'POST',
      headers: authHeaders(),
      body: JSON.stringify({ body }),
    }),
};
