<template>
  <div class="logs">
    <h1>操作日志</h1>
    <el-table :data="logs" style="width: 100%; margin-top: 20px;">
      <el-table-column prop="operationType" label="操作类型" />
      <el-table-column prop="description" label="描述" />
      <el-table-column prop="entityType" label="实体类型" />
      <el-table-column prop="createdAt" label="时间" />
    </el-table>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted } from 'vue'
import api from '../services/api'

const logs = ref([])

onMounted(async () => {
  const response = await api.get('/api/operationlogs')
  logs.value = response.data
})
</script>

<style scoped>
.logs {
  padding: 20px;
}
</style>
