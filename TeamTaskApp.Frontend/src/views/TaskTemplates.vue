<template>
  <div class="task-templates-page">
    <div class="page-header">
      <h1>任务模板</h1>
      <button @click="showCreateModal = true" class="btn btn-primary">
        + 新建模板
      </button>
    </div>

    <div class="search-section">
      <input 
        v-model="searchQuery" 
        type="text" 
        placeholder="搜索模板名称、描述或标签..." 
        @input="loadTemplates"
      />
    </div>

    <div v-if="loading" class="loading">加载中...</div>
    <div v-else-if="templates.length === 0" class="empty-state">
      <p>暂无任务模板，点击右上角按钮创建第一个模板吧！</p>
    </div>
    <div v-else class="templates-list">
      <div v-for="template in templates" :key="template.id" class="template-item card">
        <div class="template-header">
          <h3>{{ template.title }}</h3>
          <span :class="['priority-badge', template.priority]">
            {{ getPriorityText(template.priority) }}
          </span>
        </div>
        
        <p v-if="template.description" class="template-description">
          {{ template.description }}
        </p>

        <div v-if="template.tags && template.tags.length > 0" class="template-tags">
          <span v-for="tag in template.tags" :key="tag" class="tag">
            {{ tag }}
          </span>
        </div>

        <div v-if="template.subTasks && template.subTasks.length > 0" class="template-subtasks">
          <p class="subtasks-label">子任务 ({{ template.subTasks.length }}):</p>
          <ul>
            <li v-for="subTask in template.subTasks" :key="subTask.id">
              {{ subTask.title }}
            </li>
          </ul>
        </div>

        <div class="template-meta">
          <span>创建时间: {{ formatDate(template.createdAt) }}</span>
          <span v-if="template.updatedAt">更新时间: {{ formatDate(template.updatedAt) }}</span>
        </div>

        <div class="template-actions">
          <button @click="applyTemplate(template)" class="btn btn-success">套用</button>
          <button @click="editTemplate(template)" class="btn btn-small">编辑</button>
          <button @click="deleteTemplate(template)" class="btn btn-danger btn-small">删除</button>
        </div>
      </div>
    </div>

    <div v-if="showCreateModal || showEditModal" class="modal-overlay" @click="closeModal">
      <div class="modal" @click.stop>
        <div class="modal-header">
          <h3>{{ showEditModal ? '编辑模板' : '新建模板' }}</h3>
          <button @click="closeModal" class="close-btn">&times;</button>
        </div>
        <div class="modal-body">
          <div class="form-group">
            <label>标题 *</label>
            <input v-model="templateForm.title" type="text" required />
          </div>
          <div class="form-group">
            <label>描述</label>
            <textarea v-model="templateForm.description" rows="3"></textarea>
          </div>
          <div class="form-group">
            <label>优先级</label>
            <select v-model="templateForm.priority">
              <option value="Low">低</option>
              <option value="Medium">中</option>
              <option value="High">高</option>
            </select>
          </div>
          <div class="form-group">
            <label>标签 (用逗号分隔)</label>
            <input v-model="tagsInput" type="text" placeholder="例如: 紧急, 重要, 文档" />
          </div>
          <div class="form-group">
            <label>子任务</label>
            <div class="subtasks-input">
              <div v-for="(subTask, index) in templateForm.subTasks" :key="index" class="subtask-item">
                <input v-model="subTask.title" type="text" placeholder="子任务标题" />
                <button type="button" @click="removeSubTask(index)" class="btn btn-danger btn-small">-</button>
              </div>
              <button type="button" @click="addSubTask" class="btn btn-small">+ 添加子任务</button>
            </div>
          </div>
        </div>
        <div class="modal-footer">
          <button @click="closeModal" class="btn">取消</button>
          <button @click="saveTemplate" class="btn btn-primary">保存</button>
        </div>
      </div>
    </div>

    <div v-if="showApplyModal" class="modal-overlay" @click="showApplyModal = false">
      <div class="modal" @click.stop>
        <div class="modal-header">
          <h3>套用模板: {{ selectedTemplate?.title }}</h3>
          <button @click="showApplyModal = false" class="close-btn">&times;</button>
        </div>
        <div class="modal-body">
          <div class="form-group">
            <label>选择项目 *</label>
            <select v-model="applyForm.projectId">
              <option :value="null">请选择项目</option>
              <option v-for="project in projects" :key="project.id" :value="project.id">
                {{ project.name }}
              </option>
            </select>
          </div>
          <div class="form-group">
            <label>任务标题</label>
            <input v-model="applyForm.title" type="text" />
            <small class="help-text">留空则使用模板标题</small>
          </div>
          <div class="form-group">
            <label>任务描述</label>
            <textarea v-model="applyForm.description" rows="3"></textarea>
            <small class="help-text">留空则使用模板描述</small>
          </div>
          <div class="form-group">
            <label>优先级</label>
            <select v-model="applyForm.priority">
              <option value="">使用模板优先级</option>
              <option value="Low">低</option>
              <option value="Medium">中</option>
              <option value="High">高</option>
            </select>
          </div>
          <div class="form-group">
            <label>截止日期</label>
            <input v-model="applyForm.dueDate" type="date" />
          </div>
        </div>
        <div class="modal-footer">
          <button @click="showApplyModal = false" class="btn">取消</button>
          <button @click="confirmApplyTemplate" class="btn btn-primary">创建任务</button>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted, computed } from 'vue'
