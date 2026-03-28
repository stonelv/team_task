<template>
  <div class="logs-page">
    <div class="page-header">
      <h1>操作日志</h1>
    </div>

    <div class="filters">
      <div class="filter-group">
        <label>类型</label>
        <select v-model="filters.type" @change="loadLogs">
          <option value="">全部</option>
          <option value="Create">创建</option>
          <option value="Update">更新</option>
          <option value="Delete">删除</option>
        </select>
      </div>
      <div class="filter-group">
        <label>实体类型</label>
        <select v-model="filters.entityType" @change="loadLogs">
          <option value="">全部</option>
          <option value="Project">项目</option>
          <option value="Task">任务</option>
          <option value="Comment">评论</option>
        </select>
      </div>
    </div>

    <div v-if="loading" class="loading">加载中...</div>
    <div v-else-if="logs.length === 0" class="empty-state">暂无日志</div>
    <div v-else class="logs-list">
      <div v-for="log in logs" :key="log.id" class="log-item">
        <div class="log-time">{{ formatDateTime(log.createdAt) }}</div>
        <div class="log-content">
          <div class="log-header">
            <span :class="['log-type', log.type]">{{ getTypeText(log.type) }}</span>
            <span class="log-entity">{{ getEntityTypeText(log.entityType) }}</span>
            <span class="log-user">{{ log.userName }}</span>
          </div>
          <div class="log-message">{{ log.message }}</div>
          <div v-if="log.details" class="log-details">{{ log.details }}</div>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import api from '../api'

const logs = ref([])
const loading = ref(true)

const filters = ref({
  type: '',
  entityType: ''
})

const loadLogs = async () => {
  loading.value = true
  try {
    const params = new URLSearchParams()
    if (filters.value.type) params.append('type', filters.value.type)
    if (filters.value.entityType) params.append('entityType', filters.value.entityType)
    
    const response = await api.get(`/logs?${params.toString()}`)
    logs.value = response.data
  } catch (error) {
    console.error('Failed to load logs:', error)
  } finally {
    loading.value = false
  }
}

const getTypeText = (type) => {
  const typeMap = {
    'Create': '创建',
    'Update': '更新',
    'Delete': '删除'
  }
  return typeMap[type] || type
}

const getEntityTypeText = (entityType) => {
  const entityTypeMap = {
    'Project': '项目',
    'Task': '任务',
    'Comment': '评论'
  }
  return entityTypeMap[entityType] || entityType
}

const formatDateTime = (date) => {
  if (!date) return ''
  return new Date(date).toLocaleString()
}

onMounted(() => {
  loadLogs()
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

.log-details {
  color: #6b7280;
  font-size: 0.875rem;
  white-space: pre-wrap;
}
</style>
