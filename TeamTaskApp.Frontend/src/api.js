import axios from 'axios'
import { useAuthStore } from './stores/auth'

const api = axios.create({
  baseURL: '/api',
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

export const logApi = {
  getTaskLogs: async (taskId, page = 1, pageSize = 20) => {
    const response = await api.get(`/logs/task/${taskId}`, {
      params: { page, pageSize }
    })
    return response.data
  },
  getAllLogs: async (params = {}) => {
    const response = await api.get('/logs', { params })
    return response.data
  }
}

export default api
