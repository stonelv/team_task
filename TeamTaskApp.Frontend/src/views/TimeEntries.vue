<template>
  <div class="time-entries">
    <div class="flex justify-between items-center mb-2">
      <h1>工时记录</h1>
      <div class="action-buttons">
        <button @click="showStats = true" class="btn btn-secondary">
          📊 统计
        </button>
        <button @click="showStartTimerModal = true" class="btn btn-success" v-if="!activeTimer">
          ⏱️ 开始计时
        </button>
        <button @click="showCreateModal = true" class="btn btn-primary">
          + 添加工时
        </button>
      </div>
    </div>

    <div class="timer-section" v-if="activeTimer">
      <div class="timer-card">
        <div class="timer-info">
          <h3>⏱️ 正在计时</h3>
          <p class="project-name">{{ activeTimer.projectName }}</p>
          <p v-if="activeTimer.taskTitle" class="task-name">任务: {{ activeTimer.taskTitle }}</p>
          <p class="timer-display">{{ formatDuration(elapsedTime) }}</p>
        </div>
        <button @click="endTimer" class="btn btn-danger">
          结束计时
        </button>
      </div>
    </div>

    <div class="filter-section">
      <div class="filter-row">
        <select v-model="filters.projectId" @change="loadTimeEntries" class="form-control">
          <option value="">全部项目</option>
          <option v-for="project in projects" :key="project.id" :value="project.id">
            {{ project.name }}
          </option>
        </select>
        <select v-model="filters.userId" @change="loadTimeEntries" class="form-control">
          <option value="">全部成员</option>
          <option v-for="member in members" :key="member.id" :value="member.id">
            {{ member.username }}
          </option>
        </select>
        <input v-model="filters.startDate" @change="loadTimeEntries" type="date" class="form-control" placeholder="开始日期" />
        <input v-model="filters.endDate" @change="loadTimeEntries" type="date" class="form-control" placeholder="结束日期" />
      </div>
    </div>

    <div class="time-entries-list">
      <div v-if="loading" class="loading">加载中...</div>
      <div v-else-if="timeEntries.length === 0" class="empty-state">
        暂无工时记录
      </div>
      <div v-else>
        <div v-for="entry in timeEntries" :key="entry.id" class="time-entry-card">
          <div class="time-entry-header">
            <div class="time-entry-title">
              <span class="project-badge">{{ entry.projectName }}</span>
              <span v-if="entry.taskTitle" class="task-badge">{{ entry.taskTitle }}</span>
            </div>
            <div class="time-entry-actions">
              <button @click="editTimeEntry(entry)" class="btn btn-sm btn-secondary">编辑</button>
              <button @click="deleteTimeEntry(entry.id)" class="btn btn-sm btn-danger">删除</button>
            </div>
          </div>
          <div class="time-entry-body">
            <div class="time-info">
              <span>👤 {{ entry.username }}</span>
              <span>📅 {{ formatDate(entry.startTime) }}</span>
              <span>⏰ {{ formatTime(entry.startTime) }} - {{ formatTime(entry.endTime) }}</span>
              <span class="duration">⏱️ {{ formatDuration(entry.duration) }}</span>
            </div>
            <p v-if="entry.description" class="description">{{ entry.description }}</p>
          </div>
        </div>
      </div>
    </div>

    <div class="pagination" v-if="totalPages > 1">
      <button @click="prevPage" :disabled="filters.page <= 1" class="btn">上一页</button>
      <span>第 {{ filters.page }} 页，共 {{ totalPages }} 页</span>
      <button @click="nextPage" :disabled="filters.page >= totalPages" class="btn">下一页</button>
    </div>

    <div v-if="showCreateModal" class="modal-overlay" @click="showCreateModal = false">
      <div class="modal" @click.stop>
        <h2>{{ editingEntry ? '编辑工时' : '添加工时' }}</h2>
        <form @submit.prevent="handleSubmit">
          <div class="form-group">
            <label>项目 *</label>
            <select v-model="formData.projectId" required class="form-control">
              <option value="">请选择项目</option>
              <option v-for="project in projects" :key="project.id" :value="project.id">
                {{ project.name }}
              </option>
            </select>
          </div>
          <div class="form-group">
            <label>任务</label>
            <select v-model="formData.taskId" class="form-control">
              <option value="">无任务</option>
              <option v-for="task in tasks" :key="task.id" :value="task.id">
                {{ task.title }}
              </option>
            </select>
          </div>
          <div class="form-row">
            <div class="form-group">
              <label>开始时间 *</label>
              <input v-model="formData.startTime" type="datetime-local" required class="form-control" />
            </div>
            <div class="form-group">
              <label>结束时间 *</label>
              <input v-model="formData.endTime" type="datetime-local" required class="form-control" />
            </div>
          </div>
          <div class="form-group">
            <label>备注</label>
            <textarea v-model="formData.description" rows="3" class="form-control"></textarea>
          </div>
          <div class="modal-actions">
            <button type="button" @click="showCreateModal = false" class="btn">取消</button>
            <button type="submit" class="btn btn-primary">{{ editingEntry ? '保存' : '创建' }}</button>
          </div>
        </form>
      </div>
    </div>

    <div v-if="showStartTimerModal" class="modal-overlay" @click="showStartTimerModal = false">
      <div class="modal" @click.stop>
        <h2>开始计时</h2>
        <form @submit.prevent="startTimer">
          <div class="form-group">
            <label>项目 *</label>
            <select v-model="timerFormData.projectId" required class="form-control">
              <option value="">请选择项目</option>
              <option v-for="project in projects" :key="project.id" :value="project.id">
                {{ project.name }}
              </option>
            </select>
          </div>
          <div class="form-group">
            <label>任务</label>
            <select v-model="timerFormData.taskId" class="form-control">
              <option value="">无任务</option>
              <option v-for="task in tasks" :key="task.id" :value="task.id">
                {{ task.title }}
              </option>
            </select>
          </div>
          <div class="form-group">
            <label>备注</label>
            <textarea v-model="timerFormData.description" rows="3" class="form-control"></textarea>
          </div>
          <div class="modal-actions">
            <button type="button" @click="showStartTimerModal = false" class="btn">取消</button>
            <button type="submit" class="btn btn-success">开始计时</button>
          </div>
        </form>
      </div>
    </div>

    <div v-if="showStats" class="modal-overlay" @click="showStats = false">
      <div class="modal large-modal" @click.stop>
        <div class="flex justify-between items-center mb-2">
          <h2>工时统计</h2>
          <button @click="exportCsv" class="btn btn-primary">导出 CSV</button>
        </div>
        <div class="stats-tabs">
          <button @click="statsTab = 'daily'" :class="{ active: statsTab === 'daily' }" class="btn">
            按天统计
          </button>
          <button @click="statsTab = 'member'" :class="{ active: statsTab === 'member' }" class="btn">
            按成员统计
          </button>
        </div>
        <div v-if="loadingStats" class="loading">加载中...</div>
        <div v-else-if="dailySummary.length === 0 && statsTab === 'daily'" class="empty-state">
          暂无数据
        </div>
        <div v-else-if="memberSummary.length === 0 && statsTab === 'member'" class="empty-state">
          暂无数据
        </div>
        <div v-else class="stats-content">
          <table v-if="statsTab === 'daily'" class="stats-table">
            <thead>
              <tr>
                <th>日期</th>
                <th>总工时</th>
                <th>记录数</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="item in dailySummary" :key="item.date">
                <td>{{ item.date }}</td>
                <td>{{ formatDuration(item.totalHours) }}</td>
                <td>{{ item.entryCount }}</td>
              </tr>
            </tbody>
          </table>
          <table v-if="statsTab === 'member'" class="stats-table">
            <thead>
              <tr>
                <th>成员</th>
                <th>总工时</th>
                <th>记录数</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="item in memberSummary" :key="item.userId">
                <td>{{ item.username }}</td>
                <td>{{ formatDuration(item.totalHours) }}</td>
                <td>{{ item.entryCount }}</td>
              </tr>
            </tbody>
          </table>
        </div>
        <div class="modal-actions">
          <button @click="showStats = false" class="btn">关闭</button>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted, computed, watch } from 'vue'
