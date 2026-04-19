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

export const notificationApi = {
  getNotifications: (isRead = null, limit = 50) => {
    const params = new URLSearchParams()
    if (isRead !== null) params.append('isRead', isRead)
    params.append('limit', limit)
    return api.get(`/api/notifications?${params.toString()}`)
  },
  
  getUnreadCount: () => {
    return api.get('/api/notifications/unread-count')
  },
  
  markAsRead: (id) => {
    return api.put(`/api/notifications/${id}/mark-read`)
  },
  
  markAllAsRead: () => {
    return api.put('/api/notifications/mark-all-read')
  },
  
  deleteNotification: (id) => {
    return api.delete(`/api/notifications/${id}`)
  }
}

export default api
