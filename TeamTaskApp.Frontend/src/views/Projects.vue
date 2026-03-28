<template>
  <div class="projects">
    <div class="flex justify-between items-center mb-2">
      <h1>项目列表</h1>
      <button @click="showCreateModal = true" class="btn btn-primary">
        + 新建项目
      </button>
    </div>

    <div class="grid">
      <div v-for="project in projects" :key="project.id" class="card project-card">
        <h3>{{ project.name }}</h3>
        <p v-if="project.description" class="description">{{ project.description }}</p>
        <div class="project-stats">
          <span>{{ project.taskCount }} 个任务</span>
          <span>{{ project.members.length }} 位成员</span>
        </div>
        <div class="project-actions">
          <button @click="$router.push(`/projects/${project.id}`)" class="btn btn-primary">
            查看详情
          </button>
          <button v-if="isOwner(project)" @click="deleteProject(project.id)" class="btn btn-danger">
            删除
          </button>
        </div>
      </div>
    </div>

    <div v-if="projects.length === 0" class="empty-state">
      <p>还没有项目，点击右上角按钮创建第一个项目吧！</p>
    </div>

    <div v-if="showCreateModal" class="modal-overlay" @click="showCreateModal = false">
      <div class="modal" @click.stop>
        <h2>新建项目</h2>
        <form @submit.prevent="handleCreate">
          <div class="form-group">
            <label>项目名称</label>
            <input v-model="newProject.name" type="text" required />
          </div>
          <div class="form-group">
            <label>项目描述</label>
            <textarea v-model="newProject.description" rows="3"></textarea>
          </div>
          <div class="modal-actions">
            <button type="button" @click="showCreateModal = false" class="btn">取消</button>
            <button type="submit" class="btn btn-primary">创建</button>
          </div>
        </form>
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { useAuthStore } from '../stores/auth'
import api from '../api'

const authStore = useAuthStore()

const projects = ref([])
const showCreateModal = ref(false)
const newProject = ref({
  name: '',
  description: ''
})

const loadProjects = async () => {
  try {
    const response = await api.get('/api/projects')
    projects.value = response.data
  } catch (error) {
    console.error('Failed to load projects:', error)
  }
}

const handleCreate = async () => {
  try {
    await api.post('/api/projects', newProject.value)
    showCreateModal.value = false
    newProject.value = { name: '', description: '' }
    loadProjects()
  } catch (error) {
    console.error('Failed to create project:', error)
    alert('创建项目失败')
  }
}

const deleteProject = async (id) => {
  if (!confirm('确定要删除这个项目吗？')) return
  
  try {
    await api.delete(`/api/projects/${id}`)
    loadProjects()
  } catch (error) {
    console.error('Failed to delete project:', error)
    alert('删除项目失败')
  }
}

const isOwner = (project) => {
  const userId = authStore.user?.id
  return project.members.some(m => m.userId === userId && m.role === 'Owner')
}

onMounted(() => {
  loadProjects()
})
</script>

<style scoped>
.project-card {
  display: flex;
  flex-direction: column;
}

.description {
  color: #7f8c8d;
  margin: 0.5rem 0 1rem;
  flex: 1;
}

.project-stats {
  display: flex;
  gap: 1rem;
  color: #7f8c8d;
  font-size: 0.9rem;
  margin-bottom: 1rem;
}

.project-actions {
  display: flex;
  gap: 0.5rem;
}

.empty-state {
  text-align: center;
  padding: 4rem 2rem;
  color: #7f8c8d;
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
  max-width: 500px;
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
</style>
