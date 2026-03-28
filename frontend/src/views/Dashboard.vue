<template>
  <div class="dashboard">
    <h1>仪表板</h1>
    <el-row :gutter="20">
      <el-col :span="8">
        <el-card>
          <h3>项目数量</h3>
          <p>{{ projectCount }}</p>
        </el-card>
      </el-col>
      <el-col :span="8">
        <el-card>
          <h3>任务数量</h3>
          <p>{{ taskCount }}</p>
        </el-card>
      </el-col>
      <el-col :span="8">
        <el-card>
          <h3>待办任务</h3>
          <p>{{ pendingTaskCount }}</p>
        </el-card>
      </el-col>
    </el-row>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted } from 'vue'
import api from '../services/api'

const projectCount = ref(0)
const taskCount = ref(0)
const pendingTaskCount = ref(0)

onMounted(async () => {
  try {
    const [projectsRes, tasksRes] = await Promise.all([
      api.get('/api/projects'),
      api.get('/api/tasks')
    ])
    projectCount.value = projectsRes.data.length
    taskCount.value = tasksRes.data.length
    pendingTaskCount.value = tasksRes.data.filter((task: any) => task.status === 'Pending').length
  } catch (error) {
    console.error('获取数据失败:', error)
  }
})
</script>

<style scoped>
.dashboard {
  padding: 20px;
}
</style>
