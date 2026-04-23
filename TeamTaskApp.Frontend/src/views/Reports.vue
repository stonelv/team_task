<template>
  <div class="reports">
    <h1 class="mb-2">数据报表</h1>

    <div class="card filter-card">
      <h3 class="mb-2">筛选条件</h3>
      <div class="filter-grid">
        <div class="form-group">
          <label>选择项目</label>
          <select v-model="selectedProjectId" @change="loadData">
            <option :value="null">全部项目</option>
            <option v-for="project in projects" :key="project.id" :value="project.id">
              {{ project.name }}
            </option>
          </select>
        </div>
        <div class="form-group">
          <label>开始日期</label>
          <input type="date" v-model="startDate" @change="loadData" />
        </div>
        <div class="form-group">
          <label>结束日期</label>
          <input type="date" v-model="endDate" @change="loadData" />
        </div>
        <div class="form-group">
          <label>&nbsp;</label>
          <button @click="loadData" class="btn btn-primary" style="width: 100%">
            刷新数据
          </button>
        </div>
      </div>
    </div>

    <div v-if="loading" class="loading">
      <p>加载中...</p>
    </div>

    <div v-else-if="hasData" class="reports-content">
      <div class="stats-grid">
        <div class="card stat-card">
          <h3>总任务数</h3>
          <p class="stat-number">{{ stats.totalTasks }}</p>
        </div>
        <div class="card stat-card">
          <h3>已完成</h3>
          <p class="stat-number stat-completed">{{ stats.completedTasks }}</p>
        </div>
        <div class="card stat-card">
          <h3>进行中</h3>
          <p class="stat-number stat-in-progress">{{ stats.inProgressTasks }}</p>
        </div>
        <div class="card stat-card">
          <h3>待办</h3>
          <p class="stat-number stat-todo">{{ stats.todoTasks }}</p>
        </div>
      </div>

      <div class="chart-row">
        <div class="card chart-card">
          <h3 class="mb-2">各成员任务分配</h3>
          <div ref="taskAllocationChart" class="chart-container"></div>
        </div>
        <div class="card chart-card">
          <h3 class="mb-2">任务完成率</h3>
          <div ref="taskCompletionChart" class="chart-container"></div>
        </div>
      </div>

      <div class="chart-row">
        <div class="card chart-card">
          <h3 class="mb-2">工时占比（预计）</h3>
          <div ref="estimatedHoursChart" class="chart-container"></div>
        </div>
        <div class="card chart-card">
          <h3 class="mb-2">工时占比（实际）</h3>
          <div ref="actualHoursChart" class="chart-container"></div>
        </div>
      </div>

      <div class="card chart-card">
        <h3 class="mb-2">各成员工时对比</h3>
        <div ref="hoursComparisonChart" class="chart-container"></div>
      </div>

      <div class="card detail-card">
        <h3 class="mb-2">成员详细数据</h3>
        <div class="table-container">
          <table class="data-table">
            <thead>
              <tr>
                <th>成员</th>
                <th>分配任务</th>
                <th>已完成</th>
                <th>进行中</th>
                <th>待办</th>
                <th>预计工时</th>
                <th>实际工时</th>
                <th>完成率</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="member in memberStats" :key="member.userId">
                <td>{{ member.username }}</td>
                <td>{{ member.totalTasks }}</td>
                <td class="text-completed">{{ member.completedTasks }}</td>
                <td class="text-in-progress">{{ member.inProgressTasks }}</td>
                <td class="text-todo">{{ member.todoTasks }}</td>
                <td>{{ member.estimatedHours.toFixed(1) }}h</td>
                <td>{{ member.actualHours.toFixed(1) }}h</td>
                <td :class="getCompletionRateClass(member.completionRate)">
                  {{ member.completionRate.toFixed(1) }}%
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>
    </div>

    <div v-else class="card empty-state">
      <p>暂无数据，请调整筛选条件或创建任务</p>
    </div>
  </div>
</template>

<script setup>
import { ref, computed, onMounted, onUnmounted, watch, nextTick } from 'vue'
import * as echarts from 'echarts'
import api from '../api'

