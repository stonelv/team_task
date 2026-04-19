<template>
  <div class="task-detail">
    <div v-if="loading" class="loading">加载中...</div>
    <div v-else-if="task" class="task-content">
      <div class="task-header">
        <div>
          <h1>{{ task.title }}</h1>
          <div class="task-meta">
            <span :class="['status-badge', task.status]">{{ getStatusText(task.status) }}</span>
            <span :class="['priority-badge', task.priority]">{{ getPriorityText(task.priority) }}</span>
            <span v-if="task.dueDate">截止: {{ formatDate(task.dueDate) }}</span>
          </div>
        </div>
        <div class="task-actions">
          <button @click="showEditModal = true" class="btn btn-secondary">编辑</button>
          <button @click="goBack" class="btn">返回</button>
        </div>
      </div>

      <div class="task-description">
        <h2>描述</h2>
        <p>{{ task.description || '暂无描述' }}</p>
      </div>

      <div class="task-info-cards">
        <div class="info-card">
          <h3>项目</h3>
          <p>{{ task.projectName }}</p>
        </div>
        <div class="info-card">
          <h3>指派给</h3>
          <p>{{ task.assignedToName || '未指派' }}</p>
        </div>
        <div class="info-card">
          <h3>创建人</h3>
          <p>{{ task.createdByName }}</p>
        </div>
        <div class="info-card">
          <h3>创建时间</h3>
          <p>{{ formatDateTime(task.createdAt) }}</p>
        </div>
      </div>

      <div class="comments-section">
        <h2>评论</h2>
        <div class="comment-form">
          <textarea v-model="newComment" placeholder="添加评论..."></textarea>
          <button @click="addComment" class="btn btn-primary">发送</button>
        </div>
        <div v-if="commentsLoading" class="loading">加载评论中...</div>
        <div v-else-if="comments.length === 0" class="empty-state">暂无评论</div>
        <div v-else class="comments-list">
          <div v-for="comment in comments" :key="comment.id" class="comment-item">
            <div class="comment-header">
              <span class="comment-author">{{ comment.userName }}</span>
              <span class="comment-time">{{ formatDateTime(comment.createdAt) }}</span>
            </div>
            <div class="comment-content">{{ comment.content }}</div>
          </div>
        </div>
      </div>

      <div class="activity-section">
        <h2>操作日志</h2>
        <div v-if="logsLoading" class="loading">加载操作日志中...</div>
        <div v-else-if="logsData.items.length === 0" class="empty-state">暂无操作日志</div>
        <div v-else class="timeline">
          <div v-for="log in logsData.items" :key="log.id" class="timeline-item">
            <div class="timeline-dot" :class="getActionDotClass(log.action)"></div>
            <div class="timeline-content">
              <div class="timeline-header">
                <span :class="['action-badge', log.action]">{{ getActionText(log.action) }}</span>
                <span class="timeline-user">{{ log.user.username }}</span>
                <span class="timeline-time">{{ formatDateTime(log.createdAt) }}</span>
              </div>
              <div class="timeline-details">{{ log.details }}</div>
              <div v-if="hasChangeData(log)" class="timeline-changes">
                <div v-for="(change, index) in parseChanges(log)" :key="index" class="change-item">
                  <span class="change-field">{{ getFieldDisplayName(change.field) }}:</span>
                  <span v-if="change.oldValue !== null && change.oldValue !== undefined" class="change-old">{{ formatValue(change.oldValue) }}</span>
                  <span v-if="change.oldValue !== null && change.oldValue !== undefined && change.newValue !== null && change.newValue !== undefined" class="change-arrow">→</span>
                  <span v-if="change.newValue !== null && change.newValue !== undefined" class="change-new">{{ formatValue(change.newValue) }}</span>
                </div>
              </div>
            </div>
          </div>
        </div>
        <div v-if="logsData.totalPages > 1" class="pagination">
          <button @click="loadPreviousLogs" :disabled="!logsData.hasPreviousPage" class="btn pagination-btn">
            上一页
          </button>
          <span class="pagination-info">第 {{ logsData.page }} 页，共 {{ logsData.totalPages }} 页</span>
          <button @click="loadNextLogs" :disabled="!logsData.hasNextPage" class="btn pagination-btn">
            下一页
          </button>
        </div>
      </div>
    </div>
    <div v-else class="empty-state">任务不存在</div>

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
import { ref, onMounted, computed } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import api, { logApi } from '../api'