import { useAuthStore } from '../stores/auth'
import api from '../api'

const authStore = useAuthStore()

const templates = ref([])
const projects = ref([])
const loading = ref(false)
const searchQuery = ref('')
const showCreateModal = ref(false)
const showEditModal = ref(false)
const showApplyModal = ref(false)
const selectedTemplate = ref(null)

const templateForm = ref({
  id: null,
  title: '',
  description: '',
  priority: 'Medium',
  tags: [],
  subTasks: []
})

const tagsInput = ref('')

const applyForm = ref({
  projectId: null,
  title: '',
  description: '',
  priority: '',
  dueDate: ''
})

const loadTemplates = async () => {
  loading.value = true
  try {
    const params = new URLSearchParams()
    if (searchQuery.value) params.append('search', searchQuery.value)
    
    const response = await api.get(`/api/tasktemplates?${params.toString()}`)
    templates.value = response.data
  } catch (error) {
    console.error('Failed to load templates:', error)
  } finally {
    loading.value = false
  }
}

const loadProjects = async () => {
  try {
    const response = await api.get('/api/projects')
    projects.value = response.data
  } catch (error) {
    console.error('Failed to load projects:', error)
  }
}

const closeModal = () => {
  showCreateModal.value = false
  showEditModal.value = false
  resetTemplateForm()
}

const resetTemplateForm = () => {
  templateForm.value = {
    id: null,
    title: '',
    description: '',
    priority: 'Medium',
    tags: [],
    subTasks: []
  }
  tagsInput.value = ''
}

const addSubTask = () => {
  templateForm.value.subTasks.push({
    title: '',
    order: templateForm.value.subTasks.length
  })
}

const removeSubTask = (index) => {
  templateForm.value.subTasks.splice(index, 1)
}

const parseTags = () => {
  if (!tagsInput.value.trim()) return []
  return tagsInput.value.split(',').map(tag => tag.trim()).filter(tag => tag)
}

const saveTemplate = async () => {
  if (!templateForm.value.title.trim()) {
    alert('请输入模板标题')
    return
  }

  const tags = parseTags()
  const data = {
    title: templateForm.value.title,
    description: templateForm.value.description,
    priority: templateForm.value.priority,
    tags: tags,
    subTasks: templateForm.value.subTasks.filter(st => st.title.trim())
  }

  try {
    if (showEditModal.value) {
      await api.put(`/api/tasktemplates/${templateForm.value.id}`, data)
      alert('模板更新成功')
    } else {
      await api.post('/api/tasktemplates', data)
      alert('模板创建成功')
    }
    closeModal()
    loadTemplates()
  } catch (error) {
    console.error('Failed to save template:', error)
    alert('保存失败')
  }
}

const editTemplate = (template) => {
  templateForm.value = {
    id: template.id,
    title: template.title,
    description: template.description || '',
    priority: template.priority,
    tags: [...template.tags],
    subTasks: template.subTasks ? [...template.subTasks] : []
  }
  tagsInput.value = template.tags ? template.tags.join(', ') : ''
  showEditModal.value = true
}

const deleteTemplate = async (template) => {
  if (!confirm(`确定要删除模板 "${template.title}" 吗？`)) return

  try {
    await api.delete(`/api/tasktemplates/${template.id}`)
    loadTemplates()
  } catch (error) {
    console.error('Failed to delete template:', error)
    alert('删除失败')
  }
}

