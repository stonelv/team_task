<template>
  <div class="time-stats">
    <h2>工时统计</h2>
    
    <!-- 筛选区域 -->
    <div class="filter-section">
      <div class="filter-row">
        <div class="filter-item">
          <label>项目</label>
          <select v-model="selectedProjectId" @change="loadStats">
            <option value="">全部项目</option>
            <option v-for="project in userProjects" :key="project.id" :value="project.id">
              {{ project.name }}
            </option>
          </select>
        </div>
        
        <div class="filter-item">
          <label>开始日期</label>
          <input type="date" v-model="startDate" @change="loadStats">
        </div>
        
        <div class="filter-item">
          <label>结束日期</label>
          <input type="date" v-model="endDate" @change="loadStats">
        </div>
        
        <div class="filter-item">
          <button class="btn btn-primary" @click="loadStats">
            刷新
          </button>
        </div>
      </div>
    </div>
    
    <!-- 统计卡片 -->
    <div class="stats-cards">
      <div class="stat-card">
        <h3>总工时</h3>
        <div class="stat-value">{{ formatDuration(totalStats.totalMinutes) }}</div>
      </div>
      
      <div class="stat-card">
        <h3>工时记录数</h3>
        <div class="stat-value">{{ totalStats.entryCount }}</div>
      </div>
      
      <div class="stat-card">
        <h3>平均每天</h3>
        <div class="stat-value">{{ formatDuration(totalStats.avgDailyMinutes) }}</div>
      </div>
    </div>
    
    <!-- 每日统计 -->
    <div class="stats-section">
      <h3>每日工时统计</h3>
      <div class="chart-container">
        <div class="bar-chart">
          <div 
            v-for="(item, index) in dailySummary" 
            :key="index" 
            class="bar-item"
          >
            <div class="bar" :style="{ height: getBarHeight(item.totalMinutes) }"></div>
            <div class="bar-label">{{ formatDate(item.date) }}</div>
            <div class="bar-value">{{ formatDuration(item.totalMinutes) }}</div>
          </div>
        </div>
      </div>
    </div>
    
    <!-- 成员统计 -->
    <div class="stats-section" v-if="selectedProjectId">
      <h3>项目成员工时统计</h3>
      <table class="data-table">
        <thead>
          <tr>
            <th>成员</th>
            <th>总工时</th>
            <th>记录数</th>
            <th>占比</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="item in memberSummary" :key="item.userId">
            <td>{{ item.userName }}</td>
            <td>{{ formatDuration(item.totalMinutes) }}</td>
            <td>{{ item.entryCount }}</td>
            <td>
              <div class="progress-bar">
                <div 
                  class="progress-fill" 
                  :style="{ width: getPercentage(item.totalMinutes) + '%' }"
                ></div>
              </div>
              <span class="percentage-text">{{ getPercentage(item.totalMinutes) }}%</span>
            </td>
          </tr>
          <tr v-if="memberSummary.length === 0">
            <td colspan="4" class="text-center">暂无数据</td>
          </tr>
        </tbody>
      </table>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted, computed } from 'vue'
import { timeEntryApi } from '../api'
import api from '../api'

const userProjects = ref([])
const selectedProjectId = ref('')
const startDate = ref('')
const endDate = ref('')
const dailySummary = ref([])
const memberSummary = ref([])

// 初始化日期范围（最近30天）
const initDateRange = () => {
  const end = new Date()
  const start = new Date()
  start.setDate(start.getDate() - 30)
  
  endDate.value = end.toISOString().slice(0, 10)
  startDate.value = start.toISOString().slice(0, 10)
}

const totalStats = computed(() => {
  const totalMinutes = dailySummary.value.reduce((sum, item) => sum + item.totalMinutes, 0)
  const entryCount = dailySummary.value.reduce((sum, item) => sum + item.entryCount, 0)
  const daysCount = dailySummary.value.length || 1
  const avgDailyMinutes = Math.round(totalMinutes / daysCount)
  
  return {
    totalMinutes,
    entryCount,
    avgDailyMinutes
  }
})

const maxDailyMinutes = computed(() => {
  if (dailySummary.value.length === 0) return 0
  return Math.max(...dailySummary.value.map(item => item.totalMinutes))
})

const totalMemberMinutes = computed(() => {
  return memberSummary.value.reduce((sum, item) => sum + item.totalMinutes, 0)
})

const loadUserProjects = async () => {
  try {
    const response = await api.get('/api/projects')
    userProjects.value = response.data
  } catch (error) {
    console.error('加载项目失败:', error)
  }
}

const loadDailySummary = async () => {
  try {
    const params = {
      projectId: selectedProjectId.value || undefined,
      startDate: startDate.value,
      endDate: endDate.value
    }
    
    const response = await timeEntryApi.getDailySummary(params)
    dailySummary.value = response.data
  } catch (error) {
    console.error('加载每日统计失败:', error)
    dailySummary.value = []
  }
}

