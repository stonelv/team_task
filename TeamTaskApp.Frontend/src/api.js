import axios from 'axios'
import { useAuthStore } from './stores/auth'

const api = axios.create({
  baseURL: '',
  timeout: 10000
})

api.interceptors.request.use((config) => {
  const authStore = useAuthStore()
  if (authStore.token) {
    config.headers.Authorization = `Bearer ${authStore.token}`
  }
  return config
})

api.interceptors.response.use(
  (response) => response,
  (error) => {
    if (error.response && error.response.status === 401) {
      const authStore = useAuthStore()
      authStore.logout()
      window.location.href = '/login'
    }
    return Promise.reject(error)
  }
)

export const timeEntryApi = {
  startTimer: (data) => api.post('/api/timeentries/start', data),
  endTimer: (id) => api.post(`/api/timeentries/${id}/end`),
  getTimeEntries: (params) => api.get('/api/timeentries', { params }),
  getTimeEntry: (id) => api.get(`/api/timeentries/${id}`),
  createTimeEntry: (data) => api.post('/api/timeentries', data),
  updateTimeEntry: (id, data) => api.put(`/api/timeentries/${id}`, data),
  deleteTimeEntry: (id) => api.delete(`/api/timeentries/${id}`),
  getSummary: (params) => api.get('/api/timeentries/summary', { params }),
  exportCsv: (params) => api.get('/api/timeentries/export', { params, responseType: 'blob' })
}

export const projectApi = {
  getProjects: () => api.get('/api/projects'),
  getProject: (id) => api.get(`/api/projects/${id}`),
  createProject: (data) => api.post('/api/projects', data),
  updateProject: (id, data) => api.put(`/api/projects/${id}`, data),
  deleteProject: (id) => api.delete(`/api/projects/${id}`)
}

export const taskApi = {
  getTasks: (projectId) => api.get(`/api/projects/${projectId}/tasks`),
  getTask: (id) => api.get(`/api/tasks/${id}`),
  createTask: (projectId, data) => api.post(`/api/projects/${projectId}/tasks`, data),
  updateTask: (id, data) => api.put(`/api/tasks/${id}`, data),
  deleteTask: (id) => api.delete(`/api/tasks/${id}`)
}

export default api
