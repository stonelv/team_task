<template>
  <div class="time-entries">
    <h2>工时记录</h2>
    
    <!-- 计时器区域 -->
    <div v-if="activeTimer" class="timer-section">
      <div class="active-timer">
        <h3>正在计时</h3>
        <div class="timer-info">
          <p><strong>项目:</strong> {{ activeTimer.projectName }}</p>
          <p v-if="activeTimer.taskTitle"><strong>任务:</strong> {{ activeTimer.taskTitle }}</p>
          <p><strong>开始时间:</strong> {{ formatTime(activeTimer.startTime) }}</p>
          <p><strong>已用时:</strong> {{ formatDuration(elapsedTime) }}</p>
        </div>
        <div class="timer-actions">
          <button class="btn btn-danger" @click="endTimer">结束计时</button>
        </div>
      </div>
    </div>
    
    <!-- 筛选区域 -->
    <div class="filter-section">
      <div class="filter-row">
        <div class="filter-item">
          <label>项目</label>
          <select v-model="filters.projectId" @change="loadTimeEntries">
            <option value="">全部项目</option>
            <option v-for="project in userProjects" :key="project.id" :value="project.id">
              {{ project.name }}
            </option>
          </select>
        </div>
        
        <div class="filter-item">
          <label>成员</label>
          <select v-model="filters.userId" @change="loadTimeEntries">
            <option value="">全部成员</option>
            <option v-for="member in projectMembers" :key="member.id" :value="member.id">
              {{ member.username }}
            </option>
          </select>
        </div>
        
        <div class="filter-item">
          <label>开始日期</label>
          <input type="date" v-model="filters.startDate" @change="loadTimeEntries">
        </div>
        
        <div class="filter-item">
          <label>结束日期</label>
          <input type="date" v-model="filters.endDate" @change="loadTimeEntries">
        </div>
        
        <div class="filter-item">
          <button class="btn btn-primary" @click="showCreateModal = true">
            新建工时
          </button>
          <button class="btn btn-success" @click="showTimerModal = true">
            开始计时
          </button>
          <button class="btn btn-secondary" @click="exportToCsv">
            导出 CSV
          </button>
        </div>
      </div>
    </div>
    
    <!-- 工时列表 -->
    <div class="time-entry-list">
      <table class="data-table">
        <thead>
          <tr>
            <th>项目</th>
            <th>任务</th>
            <th>成员</th>
            <th>开始时间</th>
            <th>结束时间</th>
            <th>时长</th>
            <th>备注</th>
            <th>操作</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="entry in timeEntries" :key="entry.id">
            <td>{{ entry.projectName }}</td>
            <td>{{ entry.taskTitle || '-' }}</td>
            <td>{{ entry.userName }}</td>
            <td>{{ formatDateTime(entry.startTime) }}</td>
            <td>{{ formatDateTime(entry.endTime) }}</td>
            <td>{{ formatDuration(entry.durationMinutes) }}</td>
            <td>{{ entry.description || '-' }}</td>
            <td>
              <button class="btn btn-sm btn-primary" @click="editTimeEntry(entry)">
                编辑
              </button>
              <button class="btn btn-sm btn-danger" @click="deleteTimeEntry(entry)">
                删除
              </button>
            </td>
          </tr>
          <tr v-if="timeEntries.length === 0">
            <td colspan="8" class="text-center">暂无工时记录</td>
          </tr>
        </tbody>
      </table>
      
      <!-- 分页 -->
      <div class="pagination" v-if="pagination.totalPages > 1">
        <button @click="goToPage(pagination.pageNumber - 1)" :disabled="pagination.pageNumber <= 1">
          上一页
        </button>
        <span>第 {{ pagination.pageNumber }} 页 / 共 {{ pagination.totalPages }} 页</span>
        <button @click="goToPage(pagination.pageNumber + 1)" :disabled="pagination.pageNumber >= pagination.totalPages">
          下一页
        </button>
      </div>
    </div>
    
    <!-- 新建工时弹窗 -->
    <div v-if="showCreateModal" class="modal-overlay" @click.self="showCreateModal = false">
      <div class="modal">
        <div class="modal-header">
          <h3>新建工时记录</h3>
          <button class="btn btn-close" @click="showCreateModal = false">&times;</button>
        </div>
        <div class="modal-body">
          <div class="form-group">
            <label>项目 *</label>
            <select v-model="createForm.projectId" required>
              <option value="">请选择项目</option>
              <option v-for="project in userProjects" :key="project.id" :value="project.id">
                {{ project.name }}
              </option>
            </select>
          </div>
          
          <div class="form-group">
            <label>任务</label>
            <select v-model="createForm.taskId">
              <option value="">请选择任务（可选）</option>
              <option v-for="task in projectTasks" :key="task.id" :value="task.id">
                {{ task.title }}
              </option>
            </select>
          </div>
          
          <div class="form-group">
            <label>开始时间 *</label>
            <input type="datetime-local" v-model="createForm.startTime" required>
          </div>
          
          <div class="form-group">
            <label>结束时间</label>
            <input type="datetime-local" v-model="createForm.endTime">
          </div>
          
          <div class="form-group">
            <label>备注</label>
            <textarea v-model="createForm.description" rows="3"></textarea>
          </div>
        </div>
        <div class="modal-footer">
          <button class="btn btn-secondary" @click="showCreateModal = false">取消</button>
          <button class="btn btn-primary" @click="createTimeEntry" :disabled="!createForm.projectId || !createForm.startTime">
            保存
          </button>
        </div>
      </div>
    </div>
    
    <!-- 开始计时弹窗 -->
    <div v-if="showTimerModal" class="modal-overlay" @click.self="showTimerModal = false">
      <div class="modal">
        <div class="modal-header">
          <h3>开始计时</h3>
          <button class="btn btn-close" @click="showTimerModal = false">&times;</button>
        </div>
        <div class="modal-body">
          <div class="form-group">
            <label>项目 *</label>
            <select v-model="timerForm.projectId" required>
              <option value="">请选择项目</option>
              <option v-for="project in userProjects" :key="project.id" :value="project.id">
                {{ project.name }}
              </option>
            </select>
          </div>
          
          <div class="form-group">
            <label>任务</label>
            <select v-model="timerForm.taskId">
              <option value="">请选择任务（可选）</option>
              <option v-for="task in projectTasks" :key="task.id" :value="task.id">
                {{ task.title }}
              </option>
            </select>
          </div>
          
          <div class="form-group">
            <label>备注</label>
            <textarea v-model="timerForm.description" rows="3"></textarea>
          </div>
        </div>
        <div class="modal-footer">
          <button class="btn btn-secondary" @click="showTimerModal = false">取消</button>
          <button class="btn btn-primary" @click="startTimer" :disabled="!timerForm.projectId">
            开始
          </button>
        </div>
      </div>
    </div>
    
    <!-- 编辑工时弹窗 -->
    <div v-if="showEditModal" class="modal-overlay" @click.self="showEditModal = false">
      <div class="modal">
        <div class="modal-header">
          <h3>编辑工时记录</h3>
          <button class="btn btn-close" @click="showEditModal = false">&times;</button>
        </div>
        <div class="modal-body">
          <div class="form-group">
            <label>任务</label>
            <select v-model="editForm.taskId">
              <option value="">请选择任务（可选）</option>
              <option v-for="task in projectTasks" :key="task.id" :value="task.id">
                {{ task.title }}
              </option>
            </select>
          </div>
          
          <div class="form-group">
            <label>开始时间</label>
            <input type="datetime-local" v-model="editForm.startTime">
          </div>
          
          <div class="form-group">
            <label>结束时间</label>
            <input type="datetime-local" v-model="editForm.endTime">
          </div>
          
          <div class="form-group">
            <label>备注</label>
            <textarea v-model="editForm.description" rows="3"></textarea>
          </div>
        </div>
        <div class="modal-footer">
          <button class="btn btn-secondary" @click="showEditModal = false">取消</button>
          <button class="btn btn-primary" @click="updateTimeEntry">
            保存
          </button>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted, computed } from 'vue'
