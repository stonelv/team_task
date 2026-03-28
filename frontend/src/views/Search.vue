<template>
  <div class="search">
    <h1>全局搜索</h1>
    <el-input v-model="searchQuery" placeholder="输入搜索关键词" @input="handleSearch" />
    <el-tabs v-model="activeTab" style="margin-top: 20px;">
      <el-tab-pane label="项目" name="projects">
        <el-table :data="searchResults.projects" style="width: 100%;">
          <el-table-column prop="name" label="项目名称" />
          <el-table-column prop="description" label="描述" />
        </el-table>
      </el-tab-pane>
      <el-tab-pane label="任务" name="tasks">
        <el-table :data="searchResults.tasks" style="width: 100%;">
          <el-table-column prop="title" label="任务标题" />
          <el-table-column prop="status" label="状态" />
        </el-table>
      </el-tab-pane>
      <el-tab-pane label="用户" name="users">
        <el-table :data="searchResults.users" style="width: 100%;">
          <el-table-column prop="username" label="用户名" />
          <el-table-column prop="email" label="邮箱" />
        </el-table>
      </el-tab-pane>
    </el-tabs>
  </div>
</template>

<script setup lang="ts">
import { ref } from 'vue'
import api from '../services/api'

const searchQuery = ref('')
const activeTab = ref('projects')
const searchResults = ref({
  projects: [],
  tasks: [],
  users: []
})

const handleSearch = async () => {
  if (!searchQuery.value.trim()) {
    searchResults.value = { projects: [], tasks: [], users: [] }
    return
  }
  
  try {
    const response = await api.get(`/api/search?query=${searchQuery.value}`)
    searchResults.value = response.data
  } catch (error) {
    console.error('搜索失败:', error)
  }
}
</script>

<style scoped>
.search {
  padding: 20px;
}
</style>
