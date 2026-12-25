const BASE_URL = import.meta.env.VITE_API_BASE_URL || 'http://localhost:5000/api/v1';

export class ApiError extends Error {
  constructor(status, code, message, correlationId) {
    super(message);
    this.status = status;
    this.code = code;
    this.correlationId = correlationId;
  }
}

async function request(path, options = {}) {
  const token = localStorage.getItem('intellisched_token');
  const headers = {
    'Content-Type': 'application/json',
    ...(token ? { Authorization: `Bearer ${token}` } : {}),
    ...options.headers
  };

  const response = await fetch(`${BASE_URL}${path}`, { ...options, headers });
  if (response.status === 204) return null;

  const text = await response.text();
  const data = text ? JSON.parse(text) : null;

  if (!response.ok) {
    throw new ApiError(
      response.status,
      data?.code || 'HTTP_ERROR',
      data?.message || `Request failed with status ${response.status}`,
      data?.correlationId
    );
  }
  return data;
}

export const api = {
  login: (payload) => request('/auth/login', { method: 'POST', body: JSON.stringify(payload) }),
  register: (payload) => request('/auth/register', { method: 'POST', body: JSON.stringify(payload) }),

  getJobs: (params = '') => request(`/jobs${params ? `?${params}` : ''}`),
  createJob: (payload) => request('/jobs', { method: 'POST', body: JSON.stringify(payload) }),
  archiveJob: (id) => request(`/jobs/${id}`, { method: 'DELETE' }),

  getResources: () => request('/resources'),
  createResource: (payload) => request('/resources', { method: 'POST', body: JSON.stringify(payload) }),
  toggleMaintenance: (id, enabled) => request(`/resources/${id}/maintenance?enabled=${enabled}`, { method: 'PATCH' }),

  getSchedules: () => request('/schedules'),
  generateSchedule: (payload) => request('/schedules/generate', { method: 'POST', body: JSON.stringify(payload) }),
  publishSchedule: (id) => request(`/schedules/${id}/publish`, { method: 'POST' }),

  getExecutions: () => request('/executions'),
  startExecution: (id) => request(`/executions/${id}/start`, { method: 'POST' }),
  completeExecution: (id) => request(`/executions/${id}/complete`, { method: 'POST' }),
  retryExecution: (id) => request(`/executions/${id}/retry`, { method: 'POST' }),
  cancelExecution: (id) => request(`/executions/${id}/cancel`, { method: 'POST' }),

  getAnalytics: () => request('/analytics'),
  getAudit: (limit = 50) => request(`/analytics/audit?limit=${limit}`)
};