import { timeEntryApi } from '../api'
import api from '../api'
import { useAuthStore } from '../stores/auth'

const authStore = useAuthStore()

const timeEntries = ref([])
const userProjects = ref([])
const projectTasks = ref([])
const projectMembers = ref([])
const activeTimer = ref(null)
const elapsedTime = ref(0)
let timerInterval = null

const pagination = ref({
  pageNumber: 1,
  pageSize: 20,
  totalCount: 0,
  totalPages: 0
})

const filters = ref({
  projectId: '',
  userId: '',
  startDate: '',
  endDate: ''
})

const showCreateModal = ref(false)
const showTimerModal = ref(false)
const showEditModal = ref(false)

const createForm = ref({
  projectId: '',
  taskId: '',
  startTime: '',
  endTime: '',
  description: ''
})

const timerForm = ref({
  projectId: '',
  taskId: '',
  description: ''
})

const editForm = ref({
  id: null,
  taskId: '',
  startTime: '',
  endTime: '',
  description: ''
})

const loadUserProjects = async () => {
  try {
    const response = await api.get('/api/projects')
    userProjects.value = response.data
  } catch (error) {
    console.error('加载项目失败:', error)
  }
}

const loadProjectTasks = async (projectId) => {
  if (!projectId) {
    projectTasks.value = []
    return
  }
  try {
    const response = await api.get(`/api/projects/${projectId}/tasks`)
    projectTasks.value = response.data
  } catch (error) {
    console.error('加载任务失败:', error)
    projectTasks.value = []
  }
}

