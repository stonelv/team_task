import { defineStore } from 'pinia'
import { ref, computed } from 'vue'
import { notificationApi } from '../api'

export const useNotificationStore = defineStore('notification', () => {
  const notifications = ref([])
  const unreadCount = ref(0)
  const isLoading = ref(false)
  const showNotificationPanel = ref(false)

  const hasUnread = computed(() => unreadCount.value > 0)

  const fetchUnreadCount = async () => {
    try {
      const response = await notificationApi.getUnreadCount()
      unreadCount.value = response.data.count
    } catch (error) {
      console.error('Failed to fetch unread count:', error)
    }
  }

  const fetchNotifications = async (isRead = null, limit = 50) => {
    isLoading.value = true
    try {
      const response = await notificationApi.getNotifications(isRead, limit)
      notifications.value = response.data
    } catch (error) {
      console.error('Failed to fetch notifications:', error)
    } finally {
      isLoading.value = false
    }
  }

  const markAsRead = async (id) => {
    try {
      await notificationApi.markAsRead(id)
      const notification = notifications.value.find(n => n.id === id)
      if (notification) {
        notification.isRead = true
      }
      if (unreadCount.value > 0) {
        unreadCount.value--
      }
    } catch (error) {
      console.error('Failed to mark notification as read:', error)
    }
  }

  const markAllAsRead = async () => {
    try {
      await notificationApi.markAllAsRead()
      notifications.value.forEach(n => {
        n.isRead = true
      })
      unreadCount.value = 0
    } catch (error) {
      console.error('Failed to mark all notifications as read:', error)
    }
  }

  const deleteNotification = async (id) => {
    try {
      await notificationApi.deleteNotification(id)
      const index = notifications.value.findIndex(n => n.id === id)
      if (index !== -1) {
        const notification = notifications.value[index]
        if (!notification.isRead && unreadCount.value > 0) {
          unreadCount.value--
        }
        notifications.value.splice(index, 1)
      }
    } catch (error) {
      console.error('Failed to delete notification:', error)
    }
  }

  const toggleNotificationPanel = () => {
    showNotificationPanel.value = !showNotificationPanel.value
    if (showNotificationPanel.value) {
      fetchNotifications()
    }
  }

  const closeNotificationPanel = () => {
    showNotificationPanel.value = false
  }

  return {
    notifications,
    unreadCount,
    isLoading,
    showNotificationPanel,
    hasUnread,
    fetchUnreadCount,
    fetchNotifications,
    markAsRead,
    markAllAsRead,
    deleteNotification,
    toggleNotificationPanel,
    closeNotificationPanel
  }
})
