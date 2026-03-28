<template>
  <div id="app">
    <el-container>
      <el-header>
        <el-menu
          :default-active="$route.path"
          mode="horizontal"
          router
          style="line-height: 60px;"
        >
          <el-menu-item index="/">
            <el-icon><House /></el-icon>
            仪表板
          </el-menu-item>
          <el-menu-item index="/projects">
            <el-icon><Folder /></el-icon>
            项目管理
          </el-menu-item>
          <el-menu-item index="/tasks">
            <el-icon><List /></el-icon>
            任务管理
          </el-menu-item>
          <el-menu-item index="/search">
            <el-icon><Search /></el-icon>
            全局搜索
          </el-menu-item>
          <el-menu-item index="/logs">
            <el-icon><Document /></el-icon>
            操作日志
          </el-menu-item>
          <el-menu-item index="/login" v-if="!isAuthenticated">
            <el-icon><User /></el-icon>
            登录
          </el-menu-item>
          <el-menu-item index="/register" v-if="!isAuthenticated">
            <el-icon><Plus /></el-icon>
            注册
          </el-menu-item>
          <el-menu-item index="/" @click="handleLogout" v-if="isAuthenticated">
            <el-icon><SwitchButton /></el-icon>
            退出登录
          </el-menu-item>
        </el-menu>
      </el-header>
      <el-main>
        <router-view />
      </el-main>
    </el-container>
  </div>
</template>

<script setup lang="ts">
import { computed } from 'vue'
import { useRouter } from 'vue-router'
import { useAuthStore } from './stores/authStore'
import { House, Folder, List, Search, Document, User, Plus, SwitchButton } from '@element-plus/icons-vue'

const router = useRouter()
const authStore = useAuthStore()
const isAuthenticated = computed(() => authStore.isAuthenticated())

const handleLogout = () => {
  authStore.logout()
  router.push('/login')
}
</script>

<style>
#app {
  font-family: Avenir, Helvetica, Arial, sans-serif;
  -webkit-font-smoothing: antialiased;
  -moz-osx-font-smoothing: grayscale;
  color: #2c3e50;
}

.el-header {
  background-color: #409EFF;
  color: #fff;
  text-align: center;
  line-height: 60px;
}

.el-menu {
  background-color: #409EFF;
  border-bottom: none;
}

.el-menu-item {
  color: #fff;
}

.el-menu-item:hover {
  background-color: #66b1ff;
}

.el-menu-item.is-active {
  background-color: #66b1ff;
}
</style>