const projects = ref([])
const tasks = ref([])
const selectedProjectId = ref(null)
const startDate = ref('')
const endDate = ref('')
const loading = ref(false)

const taskAllocationChart = ref(null)
const taskCompletionChart = ref(null)
const estimatedHoursChart = ref(null)
const actualHoursChart = ref(null)
const hoursComparisonChart = ref(null)

let charts = []

const filteredTasks = computed(() => {
  let result = tasks.value
  
  if (selectedProjectId.value) {
    result = result.filter(t => t.projectId === selectedProjectId.value)
  }
  
  if (startDate.value) {
    result = result.filter(t => new Date(t.createdAt) >= new Date(startDate.value))
  }
  if (endDate.value) {
    const end = new Date(endDate.value)
    end.setHours(23, 59, 59, 999)
    result = result.filter(t => new Date(t.createdAt) <= end)
  }
  
  return result
})

const hasData = computed(() => filteredTasks.value.length > 0)

const stats = computed(() => {
  const total = filteredTasks.value.length
  const completed = filteredTasks.value.filter(t => t.status === 'Completed').length
  const inProgress = filteredTasks.value.filter(t => t.status === 'InProgress').length
  const todo = filteredTasks.value.filter(t => t.status === 'Todo').length
  
  return { totalTasks: total, completedTasks: completed, inProgressTasks: inProgress, todoTasks: todo }
})

const memberStats = computed(() => {
  const memberMap = new Map()
  
  filteredTasks.value.forEach(task => {
    const userId = task.assignedTo?.id || 0
    const username = task.assignedTo?.username || '未分配'
    
    if (!memberMap.has(userId)) {
      memberMap.set(userId, {
        userId,
        username,
        totalTasks: 0,
        completedTasks: 0,
        inProgressTasks: 0,
        todoTasks: 0,
        estimatedHours: 0,
        actualHours: 0
      })
    }
    
    const member = memberMap.get(userId)
    member.totalTasks++
    member.estimatedHours += task.estimatedHours || 0
    member.actualHours += task.actualHours || 0
    
    if (task.status === 'Completed') {
      member.completedTasks++
    } else if (task.status === 'InProgress') {
      member.inProgressTasks++
    } else {
      member.todoTasks++
    }
  })
  
  const result = Array.from(memberMap.values())
  result.forEach(m => {
    m.completionRate = m.totalTasks > 0 ? (m.completedTasks / m.totalTasks * 100) : 0
  })
  
  return result.sort((a, b) => b.totalTasks - a.totalTasks)
})

const getCompletionRateClass = (rate) => {
  if (rate >= 80) return 'text-completed'
  if (rate >= 50) return 'text-in-progress'
  return 'text-todo'
}

const loadProjects = async () => {
  try {
    const response = await api.get('/api/projects')
    projects.value = response.data
  } catch (error) {
    console.error('Failed to load projects:', error)
  }
}

const loadTasks = async () => {
  loading.value = true
  try {
    const params = {}
    if (selectedProjectId.value) {
      params.projectId = selectedProjectId.value
    }
    const response = await api.get('/api/tasks', { params })
    tasks.value = response.data
  } catch (error) {
    console.error('Failed to load tasks:', error)
  } finally {
    loading.value = false
  }
}

const loadData = async () => {
  await loadTasks()
  await nextTick()
  renderCharts()
}

const getStatusColor = (status) => {
  const colors = {
    Todo: '#95a5a6',
    InProgress: '#3498db',
    Completed: '#2ecc71'
  }
  return colors[status] || '#95a5a6'
}

const renderCharts = () => {
  charts.forEach(chart => chart.dispose())
  charts = []
  
  if (!hasData.value) return
  
  renderTaskAllocationChart()
  renderTaskCompletionChart()
  renderEstimatedHoursChart()
  renderActualHoursChart()
  renderHoursComparisonChart()
}

