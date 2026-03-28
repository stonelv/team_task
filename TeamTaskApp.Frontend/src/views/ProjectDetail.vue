<template>
  <div class="project-detail">
    <div v-if="loading" class="loading">加载中...</div>
    <div v-else-if="project" class="project-content">
      <div class="project-header">
        <div>
          <h1>{{ project.name }}</h1>
          <p class="project-description">{{ project.description }}</p>
        </div>
        <div class="project-actions">
          <button v-if="isOwner" @click="showEditModal = true" class="btn btn-secondary">编辑</button>
          <button v-if="isOwner" @click="deleteProject" class="btn btn-danger">删除</button>
          <button @click="$router.push('/projects')" class="btn">返回</button>
        </div>
      </div>

      <div class="project-tabs">
        <button 
          v-for="tab in tabs" 
          :key="tab.id"
          :class="['tab-btn', { active: activeTab === tab.id }]"
          @click="activeTab = tab.id"
        >
          {{ tab.name }}
        </button>
      </div>

      <div class="tab-content">
        <div v-if="activeTab === 'tasks'" class="tasks-tab">
          <div class="tasks-header">
            <h2>任务</h2>
            <button @click="showCreateTaskModal = true" class="btn btn-primary">新建任务</button>
          </div>
          <div v-if="tasksLoading" class="loading">加载任务中...</div>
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
                </div>
              </div>
              <div class="task-actions">
                <button @click="editTask(task)" class="btn btn-small">编辑</button>
              </div>
            </div>
          </div>
        </div>

        <div v-if="activeTab === 'members'" class="members-tab">
          <div class="members-header">
            <h2>成员</h2>
            <button v-if="isOwner" @click="showInviteMemberModal = true" class="btn btn-primary">邀请成员</button>
          </div>
          <div v-if="membersLoading" class="loading">加载成员中...</div>
          <div v-else-if="members.length === 0" class="empty-state">暂无成员</div>
          <div v-else class="members-list">
            <div v-for="member in members" :key="member.id" class="member-item">
              <div class="member-info">
                <span class="member-avatar">{{ member.userName.charAt(0).toUpperCase() }}</span>
                <div>
                  <div class="member-name">{{ member.userName }}</div>
                  <div class="member-role">{{ member.role }}</div>
                </div>
              </div>
              <div class="member-actions">
                <select 
                  v-if="isOwner && member.userId !== currentUserId"
                  v-model="editingMemberRole"
                  @change="updateMemberRole(member)"
                  class="role-select"
                >
                  <option value="Member">Member</option>
                  <option value="Owner">Owner</option>
                </select>
                <span v-else class="role-badge">{{ member.role }}</span>
                <button v-if="isOwner && member.userId !== currentUserId" @click="removeMember(member)" class="btn btn-danger btn-small">移除</button>
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>
    <div v-else class="empty-state">项目不存在</div>

    <div v-if="showEditModal" class="modal-overlay" @click="showEditModal = false">
      <div class="modal" @click.stop>
        <div class="modal-header">
          <h3>编辑项目</h3>
          <button @click="showEditModal = false" class="close-btn">&times;</button>
        </div>
        <div class="modal-body">
          <div class="form-group">
            <label>名称</label>
            <input v-model="editForm.name" type="text" />
          </div>
          <div class="form-group">
            <label>描述</label>
            <textarea v-model="editForm.description"></textarea>
          </div>
        </div>
        <div class="modal-footer">
          <button @click="showEditModal = false" class="btn">取消</button>
          <button @click="updateProject" class="btn btn-primary">保存</button>
        </div>
      </div>
    </div>

    <div v-if="showCreateTaskModal" class="modal-overlay" @click="showCreateTaskModal = false">
      <div class="modal" @click.stop>
        <div class="modal-header">
          <h3>新建任务</h3>
          <button @click="showCreateTaskModal = false" class="close-btn">&times;</button>
        </div>
        <div class="modal-body">
          <div class="form-group">
            <label>标题</label>
            <input v-model="newTaskForm.title" type="text" />
          </div>
          <div class="form-group">
            <label>描述</label>
            <textarea v-model="newTaskForm.description"></textarea>
          </div>
          <div class="form-group">
            <label>优先级</label>
            <select v-model="newTaskForm.priority">
              <option value="Low">低</option>
              <option value="Medium">中</option>
              <option value="High">高</option>
            </select>
          </div>
          <div class="form-group">
            <label>截止日期</label>
            <input v-model="newTaskForm.dueDate" type="date" />
          </div>
          <div class="form-group">
            <label>指派给</label>
            <select v-model="newTaskForm.assignedToId">
              <option :value="null">未指派</option>
              <option v-for="member in members" :key="member.userId" :value="member.userId">{{ member.userName }}</option>
            </select>
          </div>
        </div>
        <div class="modal-footer">
          <button @click="showCreateTaskModal = false" class="btn">取消</button>
          <button @click="createTask" class="btn btn-primary">创建</button>
        </div>
      </div>
    </div>

    <div v-if="showEditTaskModal" class="modal-overlay" @click="showEditTaskModal = false">
      <div class="modal" @click.stop>
        <div class="modal-header">
          <h3>编辑任务</h3>
          <button @click="showEditTaskModal = false" class="close-btn">&times;</button>
        </div>
        <div class="modal-body">
          <div class="form-group">
            <label>标题</label>
            <input v-model="editTaskForm.title" type="text" />
          </div>
          <div class="form-group">
            <label>描述</label>
            <textarea v-model="editTaskForm.description"></textarea>
          </div>
          <div class="form-group">
            <label>状态</label>
            <select v-model="editTaskForm.status">
              <option value="Todo">待办</option>
              <option value="InProgress">进行中</option>
              <option value="Completed">已完成</option>
            </select>
          </div>
          <div class="form-group">
            <label>优先级</label>
            <select v-model="editTaskForm.priority">
              <option value="Low">低</option>
              <option value="Medium">中</option>
              <option value="High">高</option>
            </select>
          </div>
          <div class="form-group">
            <label>截止日期</label>
            <input v-model="editTaskForm.dueDate" type="date" />
          </div>
          <div class="form-group">
            <label>指派给</label>
            <select v-model="editTaskForm.assignedToId">
              <option :value="null">未指派</option>
              <option v-for="member in members" :key="member.userId" :value="member.userId">{{ member.userName }}</option>
            </select>
          </div>
        </div>
        <div class="modal-footer">
          <button @click="showEditTaskModal = false" class="btn">取消</button>
          <button @click="updateTask" class="btn btn-primary">保存</button>
        </div>
      </div>
    </div>

    <div v-if="showInviteMemberModal" class="modal-overlay" @click="showInviteMemberModal = false">
      <div class="modal" @click.stop>
        <div class="modal-header">
          <h3>邀请成员</h3>
          <button @click="showInviteMemberModal = false" class="close-btn">&times;</button>
        </div>
        <div class="modal-body">
          <div class="form-group">
            <label>邮箱</label>
            <input v-model="inviteForm.email" type="email" />
          </div>
          <div class="form-group">
            <label>角色</label>
            <select v-model="inviteForm.role">
              <option value="Member">Member</option>
              <option value="Owner">Owner</option>
            </select>
          </div>
        </div>
        <div class="modal-footer">
          <button @click="showInviteMemberModal = false" class="btn">取消</button>
          <button @click="inviteMember" class="btn btn-primary">邀请</button>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, computed, onMounted } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from '../stores/auth'
