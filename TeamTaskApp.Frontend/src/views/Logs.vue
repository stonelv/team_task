<template>
  <div class="logs-page">
    <div class="page-header">
      <h1>操作日志</h1>
    </div>

    <div class="filters">
      <div class="filter-group">
        <label>操作类型</label>
        <select v-model="filters.action" @change="loadLogs(1)">
          <option value="">全部</option>
          <option value="Create">创建</option>
          <option value="Update">更新</option>
          <option value="Delete">删除</option>
          <option value="Assign">指派</option>
          <option value="Unassign">取消指派</option>
          <option value="StatusChange">状态变更</option>
          <option value="Comment">评论</option>
        </select>
      </div>
      <div class="filter-group">
        <label>实体类型</label>
        <select v-model="filters.entityType" @change="loadLogs(1)">
          <option value="">全部</option>
          <option value="Project">项目</option>
          <option value="Task">任务</option>
          <option value="Comment">评论</option>
        </select>
      </div>
    </div>

    <div v-if="loading" class="loading">加载中...</div>
    <div v-else-if="logsData.items.length === 0" class="empty-state">暂无日志</div>
    <div v-else class="logs-list">
      <div v-for="log in logsData.items" :key="log.id" class="log-item">
        <div class="log-time">{{ formatDateTime(log.createdAt) }}</div>
        <div class="log-content">
          <div class="log-header">
            <span :class="['log-type', log.action]">{{ getActionText(log.action) }}</span>
            <span class="log-entity">{{ getEntityTypeText(log.entityType) }}</span>
            <span class="log-user">{{ log.user.username }}</span>
          </div>
          <div class="log-message">{{ log.details }}</div>
          <div v-if="hasChangeData(log)" class="log-changes">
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
      <span class="pagination-info">第 {{ logsData.page }} 页，共 {{ logsData.totalPages }} 页 ({{ logsData.totalCount }} 条记录)</span>
      <button @click="loadNextLogs" :disabled="!logsData.hasNextPage" class="btn pagination-btn">
        下一页
      </button>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { logApi } from '../api'

const loading = ref(true)

const filters = ref({
  action: '',
  entityType: ''
})

const logsData = ref({
  items: [],
  totalCount: 0,
  page: 1,
  pageSize: 20,
  totalPages: 0,
  hasPreviousPage: false,
  hasNextPage: false
})

const loadLogs = async (page = 1) => {
  loading.value = true
  try {
    const params = { page, pageSize: 20 }
    if (filters.value.action) {
      params.action = filters.value.action
    }
    if (filters.value.entityType) {
      params.entityType = filters.value.entityType
    }
    
    const data = await logApi.getAllLogs(params)
    logsData.value = data
  } catch (error) {
    console.error('Failed to load logs:', error)
  } finally {
    loading.value = false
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

const getEntityTypeText = (entityType) => {
  const entityTypeMap = {
    'Project': '项目',
    'Task': '任务',
    'Comment': '评论'
  }
  return entityTypeMap[entityType] || entityType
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

const formatDateTime = (date) => {
  if (!date) return ''
  return new Date(date).toLocaleString()
}

onMounted(() => {
  loadLogs(1)
})
</script>

<style scoped>
.logs-page {
  max-width: 1000px;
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

.logs-list {
  display: flex;
  flex-direction: column;
  gap: 1rem;
}

.log-item {
  display: flex;
  gap: 1.5rem;
  padding: 1.5rem;
  background: white;
  border: 1px solid #e5e7eb;
  border-radius: 0.5rem;
}

.log-time {
  min-width: 180px;
  color: #6b7280;
  font-size: 0.875rem;
}

.log-content {
  flex: 1;
}

.log-header {
  display: flex;
  gap: 0.75rem;
  align-items: center;
  margin-bottom: 0.5rem;
  flex-wrap: wrap;
}

.log-type {
  padding: 0.25rem 0.75rem;
  border-radius: 9999px;
  font-size: 0.875rem;
  font-weight: 500;
}

.log-type.Create {
  background: #dcfce7;
  color: #166534;
}

.log-type.Update {
  background: #dbeafe;
  color: #1e40af;
}

.log-type.Delete {
  background: #fee2e2;
  color: #991b1b;
}

.log-type.Assign,
.log-type.Unassign {
  background: #f3e8ff;
  color: #7c3aed;
}

.log-type.StatusChange {
  background: #cffafe;
  color: #0e7490;
}

.log-type.Comment {
  background: #fef3c7;
  color: #92400e;
}

.log-entity {
  padding: 0.25rem 0.75rem;
  border-radius: 9999px;
  font-size: 0.875rem;
  background: #e5e7eb;
  color: #374151;
}

.log-user {
  color: #6b7280;
  font-size: 0.875rem;
}

.log-message {
  color: #1f2937;
  margin-bottom: 0.5rem;
}

.log-changes {
  background: #f9fafb;
  border-radius: 0.375rem;
  padding: 0.75rem;
  margin-top: 0.75rem;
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
  margin-top: 2rem;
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
</style>
