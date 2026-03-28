<template>
  <div class="tasks-page">
    <div class="page-header">
      <h1>所有任务</h1>
    </div>

    <div class="filters">
      <div class="filter-group">
        <label>状态</label>
        <select v-model="filters.status" @change="loadTasks">
          <option value="">全部</option>
          <option value="Todo">待办</option>
          <option value="InProgress">进行中</option>
          <option value="Completed">已完成</option>
        </select>
      </div>
      <div class="filter-group">
        <label>优先级</label>
        <select v-model="filters.priority" @change="loadTasks">
          <option value="">全部</option>
          <option value="Low">低</option>
          <option value="Medium">中</option>
          <option value="High">高</option>
        </select>
      </div>
    </div>

    <div v-if="loading" class="loading">加载中...</div>
    <div v-else-if="tasks.length === 0" class="empty-state">暂无任务</div>
    <div v-else class="tasks-list">
      <div v-for="task in tasks" :key="task.id" class="task-item">
        <div class="task-info">
          <h3>{{ task.title }}</h3>
          <p>{{ task.description }}</p>
          <div class="task-meta">
            <span :class="['status-badge', task.status]">{{ getStatusText(task.status) }}</span>
            <span :class="['priority-badge', task.priority]">{{ getPriorityText(task.priority) }}</span>
            <span v-if="task.dueDate">截止: {{ formatDate(task.dueDate) }}</span>
            <span>项目: {{ task.projectName }}</span>
          </div>
        </div>
        <div class="task-actions">
          <button @click="editTask(task)" class="btn btn-small">编辑</button>
        </div>
      </div>
    </div>

    <div v-if="showEditModal" class="modal-overlay" @click="showEditModal = false">
      <div class="modal" @click.stop>
        <div class="modal-header">
          <h3>编辑任务</h3>
          <button @click="showEditModal = false" class="close-btn">&times;</button>
        </div>
        <div class="modal-body">
          <div class="form-group">
            <label>标题</label>
            <input v-model="editForm.title" type="text" />
          </div>
          <div class="form-group">
            <label>描述</label>
            <textarea v-model="editForm.description"></textarea>
          </div>
          <div class="form-group">
            <label>状态</label>
            <select v-model="editForm.status">
              <option value="Todo">待办</option>
              <option value="InProgress">进行中</option>
              <option value="Completed">已完成</option>
            </select>
          </div>
          <div class="form-group">
            <label>优先级</label>
            <select v-model="editForm.priority">
              <option value="Low">低</option>
              <option value="Medium">中</option>
              <option value="High">高</option>
            </select>
          </div>
          <div class="form-group">
            <label>截止日期</label>
            <input v-model="editForm.dueDate" type="date" />
          </div>
        </div>
        <div class="modal-footer">
          <button @click="showEditModal = false" class="btn">取消</button>
          <button @click="updateTask" class="btn btn-primary">保存</button>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import api from '../api'

const tasks = ref([])
const loading = ref(true)
const showEditModal = ref(false)

const filters = ref({
  status: '',
  priority: ''
})

const editForm = ref({
  id: null,
  title: '',
  description: '',
  status: 'Todo',
  priority: 'Medium',
  dueDate: ''
})

const loadTasks = async () => {
  loading.value = true
  try {
    const params = new URLSearchParams()
    if (filters.value.status) params.append('status', filters.value.status)
    if (filters.value.priority) params.append('priority', filters.value.priority)
    
    const response = await api.get(`/tasks?${params.toString()}`)
    tasks.value = response.data
  } catch (error) {
    console.error('Failed to load tasks:', error)
  } finally {
    loading.value = false
  }
}

const editTask = (task) => {
  editForm.value = {
    id: task.id,
    title: task.title,
    description: task.description,
    status: task.status,
    priority: task.priority,
    dueDate: task.dueDate ? task.dueDate.split('T')[0] : ''
  }
  showEditModal.value = true
}

const updateTask = async () => {
  try {
    await api.put(`/tasks/${editForm.value.id}`, editForm.value)
    showEditModal.value = false
    loadTasks()
    alert('任务更新成功')
  } catch (error) {
    console.error('Failed to update task:', error)
    alert('任务更新失败')
  }
}

const getStatusText = (status) => {
  const statusMap = {
    'Todo': '待办',
    'InProgress': '进行中',
    'Completed': '已完成'
  }
  return statusMap[status] || status
}