const route = useRoute()
const router = useRouter()

const taskId = route.params.id
const task = ref(null)
const comments = ref([])
const loading = ref(true)
const commentsLoading = ref(false)
const logsLoading = ref(false)
const showEditModal = ref(false)
const newComment = ref('')

const logsData = ref({
  items: [],
  totalCount: 0,
  page: 1,
  pageSize: 20,
  totalPages: 0,
  hasPreviousPage: false,
  hasNextPage: false
})

const editForm = ref({
  id: null,
  title: '',
  description: '',
  status: 'Todo',
  priority: 'Medium',
  dueDate: ''
})

const taskWithComputed = computed(() => {
  if (!task.value) return null
  return {
    ...task.value,
    assignedToName: task.value.assignedTo?.username || '未指派',
    createdByName: task.value.createdBy?.username || '未知'
  }
})

const loadTask = async () => {
  try {
    const response = await api.get(`/tasks/${taskId}`)
    task.value = response.data
    editForm.value = {
      id: task.value.id,
      title: task.value.title,
      description: task.value.description,
      status: task.value.status,
      priority: task.value.priority,
      dueDate: task.value.dueDate ? task.value.dueDate.split('T')[0] : ''
    }
  } catch (error) {
    console.error('Failed to load task:', error)
  } finally {
    loading.value = false
  }
}

const loadComments = async () => {
  commentsLoading.value = true
  try {
    const response = await api.get(`/tasks/${taskId}/comments`)
    comments.value = response.data.map(c => ({
      ...c,
      userName: c.user?.username || '未知'
    }))
  } catch (error) {
    console.error('Failed to load comments:', error)
  } finally {
    commentsLoading.value = false
  }
}

const loadLogs = async (page = 1) => {
  logsLoading.value = true
  try {
    const data = await logApi.getTaskLogs(taskId, page, 10)
    logsData.value = data
  } catch (error) {
    console.error('Failed to load logs:', error)
  } finally {
    logsLoading.value = false
  }
}

const loadPreviousLogs = () => {
  if (logsData.value.hasPreviousPage) {
    loadLogs(logsData.value.page - 1)
  }
}

const loadNextLogs = () => {
  if (logsData.value.hasNextPage) {
    loadLogs(logsData.value.page + 1)
  }
}

const updateTask = async () => {
  try {
    await api.put(`/tasks/${editForm.value.id}`, editForm.value)
    task.value = { ...task.value, ...editForm.value }
    showEditModal.value = false
    alert('任务更新成功')
    loadLogs(1)
  } catch (error) {
    console.error('Failed to update task:', error)
    alert('任务更新失败')
  }
}

const addComment = async () => {
  if (!newComment.value.trim()) return
  try {
    await api.post(`/tasks/${taskId}/comments`, { content: newComment.value })
    newComment.value = ''
    loadComments()
    loadLogs(1)
  } catch (error) {
    console.error('Failed to add comment:', error)
    alert('评论添加失败')
  }
}