const renderTaskAllocationChart = () => {
  if (!taskAllocationChart.value) return
  
  const chart = echarts.init(taskAllocationChart.value)
  charts.push(chart)
  
  const names = memberStats.value.map(m => m.username)
  const completedData = memberStats.value.map(m => m.completedTasks)
  const inProgressData = memberStats.value.map(m => m.inProgressTasks)
  const todoData = memberStats.value.map(m => m.todoTasks)
  
  const option = {
    tooltip: {
      trigger: 'axis',
      axisPointer: { type: 'shadow' }
    },
    legend: {
      data: ['已完成', '进行中', '待办'],
      bottom: 0
    },
    grid: {
      left: '3%',
      right: '4%',
      bottom: '15%',
      top: '10%',
      containLabel: true
    },
    xAxis: {
      type: 'category',
      data: names
    },
    yAxis: {
      type: 'value',
      name: '任务数'
    },
    series: [
      {
        name: '已完成',
        type: 'bar',
        stack: 'total',
        data: completedData,
        itemStyle: { color: '#2ecc71' }
      },
      {
        name: '进行中',
        type: 'bar',
        stack: 'total',
        data: inProgressData,
        itemStyle: { color: '#3498db' }
      },
      {
        name: '待办',
        type: 'bar',
        stack: 'total',
        data: todoData,
        itemStyle: { color: '#95a5a6' }
      }
    ]
  }
  
  chart.setOption(option)
}

const renderTaskCompletionChart = () => {
  if (!taskCompletionChart.value) return
  
  const chart = echarts.init(taskCompletionChart.value)
  charts.push(chart)
  
  const data = [
    { value: stats.value.completedTasks, name: '已完成', itemStyle: { color: '#2ecc71' } },
    { value: stats.value.inProgressTasks, name: '进行中', itemStyle: { color: '#3498db' } },
    { value: stats.value.todoTasks, name: '待办', itemStyle: { color: '#95a5a6' } }
  ]
  
  const option = {
    tooltip: {
      trigger: 'item',
      formatter: '{b}: {c} ({d}%)'
    },
    legend: {
      orient: 'vertical',
      left: 'left',
      top: 'center'
    },
    series: [
      {
        type: 'pie',
        radius: ['40%', '70%'],
        center: ['60%', '50%'],
        avoidLabelOverlap: false,
        itemStyle: {
          borderRadius: 10,
          borderColor: '#fff',
          borderWidth: 2
        },
        label: {
          show: false,
          position: 'center'
        },
        emphasis: {
          label: {
            show: true,
            fontSize: 16,
            fontWeight: 'bold'
          }
        },
        labelLine: {
          show: false
        },
        data: data
      }
    ]
  }
  
  chart.setOption(option)
}

const renderEstimatedHoursChart = () => {
  if (!estimatedHoursChart.value) return
  
  const chart = echarts.init(estimatedHoursChart.value)
  charts.push(chart)
  
  const colors = ['#3498db', '#2ecc71', '#f39c12', '#e74c3c', '#9b59b6', '#1abc9c']
  
  const data = memberStats.value
    .filter(m => m.estimatedHours > 0)
    .map((m, index) => ({
      value: m.estimatedHours.toFixed(1),
      name: m.username,
      itemStyle: { color: colors[index % colors.length] }
    }))
  
  const option = {
    tooltip: {
      trigger: 'item',
      formatter: '{b}: {c}小时 ({d}%)'
    },
    legend: {
      type: 'scroll',
      orient: 'horizontal',
      bottom: 0
    },
    series: [
      {
        type: 'pie',
        radius: '60%',
        center: ['50%', '45%'],
        data: data,
        emphasis: {
          itemStyle: {
            shadowBlur: 10,
            shadowOffsetX: 0,
            shadowColor: 'rgba(0, 0, 0, 0.5)'
          }
        }
      }
    ]
  }
  
  chart.setOption(option)
}

const renderActualHoursChart = () => {
  if (!actualHoursChart.value) return
  
  const chart = echarts.init(actualHoursChart.value)
  charts.push(chart)
  
  const colors = ['#2ecc71', '#3498db', '#f39c12', '#e74c3c', '#9b59b6', '#1abc9c']
  
  const data = memberStats.value
    .filter(m => m.actualHours > 0)
    .map((m, index) => ({
      value: m.actualHours.toFixed(1),
      name: m.username,
      itemStyle: { color: colors[index % colors.length] }
    }))
  
  if (data.length === 0) {
    data.push({ value: 1, name: '暂无数据', itemStyle: { color: '#bdc3c7' } })
  }
  
  const option = {
    tooltip: {
      trigger: 'item',
      formatter: '{b}: {c}小时 ({d}%)'
    },
    legend: {
      type: 'scroll',
      orient: 'horizontal',
      bottom: 0
    },
    series: [
      {
        type: 'pie',
        radius: '60%',
        center: ['50%', '45%'],
        data: data,
        emphasis: {
          itemStyle: {
            shadowBlur: 10,
            shadowOffsetX: 0,
            shadowColor: 'rgba(0, 0, 0, 0.5)'
          }
        }
      }
    ]
  }
  
  chart.setOption(option)
}