import { useAuthStore } from '../stores/auth'
import { timeEntryApi, projectApi, taskApi } from '../api'

const authStore = useAuthStore()

const timeEntries = ref([])
const projects = ref([])
const tasks = ref([])
const members = ref([])
const loading = ref(false)
const loadingStats = ref(false)
const showCreateModal = ref(false)
const showStartTimerModal = ref(false)
const showStats = ref(false)
const editingEntry = ref(null)
const statsTab = ref('daily')
const dailySummary = ref([])
const memberSummary = ref([])
const activeTimer = ref(null)
const elapsedTime = ref(0)
let timerInterval = null

const filters = ref({
  projectId: '',
  userId: '',
  startDate: '',
  endDate: '',
  page: 1,
  pageSize: 10
})

const totalPages = ref(1)

const formData = ref({
  projectId: '',
  taskId: '',
  startTime: '',
  endTime: '',
  description: ''
})

const timerFormData = ref({
  projectId: '',
  taskId: '',
  description: ''
})

const loadProjects = async () => {
  try {
    const response = await projectApi.getProjects()
    projects.value = response.data
  } catch (error) {
    console.error('Failed to load projects:', error)
  }
}

const loadTasks = async (projectId) => {
  if (!projectId) {
    tasks.value = []
    return
  }
  try {
    const response = await taskApi.getTasks(projectId)
    tasks.value = response.data
  } catch (error) {
    console.error('Failed to load tasks:', error)
  }
}

