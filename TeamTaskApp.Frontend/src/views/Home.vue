<template>
  <div class="home">
    <h1 class="mb-2">欢迎回来，{{ authStore.user?.username }}！</h1>
    
    <div class="stats-grid">
      <div class="card stat-card">
        <h3>我的项目</h3>
        <p class="stat-number">{{ stats.projectCount }}</p>
      </div>
      <div class="card stat-card">
        <h3>待办任务</h3>
        <p class="stat-number">{{ stats.todoCount }}</p>
      </div>
      <div class="card stat-card">
        <h3>进行中</h3>
        <p class="stat-number">{{ stats.inProgressCount }}</p>
      </div>
      <div class="card stat-card">
        <h3>已完成</h3>
        <p class="stat-number">{{ stats.completedCount }}</p>
      </div>
    </div>

    <div class="card">
      <h2 class="mb-2">全局搜索</h2>
      <div class="search-box">
        <input 
          v-model="searchQuery" 
          type="text" 
          placeholder="搜索项目或任务..." 
          @input="handleSearch"
        />
      </div>
      
      <div v-if="searchResults" class="search-results">
        <div v-if="searchResults.projects.length > 0" class="search-section">
          <h3>项目 ({{ searchResults.projects.length }})</h3>
          <div class="grid">
            <div v-for="project in searchResults.projects" :key="project.id" class="card">
              <h4>{{ project.name }}</h4>
              <p v-if="project.description">{{ project.description }}</p>
              <button @click="$router.push(`/projects/${project.id}`)" class="btn btn-primary mt-2">
                查看详情
              </button>
            </div>
          </div>
        </div>
        
        <div v-if="searchResults.tasks.length > 0" class="search-section">
          <h3>任务 ({{ searchResults.tasks.length }})</h3>
          <div class="grid">
            <div v-for="task in searchResults.tasks" :key="task.id" class="card">
              <h4>{{ task.title }}</h4>
              <p v-if="task.description">{{ task.description }}</p>
              <div class="flex mb-1">
                <span :class="`badge badge-${task.status.toLowerCase()}`">{{ getStatusText(task.status) }}</span>
                <span :class="`badge badge-${task.priority.toLowerCase()}`">{{ getPriorityText(task.priority) }}</span>
              </div>
              <small>项目: {{ task.projectName }}</small>
              <button @click="$router.push(`/tasks/${task.id}`)" class="btn btn-primary mt-2">
                查看详情
              </button>
            </div>
          </div>
        </div>
        
        <div v-if="searchResults.projects.length === 0 && searchResults.tasks.length === 0">
          <p class="no-results">没有找到匹配的结果</p>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { useAuthStore } from '../stores/auth'
import api from '../api'

const authStore = useAuthStore()

const stats = ref({
  projectCount: 0,
  todoCount: 0,
  inProgressCount: 0,
  completedCount: 0
})

const searchQuery = ref('')
const searchResults = ref(null)

const loadStats = async () => {
  try {
    const [projectsRes, tasksRes] = await Promise.all([
      api.get('/api/projects'),
      api.get('/api/tasks')
    ])
    
    stats.value.projectCount = projectsRes.data.length
    stats.value.todoCount = tasksRes.data.filter(t => t.status === 'Todo').length
    stats.value.inProgressCount = tasksRes.data.filter(t => t.status === 'InProgress').length
    stats.value.completedCount = tasksRes.data.filter(t => t.status === 'Completed').length
  } catch (error) {
    console.error('Failed to load stats:', error)
  }
}

const handleSearch = async () => {
  if (!searchQuery.value.trim()) {
    searchResults.value = null
    return
  }
  
  try {
    const response = await api.get('/api/search', {
      params: { query: searchQuery.value }
    })
    searchResults.value = response.data
  } catch (error) {
    console.error('Search failed:', error)
  }
}

const getStatusText = (status) => {
  const map = {
    Todo: '待办',
    InProgress: '进行中',
    Completed: '已完成'
  }
  return map[status] || status
}

const getPriorityText = (priority) => {
  const map = {
    Low: '低',
    Medium: '中',
    High: '高'
  }
  return map[priority] || priority
}

onMounted(() => {
  loadStats()
})
</script>

<style scoped>
.stats-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
  gap: 1rem;
  margin-bottom: 2rem;
}

.stat-card {
  text-align: center;
}

.stat-number {
  font-size: 3rem;
  font-weight: bold;
  color: #3498db;
  margin: 0;
}

.search-box input {
  width: 100%;
  padding: 1rem;
  font-size: 1rem;
  border: 2px solid #ddd;
  border-radius: 8px;
  transition: border-color 0.3s;
}

.search-box input:focus {
  outline: none;
  border-color: #3498db;
}

.search-results {
  margin-top: 2rem;
}

.search-section {
  margin-bottom: 2rem;
}

.search-section h3 {
  margin-bottom: 1rem;
  color: #2c3e50;
}

.no-results {
  text-align: center;
  color: #7f8c8d;
  padding: 2rem;
}
</style>
