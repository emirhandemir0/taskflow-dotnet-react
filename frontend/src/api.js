const API_BASE = import.meta.env.VITE_API_URL || '/api'

async function request(path, { method = 'GET', body, token } = {}) {
  const headers = { 'Content-Type': 'application/json' }
  if (token) {
    headers.Authorization = `Bearer ${token}`
  }

  const res = await fetch(`${API_BASE}${path}`, {
    method,
    headers,
    body: body ? JSON.stringify(body) : undefined,
  })

  if (res.status === 204) return null

  const text = await res.text()
  const data = text ? JSON.parse(text) : null

  if (!res.ok) {
    const msg = data?.message || data?.title || `İstek başarısız (${res.status})`
    throw new Error(msg)
  }

  return data
}

export const api = {
  login: (email, password) =>
    request('/auth/login', { method: 'POST', body: { email, password } }),
  register: (fullName, email, password) =>
    request('/auth/register', { method: 'POST', body: { fullName, email, password } }),

  getProjects: (token) => request('/projects', { token }),
  createProject: (token, name, description) =>
    request('/projects', { method: 'POST', body: { name, description }, token }),
  deleteProject: (token, id) =>
    request(`/projects/${id}`, { method: 'DELETE', token }),

  getTasks: (token, projectId) =>
    request(`/projects/${projectId}/tasks`, { token }),
  createTask: (token, projectId, payload) =>
    request(`/projects/${projectId}/tasks`, { method: 'POST', body: payload, token }),
  updateTask: (token, taskId, payload) =>
    request(`/tasks/${taskId}`, { method: 'PATCH', body: payload, token }),
  deleteTask: (token, taskId) =>
    request(`/tasks/${taskId}`, { method: 'DELETE', token }),
}
