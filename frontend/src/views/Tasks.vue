<template>
  <div class="tasks">
    <h1>任务管理</h1>
    <el-button type="primary" @click="showCreateDialog = true">创建任务</el-button>
    <el-table :data="tasks" style="width: 100%; margin-top: 20px;">
      <el-table-column prop="title" label="任务标题" />
      <el-table-column prop="status" label="状态" />
      <el-table-column prop="priority" label="优先级" />
      <el-table-column label="操作" width="200">
        <template #default="scope">
          <el-button @click="handleEdit(scope.row)">编辑</el-button>
          <el-button type="danger" @click="handleDelete(scope.row.id)">删除</el-button>
        </template>
      </el-table-column>
    </el-table>

    <el-dialog v-model="showCreateDialog" title="创建任务">
      <el-form :model="createForm" label-width="80px">
        <el-form-item label="任务标题">
          <el-input v-model="createForm.title" />
        </el-form-item>
        <el-form-item label="描述">
          <el-input v-model="createForm.description" type="textarea" />
        </el-form-item>
        <el-form-item label="状态">
          <el-select v-model="createForm.status" placeholder="请选择状态">
            <el-option label="待办" value="Pending" />
            <el-option label="进行中" value="InProgress" />
            <el-option label="已完成" value="Completed" />
          </el-select>
        </el-form-item>
        <el-form-item label="优先级">
          <el-select v-model="createForm.priority" placeholder="请选择优先级">
            <el-option label="低" value="Low" />
            <el-option label="中" value="Medium" />
            <el-option label="高" value="High" />
          </el-select>
        </el-form-item>
        <el-form-item label="截止日期">
          <el-date-picker v-model="createForm.dueDate" type="date" placeholder="选择日期" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="showCreateDialog = false">取消</el-button>
        <el-button type="primary" @click="handleCreate">创建</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted } from 'vue'
import api from '../services/api'
import { ElMessage } from 'element-plus'

const tasks = ref([])
const showCreateDialog = ref(false)
const createForm = ref({
  title: '',
  description: '',
  status: 'Pending',
  priority: 'Medium',
  dueDate: ''
})

onMounted(async () => {
  const response = await api.get('/api/tasks')
  tasks.value = response.data
})

const handleCreate = async () => {
  try {
    await api.post('/api/tasks', createForm.value)
    ElMessage.success('任务创建成功')
    showCreateDialog.value = false
    const response = await api.get('/api/tasks')
    tasks.value = response.data
  } catch (error) {
    ElMessage.error('创建失败')
  }
}

const handleEdit = (_task: any) => {
  // 编辑逻辑
}

const handleDelete = async (id: string) => {
  try {
    await api.delete(`/api/tasks/${id}`)
    ElMessage.success('任务删除成功')
    const response = await api.get('/api/tasks')
    tasks.value = response.data
  } catch (error) {
    ElMessage.error('删除失败')
  }
}
</script>

<style scoped>
.tasks {
  padding: 20px;
}
</style>