const loadMembers = async () => {
  const uniqueMembers = new Map()
  projects.value.forEach(project => {
    if (project.members) {
      project.members.forEach(member => {
        if (!uniqueMembers.has(member.userId)) {
          uniqueMembers.set(member.userId, {
            id: member.userId,
            username: member.userName || member.username
          })
        }
      })
    }
  })
  members.value = Array.from(uniqueMembers.values())
}

const loadTimeEntries = async () => {
  loading.value = true
  try {
    const params = {
      ...filters.value,
      projectId: filters.value.projectId || undefined,
      userId: filters.value.userId || undefined,
      startDate: filters.value.startDate || undefined,
      endDate: filters.value.endDate || undefined
    }
    const response = await timeEntryApi.getTimeEntries(params)
    timeEntries.value = Array.isArray(response.data) ? response.data : []
    const totalCount = parseInt(response.headers['x-total-count'] || response.headers['X-Total-Count'] || '0')
    totalPages.value = Math.ceil(totalCount / filters.value.pageSize)
  } catch (error) {
    console.error('Failed to load time entries:', error)
    timeEntries.value = []
  } finally {
    loading.value = false
  }
}

const loadActiveTimer = async () => {
  try {
    const response = await timeEntryApi.getTimeEntries({ page: 1, pageSize: 10 })
    const entries = Array.isArray(response.data) ? response.data : []
    const active = entries.find(entry => !entry.endTime)
    if (active) {
      activeTimer.value = active
      startTimerDisplay()
    }
  } catch (error) {
    console.error('Failed to load active timer:', error)
  }
}

const startTimerDisplay = () => {
  if (timerInterval) clearInterval(timerInterval)
  updateElapsedTime()
  timerInterval = setInterval(updateElapsedTime, 1000)
}

const updateElapsedTime = () => {
  if (activeTimer.value) {
    const startTime = new Date(activeTimer.value.startTime)
    const now = new Date()
    elapsedTime.value = Math.floor((now - startTime) / 1000)
  }
}