const goBack = () => {
  if (task.value) {
    router.push(`/projects/${task.value.projectId}`)
  } else {
    router.push('/tasks')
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

const getActionText = (action) => {
  const actionMap = {
    'Create': '创建',
    'Update': '更新',
    'Delete': '删除',
    'Assign': '指派',
    'Unassign': '取消指派',
    'Comment': '评论',
    'StatusChange': '状态变更'
  }
  return actionMap[action] || action
}

const getActionDotClass = (action) => {
  const classMap = {
    'Create': 'create',
    'Update': 'update',
    'Delete': 'delete',
    'Assign': 'assign',
    'Unassign': 'unassign',
    'Comment': 'comment',
    'StatusChange': 'status'
  }
  return classMap[action] || 'default'
}

const getFieldDisplayName = (field) => {
  const fieldMap = {
    'Title': '标题',
    'Description': '描述',
    'Status': '状态',
    'Priority': '优先级',
    'DueDate': '截止日期',
    'AssignedToId': '指派人',
    'Comment': '评论内容'
  }
  return fieldMap[field] || field
}

const formatValue = (value) => {
  if (value === null || value === undefined) return ''
  if (typeof value === 'object') return JSON.stringify(value)
  if (typeof value === 'string' && value.length > 50) {
    return value.substring(0, 50) + '...'
  }
  return String(value)
}

const hasChangeData = (log) => {
  return log.oldValues || log.newValues
}

const parseChanges = (log) => {
  const changes = []
  let oldValues = {}
  let newValues = {}
  let changedFields = []

  try {
    if (log.oldValues) {
      oldValues = JSON.parse(log.oldValues)
    }
    if (log.newValues) {
      newValues = JSON.parse(log.newValues)
    }
    if (log.changedFields) {
      changedFields = JSON.parse(log.changedFields)
    }
  } catch (e) {
    console.error('Failed to parse log values:', e)
  }

  if (changedFields.length > 0) {
    changedFields.forEach(field => {
      changes.push({
        field,
        oldValue: oldValues[field],
        newValue: newValues[field]
      })
    })
  } else {
    const allKeys = new Set([...Object.keys(oldValues), ...Object.keys(newValues)])
    allKeys.forEach(field => {
      if (oldValues[field] !== newValues[field]) {
        changes.push({
          field,
          oldValue: oldValues[field],
          newValue: newValues[field]
        })
      }
    })
  }

  return changes
}

const formatDate = (date) => {
  if (!date) return ''
  return new Date(date).toLocaleDateString()
}

const formatDateTime = (date) => {
  if (!date) return ''
  return new Date(date).toLocaleString()
}

onMounted(() => {
  loadTask()
  loadComments()
  loadLogs(1)
})
</script>

<style scoped>
.task-detail {
  max-width: 1000px;
  margin: 0 auto;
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

.task-header {
  display: flex;
  justify-content: space-between;
  align-items: flex-start;
  margin-bottom: 2rem;
  padding-bottom: 1rem;
  border-bottom: 1px solid #e5e7eb;
}

.task-header h1 {
  margin: 0 0 1rem 0;
  color: #1f2937;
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

.task-description {
  margin-bottom: 2rem;
}

.task-description h2 {
  margin: 0 0 1rem 0;
  color: #1f2937;
  font-size: 1.25rem;
}

.task-description p {
  color: #4b5563;
  line-height: 1.6;
  white-space: pre-wrap;
}

.task-info-cards {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
  gap: 1rem;
  margin-bottom: 2rem;
}

.info-card {
  padding: 1.5rem;
  background: white;
  border: 1px solid #e5e7eb;
  border-radius: 0.5rem;
}

.info-card h3 {
  margin: 0 0 0.5rem 0;
  color: #6b7280;
  font-size: 0.875rem;
  font-weight: 500;
}

.info-card p {
  margin: 0;
  color: #1f2937;
  font-weight: 500;
}

.comments-section,
.activity-section {
  background: white;
  border: 1px solid #e5e7eb;
  border-radius: 0.5rem;
  padding: 1.5rem;
  margin-bottom: 2rem;
}

.comments-section h2,
.activity-section h2 {
  margin: 0 0 1.5rem 0;
  color: #1f2937;
  font-size: 1.25rem;
}

.comment-form {
  display: flex;
  flex-direction: column;
  gap: 1rem;
  margin-bottom: 2rem;
}

.comment-form textarea {
  width: 100%;
  padding: 0.75rem;
  border: 1px solid #d1d5db;
  border-radius: 0.25rem;
  min-height: 100px;
  resize: vertical;
  font-size: 1rem;
}

.comments-list {
  display: flex;
  flex-direction: column;
  gap: 1.5rem;
}

.comment-item {
  padding: 1rem;
  background: #f9fafb;
  border-radius: 0.5rem;
}

.comment-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 0.5rem;
}

.comment-author {
  font-weight: 500;
  color: #1f2937;
}

.comment-time {
  font-size: 0.875rem;
  color: #6b7280;
}

.comment-content {
  color: #4b5563;
  line-height: 1.5;
}

.timeline {
  position: relative;
  padding-left: 1.5rem;
}

.timeline::before {
  content: '';
  position: absolute;
  left: 0.375rem;
  top: 0;
  bottom: 0;
  width: 2px;
  background: #e5e7eb;
}

.timeline-item {
  position: relative;
  margin-bottom: 1.5rem;
}

.timeline-dot {
  position: absolute;
  left: -1.5rem;
  top: 0.25rem;
  width: 0.75rem;
  height: 0.75rem;
  border-radius: 50%;
  background: #9ca3af;
  border: 2px solid white;
  box-shadow: 0 0 0 1px #e5e7eb;
}

.timeline-dot.create {
  background: #16a34a;
}

.timeline-dot.update {
  background: #2563eb;
}

.timeline-dot.delete {
  background: #dc2626;
}

.timeline-dot.assign,
.timeline-dot.unassign {
  background: #9333ea;
}

.timeline-dot.comment {
  background: #f59e0b;
}

.timeline-dot.status {
  background: #0891b2;
}

.timeline-content {
  background: #f9fafb;
  border-radius: 0.5rem;
  padding: 1rem;
}

.timeline-header {
  display: flex;
  flex-wrap: wrap;
  gap: 0.75rem;
  align-items: center;
  margin-bottom: 0.5rem;
}

.action-badge {
  padding: 0.25rem 0.75rem;
  border-radius: 9999px;
  font-size: 0.75rem;
  font-weight: 500;
}

.action-badge.Create {
  background: #dcfce7;
  color: #166534;
}

.action-badge.Update {
  background: #dbeafe;
  color: #1e40af;
}

.action-badge.Delete {
  background: #fee2e2;
  color: #991b1b;
}

.action-badge.Assign,
.action-badge.Unassign {
  background: #f3e8ff;
  color: #7c3aed;
}

.action-badge.Comment {
  background: #fef3c7;
  color: #92400e;
}

.action-badge.StatusChange {
  background: #cffafe;
  color: #0e7490;
}

.timeline-user {
  font-weight: 500;
  color: #1f2937;
  font-size: 0.875rem;
}

.timeline-time {
  font-size: 0.75rem;
  color: #6b7280;
}

.timeline-details {
  color: #4b5563;
  margin-bottom: 0.75rem;
  font-size: 0.875rem;
}

.timeline-changes {
  background: white;
  border-radius: 0.375rem;
  padding: 0.75rem;
  border: 1px solid #e5e7eb;
}

.change-item {
  display: flex;
  align-items: baseline;
  gap: 0.5rem;
  padding: 0.25rem 0;
  font-size: 0.875rem;
}

.change-field {
  font-weight: 500;
  color: #374151;
  min-width: 60px;
}

.change-old {
  color: #991b1b;
  text-decoration: line-through;
}

.change-arrow {
  color: #9ca3af;
}

.change-new {
  color: #166534;
  font-weight: 500;
}

.pagination {
  display: flex;
  justify-content: center;
  align-items: center;
  gap: 1rem;
  margin-top: 1.5rem;
  padding-top: 1rem;
  border-top: 1px solid #e5e7eb;
}

.pagination-btn {
  padding: 0.375rem 0.75rem;
  font-size: 0.875rem;
}

.pagination-info {
  color: #6b7280;
  font-size: 0.875rem;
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

.btn:disabled {
  opacity: 0.5;
  cursor: not-allowed;
}

.btn-primary {
  background: #3b82f6;
  color: white;
  border-color: #3b82f6;
}

.btn-primary:hover {
  background: #2563eb;
}

.btn-secondary {
  background: #6b7280;
  color: white;
  border-color: #6b7280;
}

.btn-secondary:hover {
  background: #4b5563;
}
</style>
