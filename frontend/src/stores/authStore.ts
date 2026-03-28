import { defineStore } from 'pinia'
import { ref } from 'vue'
import api from '../services/api'

interface User {
  id: string
  username: string
  email: string
}

export const useAuthStore = defineStore('auth', () => {
  const user = ref<User | null>(null)
  const token = ref<string | null>(localStorage.getItem('token'))

  const isAuthenticated = () => !!token.value

  const login = async (email: string, password: string) => {
    const response = await api.post('/api/auth/login', { email, password })
    token.value = response.data.token
    user.value = response.data.user
    localStorage.setItem('token', response.data.token)
    api.defaults.headers.common['Authorization'] = `Bearer ${response.data.token}`
  }

  const register = async (username: string, email: string, password: string) => {
    const response = await api.post('/api/auth/register', { username, email, password })
    token.value = response.data.token
    user.value = response.data.user
    localStorage.setItem('token', response.data.token)
    api.defaults.headers.common['Authorization'] = `Bearer ${response.data.token}`
  }

  const logout = () => {
    user.value = null
    token.value = null
    localStorage.removeItem('token')
    delete api.defaults.headers.common['Authorization']
  }

  return { user, token, isAuthenticated, login, register, logout }
})