const getPriorityText = (priority) => {
  const priorityMap = {
    'Low': '低',
    'Medium': '中',
    'High': '高'
  }
  return priorityMap[priority] || priority
}

const formatDate = (date) => {
  if (!date) return ''
  return new Date(date).toLocaleDateString()
}

onMounted(() => {
  loadTasks()
})
</script>

<style scoped>
.tasks-page {
  max-width: 1200px;
  margin: 0 auto;
}

.page-header {
  margin-bottom: 2rem;
}

.page-header h1 {
  margin: 0;
  color: #1f2937;
}

.filters {
  display: flex;
  gap: 1.5rem;
  margin-bottom: 2rem;
  padding: 1.5rem;
  background: white;
  border-radius: 0.5rem;
  border: 1px solid #e5e7eb;
}

.filter-group {
  display: flex;
  align-items: center;
  gap: 0.5rem;
}

.filter-group label {
  font-weight: 500;
  color: #374151;
}

.filter-group select {
  padding: 0.5rem 0.75rem;
  border: 1px solid #d1d5db;
  border-radius: 0.25rem;
  background: white;
  font-size: 1rem;
}

.loading {
  text-align: center;
  padding: 2rem;
  color: #666;
}

.empty-state {
  text-align: center;
  padding: 2rem;
  color: #999;
}

.tasks-list {
  display: flex;
  flex-direction: column;
  gap: 1rem;
}

.task-item {
  display: flex;
  justify-content: space-between;
  align-items: flex-start;
  padding: 1.5rem;
  border: 1px solid #e5e7eb;
  border-radius: 0.5rem;
  background: white;
  transition: box-shadow 0.2s;
}

.task-item:hover {
  box-shadow: 0 2px 4px rgba(0,0,0,0.1);
}

.task-info h3 {
  margin: 0 0 0.5rem 0;
  color: #1f2937;
}

.task-info p {
  margin: 0 0 1rem 0;
  color: #6b7280;
}

.task-meta {
  display: flex;
  gap: 1rem;
  align-items: center;
  flex-wrap: wrap;
}

.status-badge,
.priority-badge {
  padding: 0.25rem 0.75rem;
  border-radius: 9999px;
  font-size: 0.875rem;
}

.status-badge.Todo {
  background: #e5e7eb;
  color: #374151;
}

.status-badge.InProgress {
  background: #dbeafe;
  color: #1e40af;
}

.status-badge.Completed {
  background: #dcfce7;
  color: #166534;
}

.priority-badge.Low {
  background: #e5e7eb;
  color: #374151;
}

.priority-badge.Medium {
  background: #fef3c7;
  color: #92400e;
}

.priority-badge.High {
  background: #fee2e2;
  color: #991b1b;
}

.task-actions {
  display: flex;
  gap: 0.5rem;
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
  border-radius: 0.5rem;
  width: 90%;
  max-width: 500px;
  max-height: 90vh;
  overflow-y: auto;
}

.modal-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 1.5rem;
  border-bottom: 1px solid #e5e7eb;
}

.modal-header h3 {
  margin: 0;
  color: #1f2937;
}

.close-btn {
  background: none;
  border: none;
  font-size: 1.5rem;
  cursor: pointer;
  color: #6b7280;
}

.modal-body {
  padding: 1.5rem;
}

.form-group {
  margin-bottom: 1rem;
}

.form-group label {
  display: block;
  margin-bottom: 0.5rem;
  font-weight: 500;
  color: #374151;
}

.form-group input,
.form-group textarea,
.form-group select {
  width: 100%;
  padding: 0.5rem 0.75rem;
  border: 1px solid #d1d5db;
  border-radius: 0.25rem;
  font-size: 1rem;
}

.form-group textarea {
  min-height: 100px;
  resize: vertical;
}

.modal-footer {
  display: flex;
  justify-content: flex-end;
  gap: 1rem;
  padding: 1.5rem;
  border-top: 1px solid #e5e7eb;
}

.btn {
  padding: 0.5rem 1rem;
  border: 1px solid #d1d5db;
  border-radius: 0.25rem;
  background: white;
  cursor: pointer;
  font-size: 1rem;
  transition: all 0.2s;
}

.btn:hover {
  background: #f3f4f6;
}

.btn-primary {
  background: #3b82f6;
  color: white;
  border-color: #3b82f6;
}

.btn-primary:hover {
  background: #2563eb;
}

.btn-small {
  padding: 0.25rem 0.5rem;
  font-size: 0.875rem;
}
</style>
