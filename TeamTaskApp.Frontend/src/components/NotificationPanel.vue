<template>
  <div class="notification-panel" v-if="show">
    <div class="notification-header">
      <h3>通知</h3>
      <div class="notification-actions">
        <button @click="handleMarkAllRead" class="btn-text" v-if="hasUnread">
          全部标记已读
        </button>
        <button @click="closePanel" class="btn-close">×</button>
      </div>
    </div>
    <div class="notification-list" v-if="!isLoading">
      <div v-if="notifications.length === 0" class="no-notifications">
        暂无通知
      </div>
      <div 
        v-for="notification in notifications" 
        :key="notification.id" 
        class="notification-item"
        :class="{ 'unread': !notification.isRead }"
        @click="handleNotificationClick(notification)"
      >
        <div class="notification-icon">
          <span v-if="notification.type === 'TaskDueIn24Hours'" class="icon-clock">⏰</span>
          <span v-else-if="notification.type === 'TaskDueIn1Hour'" class="icon-warning">⚠️</span>
        </div>
        <div class="notification-content">
          <p class="notification-message">{{ notification.message }}</p>
          <p class="notification-time">{{ formatTime(notification.createdAt) }}</p>
        </div>
        <div class="notification-actions-item">
          <button 
            v-if="!notification.isRead" 
            @click.stop="handleMarkAsRead(notification.id)" 
            class="btn-text"
          >
            已读
          </button>
          <button 
            @click.stop="handleDelete(notification.id)" 
            class="btn-text btn-delete"
          >
            删除
          </button>
        </div>
      </div>
    </div>
    <div class="notification-loading" v-else>
      加载中...
    </div>
  </div>
</template>

<script setup>
import { computed } from 'vue'
import { useRouter } from 'vue-router'
import { useNotificationStore } from '../stores/notification'

const router = useRouter()
const notificationStore = useNotificationStore()

const show = computed(() => notificationStore.showNotificationPanel)
const notifications = computed(() => notificationStore.notifications)
const isLoading = computed(() => notificationStore.isLoading)
const hasUnread = computed(() => notificationStore.hasUnread)

const closePanel = () => {
  notificationStore.closeNotificationPanel()
}

const handleMarkAsRead = (id) => {
  notificationStore.markAsRead(id)
}

const handleMarkAllRead = () => {
  notificationStore.markAllAsRead()
}

const handleDelete = (id) => {
  notificationStore.deleteNotification(id)
}

const handleNotificationClick = (notification) => {
  if (!notification.isRead) {
    notificationStore.markAsRead(notification.id)
  }
  router.push(`/tasks/${notification.taskId}`)
  closePanel()
}

const formatTime = (dateString) => {
  const date = new Date(dateString)
  const now = new Date()
  const diff = now - date
  const minutes = Math.floor(diff / 60000)
  const hours = Math.floor(diff / 3600000)
  const days = Math.floor(diff / 86400000)

  if (minutes < 1) {
    return '刚刚'
  } else if (minutes < 60) {
    return `${minutes}分钟前`
  } else if (hours < 24) {
    return `${hours}小时前`
  } else if (days < 7) {
    return `${days}天前`
  } else {
    return date.toLocaleDateString('zh-CN')
  }
}
</script>

<style scoped>
.notification-panel {
  position: absolute;
  top: 100%;
  right: 0;
  width: 400px;
  max-height: 500px;
  background-color: white;
  border-radius: 8px;
  box-shadow: 0 4px 12px rgba(0, 0, 0, 0.15);
  display: flex;
  flex-direction: column;
  z-index: 1000;
  overflow: hidden;
}

.notification-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 1rem;
  border-bottom: 1px solid #eee;
}

.notification-header h3 {
  margin: 0;
  font-size: 1rem;
  color: #333;
}

.notification-actions {
  display: flex;
  gap: 1rem;
  align-items: center;
}

.btn-text {
  background: none;
  border: none;
  color: #3498db;
  cursor: pointer;
  font-size: 0.875rem;
  padding: 0.25rem 0.5rem;
  border-radius: 4px;
  transition: background-color 0.2s;
}

.btn-text:hover {
  background-color: #f0f8ff;
}

.btn-close {
  background: none;
  border: none;
  font-size: 1.5rem;
  color: #999;
  cursor: pointer;
  line-height: 1;
  padding: 0;
  width: 24px;
  height: 24px;
  display: flex;
  align-items: center;
  justify-content: center;
  border-radius: 50%;
  transition: background-color 0.2s;
}

.btn-close:hover {
  background-color: #f5f5f5;
  color: #666;
}

.notification-list {
  overflow-y: auto;
  flex: 1;
}

.notification-item {
  display: flex;
  align-items: flex-start;
  padding: 1rem;
  border-bottom: 1px solid #f5f5f5;
  cursor: pointer;
  transition: background-color 0.2s;
}

.notification-item:hover {
  background-color: #f9f9f9;
}

.notification-item.unread {
  background-color: #f0f8ff;
}

.notification-item.unread:hover {
  background-color: #e8f4ff;
}

.notification-icon {
  font-size: 1.5rem;
  margin-right: 1rem;
  flex-shrink: 0;
}

.notification-content {
  flex: 1;
  min-width: 0;
}

.notification-message {
  margin: 0 0 0.25rem 0;
  font-size: 0.875rem;
  color: #333;
  line-height: 1.4;
}

.notification-time {
  margin: 0;
  font-size: 0.75rem;
  color: #999;
}

.notification-actions-item {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-left: 1rem;
  flex-shrink: 0;
}

.btn-delete {
  color: #e74c3c;
}

.btn-delete:hover {
  background-color: #fef0f0;
}

.no-notifications {
  padding: 2rem;
  text-align: center;
  color: #999;
  font-size: 0.875rem;
}

.notification-loading {
  padding: 2rem;
  text-align: center;
  color: #999;
  font-size: 0.875rem;
}
</style>