const loadMemberSummary = async () => {
  if (!selectedProjectId.value) {
    memberSummary.value = []
    return
  }
  
  try {
    const params = {
      startDate: startDate.value,
      endDate: endDate.value
    }
    
    const response = await timeEntryApi.getMemberSummary(selectedProjectId.value, params)
    memberSummary.value = response.data
  } catch (error) {
    console.error('加载成员统计失败:', error)
    memberSummary.value = []
  }
}

const loadStats = () => {
  loadDailySummary()
  loadMemberSummary()
}

const getBarHeight = (minutes) => {
  if (maxDailyMinutes.value === 0) return '0%'
  const percentage = (minutes / maxDailyMinutes.value) * 100
  return `${Math.max(percentage, 5)}%`
}

const getPercentage = (minutes) => {
  if (totalMemberMinutes.value === 0) return 0
  return Math.round((minutes / totalMemberMinutes.value) * 100)
}

const formatDate = (dateStr) => {
  return new Date(dateStr).toLocaleDateString()
}

const formatDuration = (minutes) => {
  if (!minutes) return '0分钟'
  const hours = Math.floor(minutes / 60)
  const mins = minutes % 60
  return hours > 0 ? `${hours}小时${mins}分钟` : `${mins}分钟`
}

onMounted(() => {
  initDateRange()
  loadUserProjects()
  loadStats()
})
</script>

<style scoped>
.time-stats {
  padding: 20px;
}

.filter-section {
  background: #f8f9fa;
  padding: 20px;
  border-radius: 8px;
  margin-bottom: 20px;
}

.filter-row {
  display: flex;
  gap: 15px;
  flex-wrap: wrap;
  align-items: flex-end;
}

.filter-item {
  flex: 1;
  min-width: 150px;
}

.filter-item label {
  display: block;
  margin-bottom: 5px;
  font-weight: bold;
}

.filter-item select,
.filter-item input {
  width: 100%;
  padding: 8px;
  border: 1px solid #ddd;
  border-radius: 4px;
}

.stats-cards {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(250px, 1fr));
  gap: 20px;
  margin-bottom: 30px;
}

.stat-card {
  background: white;
  padding: 20px;
  border-radius: 8px;
  box-shadow: 0 2px 4px rgba(0,0,0,0.1);
  text-align: center;
}

.stat-card h3 {
  margin: 0 0 10px 0;
  color: #666;
  font-size: 16px;
}

.stat-value {
  font-size: 28px;
  font-weight: bold;
  color: #007bff;
}

.stats-section {
  background: white;
  border-radius: 8px;
  padding: 20px;
  margin-bottom: 20px;
  box-shadow: 0 2px 4px rgba(0,0,0,0.1);
}

.stats-section h3 {
  margin-top: 0;
  margin-bottom: 20px;
  color: #333;
}

.chart-container {
  overflow-x: auto;
}

.bar-chart {
  display: flex;
  align-items: flex-end;
  min-height: 200px;
  gap: 10px;
  padding: 20px 0;
  border-bottom: 1px solid #eee;
}

.bar-item {
  flex: 1;
  min-width: 60px;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: flex-end;
}

.bar {
  width: 40px;
  background: linear-gradient(to top, #007bff, #0056b3);
  border-radius: 4px 4px 0 0;
  margin-bottom: 8px;
  min-height: 5px;
  transition: height 0.3s ease;
}

.bar-label {
  font-size: 12px;
  color: #666;
  margin-bottom: 4px;
  text-align: center;
}

.bar-value {
  font-size: 11px;
  color: #007bff;
  font-weight: bold;
}

.data-table {
  width: 100%;
  border-collapse: collapse;
}

.data-table th,
.data-table td {
  padding: 12px;
  text-align: left;
  border-bottom: 1px solid #eee;
}

.data-table th {
  background: #f8f9fa;
  font-weight: bold;
}

.progress-bar {
  width: 100px;
  height: 20px;
  background: #eee;
  border-radius: 10px;
  overflow: hidden;
  display: inline-block;
  vertical-align: middle;
  margin-right: 10px;
}

.progress-fill {
  height: 100%;
  background: linear-gradient(to right, #28a745, #20c997);
  transition: width 0.3s ease;
}

.percentage-text {
  vertical-align: middle;
  font-weight: bold;
  color: #28a745;
}

.text-center {
  text-align: center;
}

.btn {
  padding: 8px 16px;
  border: none;
  border-radius: 4px;
  cursor: pointer;
  font-size: 14px;
}

.btn-primary {
  background: #007bff;
  color: white;
}
</style>