const loadProjectMembers = async (projectId) => {
  if (!projectId) {
    projectMembers.value = []
    return
  }
  try {
    const response = await api.get(`/api/projects/${projectId}/members`)
    projectMembers.value = response.data
  } catch (error) {
    console.error('加载成员失败:', error)
    projectMembers.value = []
  }
}

const loadTimeEntries = async () => {
  try {
    const params = {
      pageNumber: pagination.value.pageNumber,
      pageSize: pagination.value.pageSize,
      ...filters.value
    }
    
    // 过滤掉空值
    Object.keys(params).forEach(key => {
      if (params[key] === '' || params[key] === null) {
        delete params[key]
      }
    })
    
    const response = await timeEntryApi.getTimeEntries(params)
    timeEntries.value = response.data.items
    pagination.value.totalCount = response.data.totalCount
    pagination.value.totalPages = response.data.totalPages
  } catch (error) {
    console.error('加载工时记录失败:', error)
  }
}

const loadActiveTimer = async () => {
  try {
    const response = await timeEntryApi.getActiveTimer()
    activeTimer.value = response.data
    
    if (activeTimer.value) {
      // 启动计时器
      startTimerDisplay()
    }
  } catch (error) {
    if (error.response && error.response.status !== 404) {
      console.error('加载活动计时器失败:', error)
    }
    activeTimer.value = null
  }
}

const startTimerDisplay = () => {
  if (timerInterval) {
    clearInterval(timerInterval)
  }
  
  timerInterval = setInterval(() => {
    if (activeTimer.value && activeTimer.value.startTime) {
      const startTime = new Date(activeTimer.value.startTime)
      const now = new Date()
      elapsedTime.value = Math.floor((now - startTime) / 1000 / 60) // 分钟
    }
  }, 60000) // 每分钟更新一次
}

const startTimer = async () => {
  try {
    const response = await timeEntryApi.startTimer(timerForm.value)
    activeTimer.value = response.data
    startTimerDisplay()
    showTimerModal.value = false
    resetTimerForm()
  } catch (error) {
    console.error('开始计时失败:', error)
    alert('开始计时失败: ' + (error.response?.data || error.message))
  }
}

const endTimer = async () => {
  try {
    await timeEntryApi.endTimer({})
    activeTimer.value = null
    if (timerInterval) {
      clearInterval(timerInterval)
      timerInterval = null
    }
    elapsedTime.value = 0
    loadTimeEntries()
  } catch (error) {
    console.error('结束计时失败:', error)
    alert('结束计时失败: ' + (error.response?.data || error.message))
  }
}