import api from '../api'

const route = useRoute()
const router = useRouter()
const authStore = useAuthStore()

const projectId = route.params.id
const project = ref(null)
const tasks = ref([])
const members = ref([])
const loading = ref(true)
const tasksLoading = ref(false)
const membersLoading = ref(false)
const activeTab = ref('tasks')
const showEditModal = ref(false)
const showCreateTaskModal = ref(false)
const showEditTaskModal = ref(false)
const showInviteMemberModal = ref(false)
const editingMemberRole = ref('')

const tabs = [
  { id: 'tasks', name: '任务' },
  { id: 'members', name: '成员' }
]

const editForm = ref({
  name: '',
  description: ''
})

const newTaskForm = ref({
  title: '',
  description: '',
  priority: 'Medium',
  dueDate: '',
  assignedToId: null
})

const editTaskForm = ref({
  id: null,
  title: '',
  description: '',
  status: 'Todo',
  priority: 'Medium',
  dueDate: '',
  assignedToId: null
})

const inviteForm = ref({
  email: '',
  role: 'Member'
})

const currentUserId = computed(() => authStore.user?.id)

const isOwner = computed(() => {
  if (!members.value || members.value.length === 0 || !currentUserId.value) return false
  const member = members.value.find(m => m.userId === currentUserId.value)
  return member?.role === 'Owner'
})

const loadProject = async () => {
  try {
    const response = await api.get(`/projects/${projectId}`)
    project.value = response.data
    editForm.value = {
      name: project.value.name,
      description: project.value.description
    }
  } catch (error) {
    console.error('Failed to load project:', error)
  } finally {
    loading.value = false
  }
}

const loadTasks = async () => {
  tasksLoading.value = true
  try {
    const response = await api.get(`/projects/${projectId}/tasks`)
    tasks.value = response.data
  } catch (error) {
    console.error('Failed to load tasks:', error)
  } finally {
    tasksLoading.value = false
  }
}

const loadMembers = async () => {
  membersLoading.value = true
  try {
    const response = await api.get(`/projects/${projectId}/members`)
    members.value = response.data
  } catch (error) {
    console.error('Failed to load members:', error)
  } finally {
    membersLoading.value = false
  }
}

const updateProject = async () => {
  try {
    await api.put(`/projects/${projectId}`, editForm.value)
    project.value = { ...project.value, ...editForm.value }
    showEditModal.value = false
    alert('项目更新成功')
  } catch (error) {
    console.error('Failed to update project:', error)
    alert('项目更新失败')
  }
}

const deleteProject = async () => {
  if (!confirm('确定要删除此项目吗？')) return
  try {
    await api.delete(`/projects/${projectId}`)
    router.push('/projects')
    alert('项目删除成功')
  } catch (error) {
    console.error('Failed to delete project:', error)
    alert('项目删除失败')
  }
}