const renderHoursComparisonChart = () => {
  if (!hoursComparisonChart.value) return
  
  const chart = echarts.init(hoursComparisonChart.value)
  charts.push(chart)
  
  const names = memberStats.value.map(m => m.username)
  const estimatedData = memberStats.value.map(m => m.estimatedHours)
  const actualData = memberStats.value.map(m => m.actualHours)
  
  const option = {
    tooltip: {
      trigger: 'axis',
      axisPointer: { type: 'shadow' }
    },
    legend: {
      data: ['预计工时', '实际工时'],
      bottom: 0
    },
    grid: {
      left: '3%',
      right: '4%',
      bottom: '15%',
      top: '10%',
      containLabel: true
    },
    xAxis: {
      type: 'category',
      data: names
    },
    yAxis: {
      type: 'value',
      name: '工时（小时）'
    },
    series: [
      {
        name: '预计工时',
        type: 'bar',
        data: estimatedData,
        itemStyle: { color: '#3498db' }
      },
      {
        name: '实际工时',
        type: 'bar',
        data: actualData,
        itemStyle: { color: '#2ecc71' }
      }
    ]
  }
  
  chart.setOption(option)
}

const handleResize = () => {
  charts.forEach(chart => chart.resize())
}

onMounted(async () => {
  await loadProjects()
  await loadData()
  window.addEventListener('resize', handleResize)
})

onUnmounted(() => {
  charts.forEach(chart => chart.dispose())
  window.removeEventListener('resize', handleResize)
})
</script>

<style scoped>
.reports {
  min-height: 100%;
}

.filter-card {
  margin-bottom: 1.5rem;
}

.filter-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
  gap: 1rem;
}

.loading {
  text-align: center;
  padding: 3rem;
  color: #7f8c8d;
}

.stats-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
  gap: 1rem;
  margin-bottom: 1.5rem;
}

.stat-card {
  text-align: center;
}

.stat-number {
  font-size: 2.5rem;
  font-weight: bold;
  color: #3498db;
  margin: 0.5rem 0 0;
}

.stat-completed {
  color: #2ecc71;
}

.stat-in-progress {
  color: #3498db;
}

.stat-todo {
  color: #95a5a6;
}

.chart-row {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(400px, 1fr));
  gap: 1rem;
  margin-bottom: 1.5rem;
}

.chart-card {
  min-height: 350px;
}

.chart-container {
  width: 100%;
  height: 280px;
}

.detail-card {
  margin-top: 1.5rem;
}

.table-container {
  overflow-x: auto;
}

.data-table {
  width: 100%;
  border-collapse: collapse;
}

.data-table th,
.data-table td {
  padding: 0.75rem 1rem;
  text-align: left;
  border-bottom: 1px solid #eee;
}

.data-table th {
  background-color: #f8f9fa;
  font-weight: 600;
  color: #2c3e50;
}

.data-table tr:hover {
  background-color: #f8f9fa;
}

.text-completed {
  color: #2ecc71;
  font-weight: 600;
}

.text-in-progress {
  color: #3498db;
  font-weight: 600;
}

.text-todo {
  color: #95a5a6;
  font-weight: 600;
}

.empty-state {
  text-align: center;
  padding: 3rem;
  color: #7f8c8d;
}

.empty-state p {
  font-size: 1.1rem;
}

@media (max-width: 768px) {
  .chart-row {
    grid-template-columns: 1fr;
  }
  
  .stats-grid {
    grid-template-columns: repeat(2, 1fr);
  }
  
  .stat-number {
    font-size: 2rem;
  }
}
</style>