const createTimeEntry = async () => {
  try {
    await timeEntryApi.createTimeEntry(createForm.value)
    showCreateModal.value = false
    resetCreateForm()
    loadTimeEntries()
  } catch (error) {
    console.error('创建工时记录失败:', error)
    alert('创建失败: ' + (error.response?.data || error.message))
  }
}

const editTimeEntry = (entry) => {
  editForm.value = {
    id: entry.id,
    taskId: entry.taskId || '',
    startTime: entry.startTime ? formatDateTimeLocal(entry.startTime) : '',
    endTime: entry.endTime ? formatDateTimeLocal(entry.endTime) : '',
    description: entry.description || ''
  }
  showEditModal.value = true
}

const updateTimeEntry = async () => {
  try {
    const data = {
      taskId: editForm.value.taskId || null,
      startTime: editForm.value.startTime || null,
      endTime: editForm.value.endTime || null,
      description: editForm.value.description
    }
    
    await timeEntryApi.updateTimeEntry(editForm.value.id, data)
    showEditModal.value = false
    loadTimeEntries()
  } catch (error) {
    console.error('更新工时记录失败:', error)
    alert('更新失败: ' + (error.response?.data || error.message))
  }
}

const deleteTimeEntry = async (entry) => {
  if (!confirm('确定要删除这条工时记录吗？')) {
    return
  }
  
  try {
    await timeEntryApi.deleteTimeEntry(entry.id)
    loadTimeEntries()
  } catch (error) {
    console.error('删除工时记录失败:', error)
    alert('删除失败: ' + (error.response?.data || error.message))
  }
}

const exportToCsv = async () => {
  try {
    const params = { ...filters.value }
    Object.keys(params).forEach(key => {
      if (params[key] === '' || params[key] === null) {
        delete params[key]
      }
    })
    
    const response = await timeEntryApi.exportToCsv(params)
    const blob = new Blob([response.data], { type: 'text/csv;charset=utf-8;' })
    const link = document.createElement('a')
    const url = URL.createObjectURL(blob)
    link.setAttribute('href', url)
    link.setAttribute('download', `time-entries-${new Date().toISOString().slice(0, 10)}.csv`)
    link.style.visibility = 'hidden'
    document.body.appendChild(link)
    link.click()
    document.body.removeChild(link)
  } catch (error) {
    console.error('导出失败:', error)
    alert('导出失败: ' + (error.response?.data || error.message))
  }
}

const goToPage = (page) => {
  if (page < 1 || page > pagination.value.totalPages) return
  pagination.value.pageNumber = page
  loadTimeEntries()
}

const formatTime = (dateStr) => {
  if (!dateStr) return '-'
  return new Date(dateStr).toLocaleTimeString()
}

const formatDateTime = (dateStr) => {
  if (!dateStr) return '-'
  return new Date(dateStr).toLocaleString()
}

const formatDateTimeLocal = (dateStr) => {
  if (!dateStr) return ''
  const date = new Date(dateStr)
  return date.toISOString().slice(0, 16)
}

const formatDuration = (minutes) => {
  if (!minutes) return '-'
  const hours = Math.floor(minutes / 60)
  const mins = minutes % 60
  return hours > 0 ? `${hours}小时${mins}分钟` : `${mins}分钟`
}

const resetCreateForm = () => {
  createForm.value = {
    projectId: '',
    taskId: '',
    startTime: '',
    endTime: '',
    description: ''
  }
}

const resetTimerForm = () => {
  timerForm.value = {
    projectId: '',
    taskId: '',
    description: ''
  }
}

// 监听项目变化，加载对应的任务和成员
const watchProjectChange = () => {
  if (createForm.value.projectId) {
    loadProjectTasks(createForm.value.projectId)
    loadProjectMembers(createForm.value.projectId)
  } else {
    projectTasks.value = []
    projectMembers.value = []
  }
}

const watchTimerProjectChange = () => {
  if (timerForm.value.projectId) {
    loadProjectTasks(timerForm.value.projectId)
  } else {
    projectTasks.value = []
  }
}