const applyTemplate = (template) => {
  selectedTemplate.value = template
  applyForm.value = {
    projectId: null,
    title: '',
    description: '',
    priority: '',
    dueDate: ''
  }
  showApplyModal.value = true
}

const confirmApplyTemplate = async () => {
  if (!applyForm.value.projectId) {
    alert('请选择项目')
    return
  }

  const data = {
    projectId: applyForm.value.projectId,
    title: applyForm.value.title || undefined,
    description: applyForm.value.description || undefined,
    priority: applyForm.value.priority || undefined,
    dueDate: applyForm.value.dueDate || undefined
  }

  try {
    const response = await api.post(`/api/tasktemplates/${selectedTemplate.value.id}/apply`, data)
    alert('任务创建成功！')
    showApplyModal.value = false
  } catch (error) {
    console.error('Failed to apply template:', error)
    alert('创建任务失败')
  }
}

const getPriorityText = (priority) => {
  const map = {
    Low: '低',
    Medium: '中',
    High: '高'
  }
  return map[priority] || priority
}

const formatDate = (date) => {
  if (!date) return ''
  return new Date(date).toLocaleDateString()
}

onMounted(() => {
  loadTemplates()
  loadProjects()
})
</script>

<style scoped>
.task-templates-page {
  max-width: 1200px;
  margin: 0 auto;
}

.page-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 1.5rem;
}

.page-header h1 {
  margin: 0;
  color: #1f2937;
}

.search-section {
  margin-bottom: 1.5rem;
}

.search-section input {
  width: 100%;
  padding: 0.75rem 1rem;
  border: 1px solid #d1d5db;
  border-radius: 0.5rem;
  font-size: 1rem;
}

.search-section input:focus {
  outline: none;
  border-color: #3b82f6;
}

.loading,
.empty-state {
  text-align: center;
  padding: 3rem;
  color: #6b7280;
}

.templates-list {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(350px, 1fr));
  gap: 1.5rem;
}

.template-item {
  display: flex;
  flex-direction: column;
}

.template-header {
  display: flex;
  justify-content: space-between;
  align-items: flex-start;
  margin-bottom: 0.75rem;
}

.template-header h3 {
  margin: 0;
  color: #1f2937;
  flex: 1;
  margin-right: 1rem;
}

.template-description {
  color: #6b7280;
  margin-bottom: 0.75rem;
  line-height: 1.5;
}

.template-tags {
  display: flex;
  flex-wrap: wrap;
  gap: 0.5rem;
  margin-bottom: 0.75rem;
}

.tag {
  background: #e5e7eb;
  color: #374151;
  padding: 0.25rem 0.75rem;
  border-radius: 9999px;
  font-size: 0.875rem;
}

.template-subtasks {
  margin-bottom: 0.75rem;
}

.subtasks-label {
  font-weight: 500;
  color: #374151;
  margin-bottom: 0.5rem;
  font-size: 0.875rem;
}

.template-subtasks ul {
  list-style: none;
  padding: 0;
  margin: 0;
}

.template-subtasks li {
  color: #6b7280;
  padding-left: 1rem;
  position: relative;
  font-size: 0.875rem;
  line-height: 1.5;
}

.template-subtasks li::before {
  content: '•';
  position: absolute;
  left: 0;
  color: #9ca3af;
}

.template-meta {
  font-size: 0.75rem;
  color: #9ca3af;
  display: flex;
  gap: 1rem;
  margin-bottom: 1rem;
  flex-wrap: wrap;
}

.template-actions {
  display: flex;
  gap: 0.5rem;
  margin-top: auto;
}

.priority-badge {
  padding: 0.25rem 0.75rem;
  border-radius: 9999px;
  font-size: 0.875rem;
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
  max-width: 600px;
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

.modal-footer {
  display: flex;
  justify-content: flex-end;
  gap: 1rem;
  padding: 1.5rem;
  border-top: 1px solid #e5e7eb;
}

.subtasks-input {
  display: flex;
  flex-direction: column;
  gap: 0.5rem;
}

.subtask-item {
  display: flex;
  gap: 0.5rem;
}

.subtask-item input {
  flex: 1;
}

.help-text {
  display: block;
  margin-top: 0.25rem;
  font-size: 0.75rem;
  color: #9ca3af;
}
</style>