const endTimer = async () => {
  if (!activeTimer.value) return
  try {
    await timeEntryApi.endTimer(activeTimer.value.id)
    clearInterval(timerInterval)
    activeTimer.value = null
    elapsedTime.value = 0
    loadTimeEntries()
  } catch (error) {
    console.error('Failed to end timer:', error)
    alert('结束计时失败')
  }
}

const startTimer = async () => {
  if (!timerFormData.value.projectId) {
    alert('请选择项目')
    return
  }
  try {
    const response = await timeEntryApi.startTimer({
      projectId: parseInt(timerFormData.value.projectId),
      taskId: timerFormData.value.taskId ? parseInt(timerFormData.value.taskId) : null,
      description: timerFormData.value.description
    })
    showStartTimerModal.value = false
    activeTimer.value = response.data
    startTimerDisplay()
    loadTimeEntries()
  } catch (error) {
    console.error('Failed to start timer:', error)
    alert('开始计时失败')
  }
}

const editTimeEntry = (entry) => {
  editingEntry.value = entry
  formData.value = {
    projectId: entry.projectId,
    taskId: entry.taskId || '',
    startTime: formatDateTimeLocal(entry.startTime),
    endTime: formatDateTimeLocal(entry.endTime),
    description: entry.description || ''
  }
  loadTasks(entry.projectId)
  showCreateModal.value = true
}

const deleteTimeEntry = async (id) => {
  if (!confirm('确定要删除这条工时记录吗？')) return
  try {
    await timeEntryApi.deleteTimeEntry(id)
    loadTimeEntries()
  } catch (error) {
    console.error('Failed to delete time entry:', error)
    alert('删除失败')
  }
}

const handleSubmit = async () => {
  try {
    if (editingEntry.value) {
      await timeEntryApi.updateTimeEntry(editingEntry.value.id, formData.value)
    } else {
      await timeEntryApi.createTimeEntry(formData.value)
    }
    showCreateModal.value = false
    resetForm()
    loadTimeEntries()
  } catch (error) {
    console.error('Failed to save time entry:', error)
    alert('保存失败')
  }
}

const resetForm = () => {
  editingEntry.value = null
  formData.value = {
    projectId: '',
    taskId: '',
    startTime: '',
    endTime: '',
    description: ''
  }
  tasks.value = []
}

const loadSummary = async () => {
  if (!filters.value.projectId) {
    alert('请先选择一个项目')
    return
  }
  loadingStats.value = true
  try {
    const params = {
      projectId: filters.value.projectId,
      startDate: filters.value.startDate || undefined,
      endDate: filters.value.endDate || undefined
    }
    const response = await timeEntryApi.getSummary(params)
    dailySummary.value = response.data.byDate || []
    memberSummary.value = response.data.byUser || []
  } catch (error) {
    console.error('Failed to load summary:', error)
  } finally {
    loadingStats.value = false
  }
}

const exportCsv = async () => {
  if (!filters.value.projectId) {
    alert('请先选择一个项目')
    return
  }
  try {
    const params = {
      projectId: filters.value.projectId,
      startDate: filters.value.startDate || undefined,
      endDate: filters.value.endDate || undefined
    }
    const response = await timeEntryApi.exportCsv(params)
    const blob = new Blob([response.data], { type: 'text/csv' })
    const url = window.URL.createObjectURL(blob)
    const a = document.createElement('a')
    a.href = url
    a.download = `time-entries-${new Date().toISOString().split('T')[0]}.csv`
    a.click()
    window.URL.revokeObjectURL(url)
  } catch (error) {
    console.error('Failed to export CSV:', error)
    alert('导出失败')
  }
}

const prevPage = () => {
  if (filters.value.page > 1) {
    filters.value.page--
    loadTimeEntries()
  }
}