const createTask = async () => {
  try {
    await api.post(`/projects/${projectId}/tasks`, newTaskForm.value)
    showCreateTaskModal.value = false
    newTaskForm.value = {
      title: '',
      description: '',
      priority: 'Medium',
      dueDate: '',
      assignedToId: null
    }
    loadTasks()
    alert('任务创建成功')
  } catch (error) {
    console.error('Failed to create task:', error)
    alert('任务创建失败')
  }
}

const editTask = (task) => {
  editTaskForm.value = {
    id: task.id,
    title: task.title,
    description: task.description,
    status: task.status,
    priority: task.priority,
    dueDate: task.dueDate ? task.dueDate.split('T')[0] : '',
    assignedToId: task.assignedToId
  }
  showEditTaskModal.value = true
}

const updateTask = async () => {
  try {
    await api.put(`/tasks/${editTaskForm.value.id}`, editTaskForm.value)
    showEditTaskModal.value = false
    loadTasks()
    alert('任务更新成功')
  } catch (error) {
    console.error('Failed to update task:', error)
    alert('任务更新失败')
  }
}

const inviteMember = async () => {
  try {
    await api.post(`/projects/${projectId}/members`, inviteForm.value)
    showInviteMemberModal.value = false
    inviteForm.value = {
      email: '',
      role: 'Member'
    }
    loadMembers()
    alert('成员邀请成功')
  } catch (error) {
    console.error('Failed to invite member:', error)
    alert('成员邀请失败')
  }
}

const updateMemberRole = async (member) => {
  try {
    await api.put(`/projects/${projectId}/members/${member.id}`, { role: editingMemberRole.value })
    loadMembers()
    alert('成员角色更新成功')
  } catch (error) {
    console.error('Failed to update member role:', error)
    alert('成员角色更新失败')
  }
}

const removeMember = async (member) => {
  if (!confirm('确定要移除该成员吗？')) return
  try {
    await api.delete(`/projects/${projectId}/members/${member.id}`)
    loadMembers()
    alert('成员移除成功')
  } catch (error) {
    console.error('Failed to remove member:', error)
    alert('成员移除失败')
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
  loadProject()
  loadTasks()
  loadMembers()
})
</script>

<style scoped>
.project-detail {
  max-width: 1200px;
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

.project-header {
  display: flex;
  justify-content: space-between;
  align-items: flex-start;
  margin-bottom: 2rem;
  padding-bottom: 1rem;
  border-bottom: 1px solid #e5e7eb;
}

.project-header h1 {
  margin: 0 0 0.5rem 0;
  color: #1f2937;
}

.project-description {
  color: #6b7280;
  margin: 0;
}

.project-actions {
  display: flex;
  gap: 0.5rem;
}

.project-tabs {
  display: flex;
  gap: 1rem;
  margin-bottom: 2rem;
  border-bottom: 1px solid #e5e7eb;
}

.tab-btn {
  padding: 0.75rem 1.5rem;
  border: none;
  background: none;
  cursor: pointer;
  font-size: 1rem;
  color: #6b7280;
  border-bottom: 2px solid transparent;
  margin-bottom: -1px;
}

.tab-btn:hover {
  color: #3b82f6;
}

.tab-btn.active {
  color: #3b82f6;
  border-bottom-color: #3b82f6;
}

.tab-content {
  min-height: 400px;
}

.tasks-header,
.members-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 1.5rem;
}

.tasks-header h2,
.members-header h2 {
  margin: 0;
  color: #1f2937;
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

.members-list {
  display: flex;
  flex-direction: column;
  gap: 1rem;
}

.member-item {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 1rem;
  border: 1px solid #e5e7eb;
  border-radius: 0.5rem;
  background: white;
}

.member-info {
  display: flex;
  align-items: center;
  gap: 1rem;
}

.member-avatar {
  width: 40px;
  height: 40px;
  border-radius: 50%;
  background: #3b82f6;
  color: white;
  display: flex;
  align-items: center;
  justify-content: center;
  font-weight: 600;
}

.member-name {
  font-weight: 500;
  color: #1f2937;
}

.member-role {
  font-size: 0.875rem;
  color: #6b7280;
}

.member-actions {
  display: flex;
  gap: 0.5rem;
  align-items: center;
}

.role-select {
  padding: 0.25rem 0.5rem;
  border: 1px solid #d1d5db;
  border-radius: 0.25rem;
  background: white;
}

.role-badge {
  padding: 0.25rem 0.75rem;
  border-radius: 9999px;
  font-size: 0.875rem;
  background: #e5e7eb;
  color: #374151;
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

.btn-secondary {
  background: #6b7280;
  color: white;
  border-color: #6b7280;
}

.btn-secondary:hover {
  background: #4b5563;
}

.btn-danger {
  background: #ef4444;
  color: white;
  border-color: #ef4444;
}

.btn-danger:hover {
  background: #dc2626;
}

.btn-small {
  padding: 0.25rem 0.5rem;
  font-size: 0.875rem;
}
</style>
