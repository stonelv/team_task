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

// 工时相关 API
export const timeEntryApi = {
  // 创建工时记录
  createTimeEntry: (data) => api.post('/api/time-entries', data),
  
  // 更新工时记录
  updateTimeEntry: (id, data) => api.put(`/api/time-entries/${id}`, data),
  
  // 删除工时记录
  deleteTimeEntry: (id) => api.delete(`/api/time-entries/${id}`),
  
  // 获取单个工时记录
  getTimeEntry: (id) => api.get(`/api/time-entries/${id}`),
  
  // 获取工时列表（支持分页和筛选）
  getTimeEntries: (params) => api.get('/api/time-entries', { params }),
  
  // 开始计时
  startTimer: (data) => api.post('/api/time-entries/start-timer', data),
  
  // 结束计时
  endTimer: (data) => api.post('/api/time-entries/end-timer', data),
  
  // 获取当前活动计时器
  getActiveTimer: () => api.get('/api/time-entries/active-timer'),
  
  // 获取每日汇总
  getDailySummary: (params) => api.get('/api/time-entries/daily-summary', { params }),
  
  // 获取成员汇总
  getMemberSummary: (projectId, params) => api.get(`/api/time-entries/member-summary/${projectId}`, { params }),
  
  // 导出 CSV
  exportToCsv: (params) => api.get('/api/time-entries/export', { 
    params,
    responseType: 'blob'
  })
}

export default api