const nextPage = () => {
  if (filters.value.page < totalPages.value) {
    filters.value.page++
    loadTimeEntries()
  }
}

const formatDate = (dateStr) => {
  if (!dateStr) return ''
  const date = new Date(dateStr)
  return date.toLocaleDateString('zh-CN')
}

const formatTime = (dateStr) => {
  if (!dateStr) return ''
  const date = new Date(dateStr)
  return date.toLocaleTimeString('zh-CN', { hour: '2-digit', minute: '2-digit' })
}

const formatDateTimeLocal = (dateStr) => {
  if (!dateStr) return ''
  const date = new Date(dateStr)
  const year = date.getFullYear()
  const month = String(date.getMonth() + 1).padStart(2, '0')
  const day = String(date.getDate()).padStart(2, '0')
  const hours = String(date.getHours()).padStart(2, '0')
  const minutes = String(date.getMinutes()).padStart(2, '0')
  return `${year}-${month}-${day}T${hours}:${minutes}`
}

const formatDuration = (duration) => {
  if (typeof duration === 'number') {
    const hours = Math.floor(duration / 3600)
    const minutes = Math.floor((duration % 3600) / 60)
    return `${hours}小时${minutes}分钟`
  }
  if (!duration) return '0小时0分钟'
  if (typeof duration === 'object' && duration.ticks !== undefined) {
    const totalSeconds = duration.ticks / 10000000
    const hours = Math.floor(totalSeconds / 3600)
    const minutes = Math.floor((totalSeconds % 3600) / 60)
    return `${hours}小时${minutes}分钟`
  }
  if (typeof duration === 'string') {
    const parts = duration.split(':')
    const hours = parseInt(parts[0])
    const minutes = parseInt(parts[1])
    return `${hours}小时${minutes}分钟`
  }
  return '0小时0分钟'
}

watch(() => formData.value.projectId, (newProjectId) => {
  loadTasks(newProjectId)
})

watch(() => showStats.value, (newVal) => {
  if (newVal) {
    loadSummary()
  }
})

watch(statsTab, (newTab) => {
  if (dailySummary.value.length === 0 && memberSummary.value.length === 0) {
    loadSummary()
  }
})

onMounted(async () => {
  await loadProjects()
  await loadMembers()
  await loadTimeEntries()
  await loadActiveTimer()
})
</script>

<style scoped>
.action-buttons {
  display: flex;
  gap: 0.5rem;
}

.timer-section {
  margin-bottom: 1.5rem;
}

.timer-card {
  background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
  color: white;
  padding: 1.5rem;
  border-radius: 12px;
  display: flex;
  justify-content: space-between;
  align-items: center;
  box-shadow: 0 4px 6px rgba(0, 0, 0, 0.1);
}

.timer-info h3 {
  margin: 0 0 0.5rem 0;
  font-size: 1.2rem;
}

.project-name {
  font-size: 1.1rem;
  margin: 0.25rem 0;
  font-weight: 500;
}

.task-name {
  font-size: 0.9rem;
  margin: 0.25rem 0;
  opacity: 0.9;
}

.timer-display {
  font-size: 2rem;
  font-weight: bold;
  margin-top: 0.5rem;
  font-family: monospace;
}

.filter-section {
  background: #f8f9fa;
  padding: 1rem;
  border-radius: 8px;
  margin-bottom: 1.5rem;
}

.filter-row {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
  gap: 1rem;
}

.time-entries-list {
  display: flex;
  flex-direction: column;
  gap: 1rem;
}

.time-entry-card {
  background: white;
  border: 1px solid #e9ecef;
  border-radius: 8px;
  padding: 1rem;
  transition: box-shadow 0.2s;
}

.time-entry-card:hover {
  box-shadow: 0 2px 8px rgba(0, 0, 0, 0.1);
}

.time-entry-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 0.75rem;
  padding-bottom: 0.75rem;
  border-bottom: 1px solid #e9ecef;
}