const watchFilterProjectChange = () => {
  if (filters.value.projectId) {
    loadProjectMembers(filters.value.projectId)
  } else {
    projectMembers.value = []
  }
}

onMounted(() => {
  loadUserProjects()
  loadTimeEntries()
  loadActiveTimer()
})

// 使用 Vue 3 的 watch 功能
import { watch } from 'vue'

watch(() => createForm.value.projectId, watchProjectChange)
watch(() => timerForm.value.projectId, watchTimerProjectChange)
watch(() => filters.value.projectId, watchFilterProjectChange)
</script>

<style scoped>
.time-entries {
  padding: 20px;
}

.timer-section {
  margin-bottom: 20px;
}

.active-timer {
  background: #fff3cd;
  border: 1px solid #ffeaa7;
  border-radius: 8px;
  padding: 20px;
  margin-bottom: 20px;
}

.active-timer h3 {
  color: #856404;
  margin-top: 0;
}

.timer-info p {
  margin: 10px 0;
}

.timer-actions {
  margin-top: 20px;
}

.filter-section {
  background: #f8f9fa;
  padding: 20px;
  border-radius: 8px;
  margin-bottom: 20px;
}

.filter-row {
  display: flex;
  gap: 15px;
  flex-wrap: wrap;
  align-items: flex-end;
}

.filter-item {
  flex: 1;
  min-width: 150px;
}

.filter-item label {
  display: block;
  margin-bottom: 5px;
  font-weight: bold;
}

.filter-item select,
.filter-item input {
  width: 100%;
  padding: 8px;
  border: 1px solid #ddd;
  border-radius: 4px;
}

.time-entry-list {
  background: white;
  border-radius: 8px;
  overflow: hidden;
  box-shadow: 0 2px 4px rgba(0,0,0,0.1);
}

.data-table {
  width: 100%;
  border-collapse: collapse;
}

.data-table th,
.data-table td {
  padding: 12px;
  text-align: left;
  border-bottom: 1px solid #eee;
}

.data-table th {
  background: #f8f9fa;
  font-weight: bold;
}

.data-table tr:hover {
  background: #f8f9fa;
}

.pagination {
  display: flex;
  justify-content: center;
  align-items: center;
  gap: 15px;
  padding: 20px;
}

.pagination button {
  padding: 8px 16px;
}

.text-center {
  text-align: center;
}

.modal-overlay {
  position: fixed;
  top: 0;
  left: 0;
  right: 0;
  bottom: 0;
  background: rgba(0, 0, 0, 0.5);
  display: flex;
  align-items: center;
  justify-content: center;
  z-index: 1000;
}

.modal {
  background: white;
  border-radius: 8px;
  width: 500px;
  max-width: 90%;
  max-height: 90vh;
  overflow-y: auto;
}

.modal-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 20px;
  border-bottom: 1px solid #eee;
}

.modal-header h3 {
  margin: 0;
}

.modal-body {
  padding: 20px;
}

.modal-footer {
  display: flex;
  justify-content: flex-end;
  gap: 10px;
  padding: 20px;
  border-top: 1px solid #eee;
}

.form-group {
  margin-bottom: 15px;
}

.form-group label {
  display: block;
  margin-bottom: 5px;
  font-weight: bold;
}

.form-group select,
.form-group input,
.form-group textarea {
  width: 100%;
  padding: 8px;
  border: 1px solid #ddd;
  border-radius: 4px;
}

.form-group textarea {
  resize: vertical;
}

.btn {
  padding: 8px 16px;
  border: none;
  border-radius: 4px;
  cursor: pointer;
  font-size: 14px;
}

.btn-primary {
  background: #007bff;
  color: white;
}

.btn-secondary {
  background: #6c757d;
  color: white;
}

.btn-danger {
  background: #dc3545;
  color: white;
}

.btn-success {
  background: #28a745;
  color: white;
}

.btn-sm {
  padding: 4px 8px;
  font-size: 12px;
}

.btn-close {
  background: none;
  border: none;
  font-size: 24px;
  cursor: pointer;
  color: #666;
}

.btn:disabled {
  opacity: 0.6;
  cursor: not-allowed;
}
</style>
