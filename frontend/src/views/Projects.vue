<template>
  <div class="projects">
    <h1>项目管理</h1>
    <el-button type="primary" @click="showCreateDialog = true">创建项目</el-button>
    <el-table :data="projects" style="width: 100%; margin-top: 20px;">
      <el-table-column prop="name" label="项目名称" />
      <el-table-column prop="description" label="描述" />
      <el-table-column label="操作" width="200">
        <template #default="scope">
          <el-button @click="handleEdit(scope.row)">编辑</el-button>
          <el-button type="danger" @click="handleDelete(scope.row.id)">删除</el-button>
        </template>
      </el-table-column>
    </el-table>

    <el-dialog v-model="showCreateDialog" title="创建项目">
      <el-form :model="createForm" label-width="80px">
        <el-form-item label="项目名称">
          <el-input v-model="createForm.name" />
        </el-form-item>
        <el-form-item label="描述">
          <el-input v-model="createForm.description" type="textarea" />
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

const projects = ref([])
const showCreateDialog = ref(false)
const createForm = ref({
  name: '',
  description: ''
})

onMounted(async () => {
  const response = await api.get('/api/projects')
  projects.value = response.data
})

const handleCreate = async () => {
  try {
    await api.post('/api/projects', createForm.value)
    ElMessage.success('项目创建成功')
    showCreateDialog.value = false
    const response = await api.get('/api/projects')
    projects.value = response.data
  } catch (error) {
    ElMessage.error('创建失败')
  }
}

const handleEdit = (_project: any) => {
  // 编辑逻辑
}

const handleDelete = async (id: string) => {
  try {
    await api.delete(`/api/projects/${id}`)
    ElMessage.success('项目删除成功')
    const response = await api.get('/api/projects')
    projects.value = response.data
  } catch (error) {
    ElMessage.error('删除失败')
  }
}
</script>

<style scoped>
.projects {
  padding: 20px;
}
</style>