.time-entry-title {
  display: flex;
  gap: 0.5rem;
  align-items: center;
}

.project-badge {
  background: #e3f2fd;
  color: #1976d2;
  padding: 0.25rem 0.75rem;
  border-radius: 20px;
  font-size: 0.85rem;
  font-weight: 500;
}

.task-badge {
  background: #f3e5f5;
  color: #7b1fa2;
  padding: 0.25rem 0.75rem;
  border-radius: 20px;
  font-size: 0.85rem;
}

.time-entry-actions {
  display: flex;
  gap: 0.5rem;
}

.time-entry-body {
  display: flex;
  flex-direction: column;
  gap: 0.5rem;
}

.time-info {
  display: flex;
  gap: 1.5rem;
  color: #6c757d;
  font-size: 0.9rem;
  flex-wrap: wrap;
}

.duration {
  font-weight: 600;
  color: #28a745;
}

.description {
  color: #495057;
  margin: 0.5rem 0 0 0;
  padding: 0.5rem;
  background: #f8f9fa;
  border-radius: 4px;
}

.pagination {
  display: flex;
  justify-content: center;
  align-items: center;
  gap: 1rem;
  margin-top: 1.5rem;
}

.stats-tabs {
  display: flex;
  gap: 0.5rem;
  margin-bottom: 1rem;
}

.stats-tabs .btn {
  flex: 1;
}

.stats-tabs .btn.active {
  background: #667eea;
  color: white;
}

.stats-content {
  max-height: 400px;
  overflow-y: auto;
}

.stats-table {
  width: 100%;
  border-collapse: collapse;
}

.stats-table th,
.stats-table td {
  padding: 0.75rem;
  text-align: left;
  border-bottom: 1px solid #e9ecef;
}

.stats-table th {
  background: #f8f9fa;
  font-weight: 600;
}

.large-modal {
  max-width: 800px !important;
}

.form-row {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 1rem;
}

.loading,
.empty-state {
  text-align: center;
  padding: 2rem;
  color: #6c757d;
}

.btn-sm {
  padding: 0.25rem 0.5rem;
  font-size: 0.85rem;
}

.modal-overlay {
  position: fixed;
  top: 0;
  left: 0;
  right: 0;
  bottom: 0;
  background-color: rgba(0, 0, 0, 0.5);
  display: flex;
  justify-content: center;
  align-items: center;
  z-index: 1000;
}

.modal {
  background-color: white;
  padding: 2rem;
  border-radius: 8px;
  width: 100%;
  max-width: 600px;
  max-height: 90vh;
  overflow-y: auto;
}

.modal h2 {
  margin-bottom: 1.5rem;
}

.modal-actions {
  display: flex;
  justify-content: flex-end;
  gap: 1rem;
  margin-top: 1.5rem;
}

.form-group {
  margin-bottom: 1rem;
}

.form-group label {
  display: block;
  margin-bottom: 0.5rem;
  font-weight: 500;
}

.form-control {
  width: 100%;
  padding: 0.5rem;
  border: 1px solid #ddd;
  border-radius: 4px;
  font-size: 1rem;
}

.btn {
  padding: 0.5rem 1rem;
  border: none;
  border-radius: 4px;
  cursor: pointer;
  font-size: 1rem;
  transition: background-color 0.2s;
}

.btn-primary {
  background-color: #007bff;
  color: white;
}

.btn-primary:hover {
  background-color: #0056b3;
}

.btn-secondary {
  background-color: #6c757d;
  color: white;
}

.btn-secondary:hover {
  background-color: #5a6268;
}

.btn-danger {
  background-color: #dc3545;
  color: white;
}

.btn-danger:hover {
  background-color: #c82333;
}

.flex {
  display: flex;
}

.justify-between {
  justify-content: space-between;
}

.items-center {
  align-items: center;
}

.mb-2 {
  margin-bottom: 0.5rem;
}
</style>
