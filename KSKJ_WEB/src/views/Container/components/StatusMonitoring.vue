<template>
  <div class="status-monitoring">
    <!-- 工具栏 -->
    <div class="toolbar">
      <div class="toolbar-left">
        <el-select
          v-model="monitoringMode"
          placeholder="监控模式"
          style="width: 150px;"
          @change="handleModeChange"
        >
          <el-option label="实时监控" value="realtime" />
          <el-option label="异常监控" value="exception" />
          <el-option label="性能分析" value="performance" />
        </el-select>
        <el-select
          v-model="timeRange"
          placeholder="时间范围"
          style="width: 120px;"
          @change="handleTimeRangeChange"
        >
          <el-option label="最近1小时" value="1h" />
          <el-option label="最近6小时" value="6h" />
          <el-option label="最近24小时" value="24h" />
          <el-option label="最近7天" value="7d" />
        </el-select>
        <el-button type="primary" @click="handleRefresh">
          <el-icon><Refresh /></el-icon>
          刷新
        </el-button>
      </div>
      <div class="toolbar-right">
        <el-button @click="handleAutoRefresh">
          <el-icon><Timer /></el-icon>
          {{ autoRefresh ? '停止自动刷新' : '开启自动刷新' }}
        </el-button>
        <el-button @click="handleExportReport">
          <el-icon><Download /></el-icon>
          导出报告
        </el-button>
      </div>
    </div>

    <!-- 实时监控模式 -->
    <div v-if="monitoringMode === 'realtime'">
      <!-- 状态概览 -->
      <el-row :gutter="20" class="status-overview">
        <el-col :span="6">
          <el-card class="status-card">
            <div class="status-item">
              <div class="status-icon online">
                <el-icon><CircleCheck /></el-icon>
              </div>
              <div class="status-content">
                <div class="status-title">在线料箱</div>
                <div class="status-value">{{ statusStats.online }}</div>
                <div class="status-change">
                  <span class="change-text">较昨日 +{{ statusStats.onlineChange }}</span>
                </div>
              </div>
            </div>
          </el-card>
        </el-col>
        <el-col :span="6">
          <el-card class="status-card">
            <div class="status-item">
              <div class="status-icon active">
                <el-icon><Loading /></el-icon>
              </div>
              <div class="status-content">
                <div class="status-title">活跃料箱</div>
                <div class="status-value">{{ statusStats.active }}</div>
                <div class="status-change">
                  <span class="change-text">较昨日 +{{ statusStats.activeChange }}</span>
                </div>
              </div>
            </div>
          </el-card>
        </el-col>
        <el-col :span="6">
          <el-card class="status-card">
            <div class="status-item">
              <div class="status-icon warning">
                <el-icon><Warning /></el-icon>
              </div>
              <div class="status-content">
                <div class="status-title">异常料箱</div>
                <div class="status-value">{{ statusStats.warning }}</div>
                <div class="status-change">
                  <span class="change-text error">较昨日 +{{ statusStats.warningChange }}</span>
                </div>
              </div>
            </div>
          </el-card>
        </el-col>
        <el-col :span="6">
          <el-card class="status-card">
            <div class="status-item">
              <div class="status-icon efficiency">
                <el-icon><TrendCharts /></el-icon>
              </div>
              <div class="status-content">
                <div class="status-title">系统效率</div>
                <div class="status-value">{{ statusStats.efficiency }}%</div>
                <div class="status-change">
                  <span class="change-text">较昨日 +{{ statusStats.efficiencyChange }}%</span>
                </div>
              </div>
            </div>
          </el-card>
        </el-col>
      </el-row>

      <!-- 实时状态表格 -->
      <el-card style="margin-top: 20px;">
        <template #header>
          <span>实时状态监控</span>
          <div style="float: right;">
            <el-button type="text" @click="handleToggleView">
              <el-icon><Grid /></el-icon>
              {{ viewMode === 'table' ? '卡片视图' : '表格视图' }}
            </el-button>
          </div>
        </template>

        <!-- 表格视图 -->
        <div v-if="viewMode === 'table'">
          <el-table
            :data="containerStatusList"
            v-loading="loading"
            style="width: 100%"
            :row-class-name="getRowClassName"
          >
            <el-table-column prop="id" label="料箱ID" width="120" />
            <el-table-column prop="status" label="状态" width="100">
              <template #default="{ row }">
                <el-tag size="small" :type="getStatusType(row.status)">
                  {{ getStatusText(row.status) }}
                </el-tag>
              </template>
            </el-table-column>
            <el-table-column prop="health" label="健康度" width="120">
              <template #default="{ row }">
                <el-progress
                  :percentage="row.health"
                  :color="getHealthColor(row.health)"
                  :stroke-width="8"
                />
              </template>
            </el-table-column>
            <el-table-column prop="temperature" label="温度" width="100">
              <template #default="{ row }">
                <span :class="getTemperatureClass(row.temperature)">
                  {{ row.temperature }}°C
                </span>
              </template>
            </el-table-column>
            <el-table-column prop="humidity" label="湿度" width="100">
              <template #default="{ row }">
                {{ row.humidity }}%
              </template>
            </el-table-column>
            <el-table-column prop="signal" label="信号强度" width="120">
              <template #default="{ row }">
                <el-progress
                  :percentage="row.signal"
                  :color="getSignalColor(row.signal)"
                  :stroke-width="6"
                />
              </template>
            </el-table-column>
            <el-table-column prop="lastHeartbeat" label="最后心跳" width="150">
              <template #default="{ row }">
                {{ formatTime(row.lastHeartbeat) }}
              </template>
            </el-table-column>
            <el-table-column prop="uptime" label="运行时长" width="120">
              <template #default="{ row }">
                {{ formatDuration(row.uptime) }}
              </template>
            </el-table-column>
            <el-table-column label="操作" width="150" fixed="right">
              <template #default="{ row }">
                <el-button type="text" size="small" @click="handleViewDetails(row)">详情</el-button>
                <el-button type="text" size="small" @click="handleDiagnose(row)">诊断</el-button>
                <el-button type="text" size="small" @click="handleReset(row)">重置</el-button>
              </template>
            </el-table-column>
          </el-table>
        </div>

        <!-- 卡片视图 -->
        <div v-else class="card-view">
          <el-row :gutter="20">
            <el-col :span="8" v-for="container in containerStatusList" :key="container.id">
              <el-card class="container-status-card" :class="getCardStatusClass(container)">
                <div class="card-header">
                  <span class="container-id">{{ container.id }}</span>
                  <el-tag size="small" :type="getStatusType(container.status)">
                    {{ getStatusText(container.status) }}
                  </el-tag>
                </div>
                <div class="card-metrics">
                  <div class="metric-item">
                    <span class="metric-label">健康度:</span>
                    <el-progress
                      :percentage="container.health"
                      :color="getHealthColor(container.health)"
                      :stroke-width="6"
                      style="width: 80px;"
                    />
                  </div>
                  <div class="metric-item">
                    <span class="metric-label">温度:</span>
                    <span :class="getTemperatureClass(container.temperature)">
                      {{ container.temperature }}°C
                    </span>
                  </div>
                  <div class="metric-item">
                    <span class="metric-label">信号:</span>
                    <el-progress
                      :percentage="container.signal"
                      :color="getSignalColor(container.signal)"
                      :stroke-width="6"
                      style="width: 60px;"
                    />
                  </div>
                  <div class="metric-item">
                    <span class="metric-label">运行:</span>
                    <span>{{ formatDuration(container.uptime) }}</span>
                  </div>
                </div>
                <div class="card-actions">
                  <el-button type="text" size="small" @click="handleViewDetails(container)">详情</el-button>
                  <el-button type="text" size="small" @click="handleDiagnose(container)">诊断</el-button>
                  <el-button type="text" size="small" @click="handleReset(container)">重置</el-button>
                </div>
              </el-card>
            </el-col>
          </el-row>
        </div>
      </el-card>

      <!-- 实时图表 -->
      <el-row :gutter="20" style="margin-top: 20px;">
        <el-col :span="12">
          <el-card>
            <template #header>
              <span>状态分布</span>
            </template>
            <div ref="statusChart" style="height: 300px;"></div>
          </el-card>
        </el-col>
        <el-col :span="12">
          <el-card>
            <template #header>
              <span>健康度趋势</span>
            </template>
            <div ref="healthChart" style="height: 300px;"></div>
          </el-card>
        </el-col>
      </el-row>
    </div>

    <!-- 异常监控模式 -->
    <div v-if="monitoringMode === 'exception'">
      <!-- 异常统计 -->
      <el-row :gutter="20" class="exception-stats">
        <el-col :span="6">
          <el-card class="exception-card critical">
            <div class="exception-item">
              <div class="exception-icon">
                <el-icon><CircleCloseFilled /></el-icon>
              </div>
              <div class="exception-content">
                <div class="exception-title">严重异常</div>
                <div class="exception-value">{{ exceptionStats.critical }}</div>
              </div>
            </div>
          </el-card>
        </el-col>
        <el-col :span="6">
          <el-card class="exception-card warning">
            <div class="exception-item">
              <div class="exception-icon">
                <el-icon><WarningFilled /></el-icon>
              </div>
              <div class="exception-content">
                <div class="exception-title">警告异常</div>
                <div class="exception-value">{{ exceptionStats.warning }}</div>
              </div>
            </div>
          </el-card>
        </el-col>
        <el-col :span="6">
          <el-card class="exception-card info">
            <div class="exception-item">
              <div class="exception-icon">
                <el-icon><InfoFilled /></el-icon>
              </div>
              <div class="exception-content">
                <div class="exception-title">信息异常</div>
                <div class="exception-value">{{ exceptionStats.info }}</div>
              </div>
            </div>
          </el-card>
        </el-col>
        <el-col :span="6">
          <el-card class="exception-card resolved">
            <div class="exception-item">
              <div class="exception-icon">
                <el-icon><CircleCheckFilled /></el-icon>
              </div>
              <div class="exception-content">
                <div class="exception-title">已解决</div>
                <div class="exception-value">{{ exceptionStats.resolved }}</div>
              </div>
            </div>
          </el-card>
        </el-col>
      </el-row>

      <!-- 异常列表 -->
      <el-card style="margin-top: 20px;">
        <template #header>
          <span>异常事件列表</span>
        </template>
        <el-table :data="exceptionList" style="width: 100%">
          <el-table-column prop="id" label="异常ID" width="120" />
          <el-table-column prop="containerId" label="料箱ID" width="120" />
          <el-table-column prop="type" label="异常类型" width="120">
            <template #default="{ row }">
              <el-tag size="small" :type="getExceptionType(row.level)">
                {{ row.type }}
              </el-tag>
            </template>
          </el-table-column>
          <el-table-column prop="level" label="严重程度" width="100">
            <template #default="{ row }">
              <el-tag size="small" :type="getExceptionType(row.level)">
                {{ getExceptionText(row.level) }}
              </el-tag>
            </template>
          </el-table-column>
          <el-table-column prop="description" label="异常描述" min-width="200" />
          <el-table-column prop="occurTime" label="发生时间" width="150">
            <template #default="{ row }">
              {{ formatTime(row.occurTime) }}
            </template>
          </el-table-column>
          <el-table-column prop="status" label="处理状态" width="100">
            <template #default="{ row }">
              <el-tag size="small" :type="row.status === 'resolved' ? 'success' : 'warning'">
                {{ row.status === 'resolved' ? '已解决' : '待处理' }}
              </el-tag>
            </template>
          </el-table-column>
          <el-table-column label="操作" width="150">
            <template #default="{ row }">
              <el-button type="text" size="small" @click="handleViewException(row)">详情</el-button>
              <el-button 
                type="text" 
                size="small" 
                @click="handleResolveException(row)"
                v-if="row.status !== 'resolved'"
              >
                解决
              </el-button>
            </template>
          </el-table-column>
        </el-table>
      </el-card>

      <!-- 异常趋势图 -->
      <el-card style="margin-top: 20px;">
        <template #header>
          <span>异常趋势分析</span>
        </template>
        <div ref="exceptionChart" style="height: 400px;"></div>
      </el-card>
    </div>

    <!-- 性能分析模式 -->
    <div v-if="monitoringMode === 'performance'">
      <!-- 性能指标 -->
      <el-row :gutter="20" class="performance-metrics">
        <el-col :span="8">
          <el-card>
            <template #header>
              <span>响应时间</span>
            </template>
            <div class="metric-display">
              <div class="metric-value">{{ performanceMetrics.responseTime }}ms</div>
              <div class="metric-trend">
                <span :class="performanceMetrics.responseTimeTrend > 0 ? 'trend-up' : 'trend-down'">
                  {{ performanceMetrics.responseTimeTrend > 0 ? '↑' : '↓' }}
                  {{ Math.abs(performanceMetrics.responseTimeTrend) }}%
                </span>
              </div>
            </div>
          </el-card>
        </el-col>
        <el-col :span="8">
          <el-card>
            <template #header>
              <span>吞吐量</span>
            </template>
            <div class="metric-display">
              <div class="metric-value">{{ performanceMetrics.throughput }}/h</div>
              <div class="metric-trend">
                <span :class="performanceMetrics.throughputTrend > 0 ? 'trend-up' : 'trend-down'">
                  {{ performanceMetrics.throughputTrend > 0 ? '↑' : '↓' }}
                  {{ Math.abs(performanceMetrics.throughputTrend) }}%
                </span>
              </div>
            </div>
          </el-card>
        </el-col>
        <el-col :span="8">
          <el-card>
            <template #header>
              <span>可用性</span>
            </template>
            <div class="metric-display">
              <div class="metric-value">{{ performanceMetrics.availability }}%</div>
              <div class="metric-trend">
                <span :class="performanceMetrics.availabilityTrend > 0 ? 'trend-up' : 'trend-down'">
                  {{ performanceMetrics.availabilityTrend > 0 ? '↑' : '↓' }}
                  {{ Math.abs(performanceMetrics.availabilityTrend) }}%
                </span>
              </div>
            </div>
          </el-card>
        </el-col>
      </el-row>

      <!-- 性能图表 -->
      <el-row :gutter="20" style="margin-top: 20px;">
        <el-col :span="24">
          <el-card>
            <template #header>
              <span>性能趋势分析</span>
            </template>
            <div ref="performanceChart" style="height: 400px;"></div>
          </el-card>
        </el-col>
      </el-row>

      <!-- 性能详情表格 -->
      <el-card style="margin-top: 20px;">
        <template #header>
          <span>性能详情</span>
        </template>
        <el-table :data="performanceDetails" style="width: 100%">
          <el-table-column prop="containerId" label="料箱ID" width="120" />
          <el-table-column prop="responseTime" label="响应时间" width="120">
            <template #default="{ row }">
              {{ row.responseTime }}ms
            </template>
          </el-table-column>
          <el-table-column prop="throughput" label="处理量" width="120">
            <template #default="{ row }">
              {{ row.throughput }}/h
            </template>
          </el-table-column>
          <el-table-column prop="errorRate" label="错误率" width="120">
            <template #default="{ row }">
              <span :class="row.errorRate > 5 ? 'error-rate-high' : 'error-rate-normal'">
                {{ row.errorRate }}%
              </span>
            </template>
          </el-table-column>
          <el-table-column prop="cpuUsage" label="CPU使用率" width="120">
            <template #default="{ row }">
              {{ row.cpuUsage }}%
            </template>
          </el-table-column>
          <el-table-column prop="memoryUsage" label="内存使用率" width="120">
            <template #default="{ row }">
              {{ row.memoryUsage }}%
            </template>
          </el-table-column>
          <el-table-column prop="lastUpdate" label="最后更新" width="150">
            <template #default="{ row }">
              {{ formatTime(row.lastUpdate) }}
            </template>
          </el-table-column>
          <el-table-column label="操作" width="100">
            <template #default="{ row }">
              <el-button type="text" size="small" @click="handleOptimize(row)">优化</el-button>
            </template>
          </el-table-column>
        </el-table>
      </el-card>
    </div>

    <!-- 详情对话框 -->
    <el-dialog v-model="detailVisible" title="料箱状态详情" width="800px">
      <div v-if="currentContainer">
        <el-descriptions :column="2" border>
          <el-descriptions-item label="料箱ID">{{ currentContainer.id }}</el-descriptions-item>
          <el-descriptions-item label="状态">
            <el-tag :type="getStatusType(currentContainer.status)">
              {{ getStatusText(currentContainer.status) }}
            </el-tag>
          </el-descriptions-item>
          <el-descriptions-item label="健康度">
            <el-progress
              :percentage="currentContainer.health"
              :color="getHealthColor(currentContainer.health)"
            />
          </el-descriptions-item>
          <el-descriptions-item label="温度">
            <span :class="getTemperatureClass(currentContainer.temperature)">
              {{ currentContainer.temperature }}°C
            </span>
          </el-descriptions-item>
          <el-descriptions-item label="湿度">{{ currentContainer.humidity }}%</el-descriptions-item>
          <el-descriptions-item label="信号强度">{{ currentContainer.signal }}%</el-descriptions-item>
          <el-descriptions-item label="运行时长">{{ formatDuration(currentContainer.uptime) }}</el-descriptions-item>
          <el-descriptions-item label="最后心跳">{{ formatTime(currentContainer.lastHeartbeat) }}</el-descriptions-item>
        </el-descriptions>

        <!-- 实时数据图表 -->
        <el-card style="margin-top: 20px;">
          <template #header>
            <span>实时监控数据</span>
          </template>
          <div ref="realtimeChart" style="height: 300px;"></div>
        </el-card>
      </div>
    </el-dialog>

    <!-- 诊断对话框 -->
    <el-dialog v-model="diagnoseVisible" title="系统诊断" width="600px">
      <div v-if="currentContainer">
        <div class="diagnose-header">
          <span>料箱: {{ currentContainer.id }}</span>
          <el-button type="primary" size="small" @click="handleRunDiagnose">
            <el-icon><Tools /></el-icon>
            运行诊断
          </el-button>
        </div>
        
        <div class="diagnose-results" v-if="diagnoseResults.length > 0">
          <div
            v-for="result in diagnoseResults"
            :key="result.id"
            class="diagnose-item"
            :class="result.level"
          >
            <div class="diagnose-icon">
              <el-icon v-if="result.level === 'success'"><CircleCheckFilled /></el-icon>
              <el-icon v-else-if="result.level === 'warning'"><WarningFilled /></el-icon>
              <el-icon v-else><CircleCloseFilled /></el-icon>
            </div>
            <div class="diagnose-content">
              <div class="diagnose-title">{{ result.title }}</div>
              <div class="diagnose-description">{{ result.description }}</div>
              <div class="diagnose-suggestion" v-if="result.suggestion">
                建议: {{ result.suggestion }}
              </div>
            </div>
          </div>
        </div>
        
        <div v-else class="no-diagnose">
          <el-empty description="点击运行诊断按钮开始检测" />
        </div>
      </div>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted, onUnmounted, reactive, computed, nextTick } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import { use } from 'echarts/core'
import { CanvasRenderer } from 'echarts/renderers'
import { PieChart, LineChart, BarChart } from 'echarts/charts'
import { TitleComponent, TooltipComponent, LegendComponent, GridComponent } from 'echarts/components'
import * as echarts from 'echarts'
import { containerApi } from '@/api'

use([
  CanvasRenderer,
  PieChart,
  LineChart,
  BarChart,
  TitleComponent,
  TooltipComponent,
  LegendComponent,
  GridComponent
])

// 响应式数据
const monitoringMode = ref('realtime')
const timeRange = ref('1h')
const viewMode = ref('table')
const autoRefresh = ref(false)
const loading = ref(false)
const detailVisible = ref(false)
const diagnoseVisible = ref(false)
const currentContainer = ref<any>(null)

// 图表引用
const statusChart = ref()
const healthChart = ref()
const exceptionChart = ref()
const performanceChart = ref()
const realtimeChart = ref()

// 数据
const containerStatusList = ref<any[]>([])
const exceptionList = ref<any[]>([])
const performanceDetails = ref<any[]>([])
const diagnoseResults = ref<any[]>([])

// 定时器
let refreshTimer: NodeJS.Timeout | null = null

// 统计数据
const statusStats = reactive({
  online: 0,
  active: 0,
  warning: 0,
  efficiency: 0,
  onlineChange: 0,
  activeChange: 0,
  warningChange: 0,
  efficiencyChange: 0
})

const exceptionStats = reactive({
  critical: 0,
  warning: 0,
  info: 0,
  resolved: 0
})

const performanceMetrics = reactive({
  responseTime: 0,
  throughput: 0,
  availability: 0,
  responseTimeTrend: 0,
  throughputTrend: 0,
  availabilityTrend: 0
})

// 工具函数
const getStatusText = (status: string) => {
  const map: Record<string, string> = {
    online: '在线',
    offline: '离线',
    active: '活跃',
    idle: '空闲',
    warning: '异常',
    error: '错误'
  }
  return map[status] || status
}

const getStatusType = (status: string) => {
  const map: Record<string, string> = {
    online: 'success',
    offline: 'info',
    active: 'primary',
    idle: 'warning',
    warning: 'warning',
    error: 'danger'
  }
  return map[status] || 'info'
}

const getHealthColor = (health: number) => {
  if (health >= 80) return '#67c23a'
  if (health >= 60) return '#e6a23c'
  return '#f56c6c'
}

const getSignalColor = (signal: number) => {
  if (signal >= 80) return '#67c23a'
  if (signal >= 60) return '#e6a23c'
  return '#f56c6c'
}

const getTemperatureClass = (temperature: number) => {
  if (temperature > 40) return 'temperature-high'
  if (temperature < 0) return 'temperature-low'
  return 'temperature-normal'
}

const getRowClassName = ({ row }: any) => {
  if (row.health < 60) return 'warning-row'
  if (row.temperature > 40 || row.temperature < 0) return 'danger-row'
  return ''
}

const getCardStatusClass = (container: any) => {
  if (container.health < 60) return 'status-warning'
  if (container.temperature > 40 || container.temperature < 0) return 'status-danger'
  return 'status-normal'
}

const getExceptionType = (level: string) => {
  const map: Record<string, string> = {
    critical: 'danger',
    warning: 'warning',
    info: 'info'
  }
  return map[level] || 'info'
}

const getExceptionText = (level: string) => {
  const map: Record<string, string> = {
    critical: '严重',
    warning: '警告',
    info: '信息'
  }
  return map[level] || level
}

const formatTime = (time: string) => {
  if (!time) return ''
  return new Date(time).toLocaleString()
}

const formatDuration = (seconds: number) => {
  const hours = Math.floor(seconds / 3600)
  const minutes = Math.floor((seconds % 3600) / 60)
  return `${hours}h ${minutes}m`
}

// 事件处理
const handleModeChange = () => {
  loadData()
  nextTick(() => {
    drawCharts()
  })
}

const handleTimeRangeChange = () => {
  loadData()
}

const handleRefresh = () => {
  loadData()
  ElMessage.success('数据已刷新')
}

const handleAutoRefresh = () => {
  autoRefresh.value = !autoRefresh.value
  if (autoRefresh.value) {
    startAutoRefresh()
  } else {
    stopAutoRefresh()
  }
}

const handleExportReport = () => {
  ElMessage.info('导出报告功能开发中')
}

const handleToggleView = () => {
  viewMode.value = viewMode.value === 'table' ? 'card' : 'table'
}

const handleViewDetails = (container: any) => {
  currentContainer.value = container
  detailVisible.value = true
  nextTick(() => {
    drawRealtimeChart()
  })
}

const handleDiagnose = (container: any) => {
  currentContainer.value = container
  diagnoseResults.value = []
  diagnoseVisible.value = true
}

const handleReset = async (container: any) => {
  try {
    await ElMessageBox.confirm(
      `确定要重置料箱 "${container.id}" 吗？`,
      '确认重置',
      {
        confirmButtonText: '确定',
        cancelButtonText: '取消',
        type: 'warning'
      }
    )
    
    ElMessage.success('重置成功')
    loadData()
  } catch (error) {
    if (error !== 'cancel') {
      ElMessage.error('重置失败')
    }
  }
}

const handleViewException = (exception: any) => {
  ElMessage.info('查看异常详情功能开发中')
}

const handleResolveException = async (exception: any) => {
  try {
    await ElMessageBox.confirm(
      `确定要标记异常 "${exception.id}" 为已解决吗？`,
      '确认解决',
      {
        confirmButtonText: '确定',
        cancelButtonText: '取消',
        type: 'info'
      }
    )
    
    exception.status = 'resolved'
    ElMessage.success('异常已标记为解决')
    loadData()
  } catch (error) {
    if (error !== 'cancel') {
      ElMessage.error('操作失败')
    }
  }
}

const handleOptimize = (container: any) => {
  ElMessage.info('性能优化功能开发中')
}

const handleRunDiagnose = () => {
  // 模拟诊断过程
  diagnoseResults.value = [
    {
      id: 1,
      level: 'success',
      title: '网络连接',
      description: '网络连接正常，信号强度良好',
      suggestion: ''
    },
    {
      id: 2,
      level: 'warning',
      title: '温度检测',
      description: '当前温度偏高，可能影响设备性能',
      suggestion: '检查散热系统，确保通风良好'
    },
    {
      id: 3,
      level: 'success',
      title: '存储空间',
      description: '存储空间充足，使用率正常',
      suggestion: ''
    },
    {
      id: 4,
      level: 'error',
      title: '传感器状态',
      description: '部分传感器响应异常',
      suggestion: '联系技术人员检查传感器硬件'
    }
  ]
}

// 自动刷新
const startAutoRefresh = () => {
  if (refreshTimer) {
    clearInterval(refreshTimer)
  }
  
  refreshTimer = setInterval(() => {
    loadData()
  }, 30000) // 每30秒刷新一次
}

const stopAutoRefresh = () => {
  if (refreshTimer) {
    clearInterval(refreshTimer)
    refreshTimer = null
  }
}

// 图表绘制
const drawCharts = () => {
  if (monitoringMode.value === 'realtime') {
    drawStatusChart()
    drawHealthChart()
  } else if (monitoringMode.value === 'exception') {
    drawExceptionChart()
  } else if (monitoringMode.value === 'performance') {
    drawPerformanceChart()
  }
}

const drawStatusChart = () => {
  if (!statusChart.value) return
  
  const chart = echarts.init(statusChart.value)
  
  const option = {
    title: {
      text: '料箱状态分布',
      left: 'center'
    },
    tooltip: {
      trigger: 'item',
      formatter: '{a} <br/>{b}: {c} ({d}%)'
    },
    legend: {
      orient: 'vertical',
      left: 'left'
    },
    series: [
      {
        name: '状态分布',
        type: 'pie',
        radius: '50%',
        data: [
          { value: statusStats.online, name: '在线' },
          { value: statusStats.active, name: '活跃' },
          { value: statusStats.warning, name: '异常' },
          { value: 10, name: '离线' }
        ],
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

const drawHealthChart = () => {
  if (!healthChart.value) return
  
  const chart = echarts.init(healthChart.value)
  
  const hours = []
  const healthData = []
  
  for (let i = 23; i >= 0; i--) {
    const hour = new Date(Date.now() - i * 60 * 60 * 1000).getHours()
    hours.push(`${hour}:00`)
    healthData.push(Math.floor(Math.random() * 20) + 80)
  }
  
  const option = {
    title: {
      text: '健康度趋势',
      left: 'center'
    },
    tooltip: {
      trigger: 'axis'
    },
    xAxis: {
      type: 'category',
      data: hours
    },
    yAxis: {
      type: 'value',
      min: 0,
      max: 100
    },
    series: [
      {
        name: '平均健康度',
        type: 'line',
        data: healthData,
        smooth: true,
        lineStyle: { color: '#1890ff' },
        areaStyle: { color: 'rgba(24, 144, 255, 0.1)' }
      }
    ]
  }
  
  chart.setOption(option)
}

const drawExceptionChart = () => {
  if (!exceptionChart.value) return
  
  const chart = echarts.init(exceptionChart.value)
  
  const days = []
  const criticalData = []
  const warningData = []
  const infoData = []
  
  for (let i = 6; i >= 0; i--) {
    const date = new Date(Date.now() - i * 24 * 60 * 60 * 1000)
    days.push(`${date.getMonth() + 1}/${date.getDate()}`)
    criticalData.push(Math.floor(Math.random() * 5))
    warningData.push(Math.floor(Math.random() * 10) + 5)
    infoData.push(Math.floor(Math.random() * 15) + 10)
  }
  
  const option = {
    title: {
      text: '异常趋势分析',
      left: 'center'
    },
    tooltip: {
      trigger: 'axis'
    },
    legend: {
      data: ['严重异常', '警告异常', '信息异常']
    },
    xAxis: {
      type: 'category',
      data: days
    },
    yAxis: {
      type: 'value'
    },
    series: [
      {
        name: '严重异常',
        type: 'bar',
        data: criticalData,
        itemStyle: { color: '#f56c6c' }
      },
      {
        name: '警告异常',
        type: 'bar',
        data: warningData,
        itemStyle: { color: '#e6a23c' }
      },
      {
        name: '信息异常',
        type: 'bar',
        data: infoData,
        itemStyle: { color: '#409eff' }
      }
    ]
  }
  
  chart.setOption(option)
}

const drawPerformanceChart = () => {
  if (!performanceChart.value) return
  
  const chart = echarts.init(performanceChart.value)
  
  const hours = []
  const responseTimeData = []
  const throughputData = []
  const availabilityData = []
  
  for (let i = 23; i >= 0; i--) {
    const hour = new Date(Date.now() - i * 60 * 60 * 1000).getHours()
    hours.push(`${hour}:00`)
    responseTimeData.push(Math.floor(Math.random() * 50) + 100)
    throughputData.push(Math.floor(Math.random() * 20) + 80)
    availabilityData.push(Math.floor(Math.random() * 5) + 95)
  }
  
  const option = {
    title: {
      text: '性能趋势分析',
      left: 'center'
    },
    tooltip: {
      trigger: 'axis'
    },
    legend: {
      data: ['响应时间(ms)', '吞吐量(/h)', '可用性(%)']
    },
    xAxis: {
      type: 'category',
      data: hours
    },
    yAxis: [
      {
        type: 'value',
        name: '响应时间(ms)',
        position: 'left'
      },
      {
        type: 'value',
        name: '吞吐量/可用性',
        position: 'right'
      }
    ],
    series: [
      {
        name: '响应时间(ms)',
        type: 'line',
        yAxisIndex: 0,
        data: responseTimeData,
        lineStyle: { color: '#f56c6c' }
      },
      {
        name: '吞吐量(/h)',
        type: 'line',
        yAxisIndex: 1,
        data: throughputData,
        lineStyle: { color: '#67c23a' }
      },
      {
        name: '可用性(%)',
        type: 'line',
        yAxisIndex: 1,
        data: availabilityData,
        lineStyle: { color: '#409eff' }
      }
    ]
  }
  
  chart.setOption(option)
}

const drawRealtimeChart = () => {
  if (!realtimeChart.value) return
  
  const chart = echarts.init(realtimeChart.value)
  
  const times = []
  const temperatureData = []
  const humidityData = []
  const signalData = []
  
  for (let i = 59; i >= 0; i--) {
    const time = new Date(Date.now() - i * 60 * 1000)
    times.push(`${time.getHours()}:${time.getMinutes().toString().padStart(2, '0')}`)
    temperatureData.push(Math.floor(Math.random() * 10) + 20)
    humidityData.push(Math.floor(Math.random() * 20) + 40)
    signalData.push(Math.floor(Math.random() * 20) + 80)
  }
  
  const option = {
    title: {
      text: '实时监控数据',
      left: 'center'
    },
    tooltip: {
      trigger: 'axis'
    },
    legend: {
      data: ['温度(°C)', '湿度(%)', '信号强度(%)']
    },
    xAxis: {
      type: 'category',
      data: times
    },
    yAxis: {
      type: 'value'
    },
    series: [
      {
        name: '温度(°C)',
        type: 'line',
        data: temperatureData,
        smooth: true,
        lineStyle: { color: '#f56c6c' }
      },
      {
        name: '湿度(%)',
        type: 'line',
        data: humidityData,
        smooth: true,
        lineStyle: { color: '#409eff' }
      },
      {
        name: '信号强度(%)',
        type: 'line',
        data: signalData,
        smooth: true,
        lineStyle: { color: '#67c23a' }
      }
    ]
  }
  
  chart.setOption(option)
}

// 数据加载
const loadData = async () => {
  loading.value = true
  try {
    const response = await containerApi.getList()
    
    // 模拟状态监控数据
    containerStatusList.value = response.data.list.map(container => ({
      ...container,
      health: Math.floor(Math.random() * 40) + 60,
      temperature: Math.floor(Math.random() * 30) + 15,
      humidity: Math.floor(Math.random() * 30) + 40,
      signal: Math.floor(Math.random() * 40) + 60,
      lastHeartbeat: new Date().toISOString(),
      uptime: Math.floor(Math.random() * 86400) + 3600
    }))
    
    // 更新统计数据
    statusStats.online = containerStatusList.value.filter(c => c.health > 80).length
    statusStats.active = containerStatusList.value.filter(c => c.health > 60 && c.health <= 80).length
    statusStats.warning = containerStatusList.value.filter(c => c.health <= 60).length
    statusStats.efficiency = Math.floor(Math.random() * 10) + 85
    statusStats.onlineChange = Math.floor(Math.random() * 10) + 1
    statusStats.activeChange = Math.floor(Math.random() * 5) + 1
    statusStats.warningChange = Math.floor(Math.random() * 3) + 1
    statusStats.efficiencyChange = Math.floor(Math.random() * 3) + 1
    
    // 模拟异常数据
    if (monitoringMode.value === 'exception') {
      exceptionList.value = [
        {
          id: 'EX001',
          containerId: 'C001',
          type: '温度异常',
          level: 'warning',
          description: '温度超过正常范围',
          occurTime: new Date().toISOString(),
          status: 'pending'
        },
        {
          id: 'EX002',
          containerId: 'C002',
          type: '网络异常',
          level: 'critical',
          description: '网络连接中断',
          occurTime: new Date(Date.now() - 60000).toISOString(),
          status: 'pending'
        }
      ]
      
      exceptionStats.critical = exceptionList.value.filter(e => e.level === 'critical').length
      exceptionStats.warning = exceptionList.value.filter(e => e.level === 'warning').length
      exceptionStats.info = exceptionList.value.filter(e => e.level === 'info').length
      exceptionStats.resolved = Math.floor(Math.random() * 10) + 5
    }
    
    // 模拟性能数据
    if (monitoringMode.value === 'performance') {
      performanceMetrics.responseTime = Math.floor(Math.random() * 50) + 100
      performanceMetrics.throughput = Math.floor(Math.random() * 20) + 80
      performanceMetrics.availability = Math.floor(Math.random() * 5) + 95
      performanceMetrics.responseTimeTrend = Math.floor(Math.random() * 10) - 5
      performanceMetrics.throughputTrend = Math.floor(Math.random() * 10) - 5
      performanceMetrics.availabilityTrend = Math.floor(Math.random() * 4) - 2
      
      performanceDetails.value = containerStatusList.value.map(container => ({
        containerId: container.id,
        responseTime: Math.floor(Math.random() * 100) + 50,
        throughput: Math.floor(Math.random() * 30) + 70,
        errorRate: Math.floor(Math.random() * 10),
        cpuUsage: Math.floor(Math.random() * 50) + 30,
        memoryUsage: Math.floor(Math.random() * 40) + 40,
        lastUpdate: new Date().toISOString()
      }))
    }
    
    nextTick(() => {
      drawCharts()
    })
  } catch (error) {
    console.error('加载监控数据失败:', error)
    ElMessage.error('加载数据失败')
  } finally {
    loading.value = false
  }
}

onMounted(() => {
  loadData()
})

onUnmounted(() => {
  stopAutoRefresh()
})
</script>

<style scoped>
.status-monitoring {
  padding: 0;
}

.toolbar {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 20px;
  padding: 16px;
  background: #f8f9fa;
  border-radius: 8px;
}

.toolbar-left {
  display: flex;
  align-items: center;
  gap: 12px;
}

.toolbar-right {
  display: flex;
  gap: 8px;
}

.status-overview {
  margin-bottom: 20px;
}

.status-card {
  height: 120px;
}

.status-item {
  display: flex;
  align-items: center;
  height: 100%;
  padding: 20px;
}

.status-icon {
  width: 60px;
  height: 60px;
  border-radius: 50%;
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 24px;
  color: white;
  margin-right: 16px;
}

.status-icon.online {
  background: #52c41a;
}

.status-icon.active {
  background: #1890ff;
}

.status-icon.warning {
  background: #faad14;
}

.status-icon.efficiency {
  background: #722ed1;
}

.status-content {
  flex: 1;
}

.status-title {
  font-size: 14px;
  color: #666;
  margin-bottom: 8px;
}

.status-value {
  font-size: 28px;
  font-weight: bold;
  color: #333;
  margin-bottom: 4px;
}

.status-change {
  font-size: 12px;
}

.change-text {
  color: #52c41a;
}

.change-text.error {
  color: #f56c6c;
}

.card-view {
  min-height: 400px;
}

.container-status-card {
  margin-bottom: 20px;
  transition: all 0.3s ease;
}

.container-status-card:hover {
  box-shadow: 0 4px 12px rgba(0, 0, 0, 0.15);
}

.container-status-card.status-normal {
  border-left: 4px solid #52c41a;
}

.container-status-card.status-warning {
  border-left: 4px solid #faad14;
}

.container-status-card.status-danger {
  border-left: 4px solid #f56c6c;
}

.card-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 12px;
}

.container-id {
  font-weight: bold;
  font-size: 16px;
}

.card-metrics {
  margin-bottom: 12px;
}

.metric-item {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 8px;
  font-size: 13px;
}

.metric-label {
  color: #666;
}

.card-actions {
  display: flex;
  gap: 8px;
}

.temperature-high {
  color: #f56c6c;
  font-weight: bold;
}

.temperature-low {
  color: #409eff;
  font-weight: bold;
}

.temperature-normal {
  color: #333;
}

:deep(.warning-row) {
  background-color: #fdf6ec;
}

:deep(.danger-row) {
  background-color: #fef0f0;
}

.exception-stats {
  margin-bottom: 20px;
}

.exception-card {
  height: 120px;
}

.exception-card.critical {
  border-left: 4px solid #f56c6c;
}

.exception-card.warning {
  border-left: 4px solid #e6a23c;
}

.exception-card.info {
  border-left: 4px solid #409eff;
}

.exception-card.resolved {
  border-left: 4px solid #67c23a;
}

.exception-item {
  display: flex;
  align-items: center;
  height: 100%;
  padding: 20px;
}

.exception-icon {
  width: 60px;
  height: 60px;
  border-radius: 50%;
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 24px;
  color: white;
  margin-right: 16px;
}

.exception-card.critical .exception-icon {
  background: #f56c6c;
}

.exception-card.warning .exception-icon {
  background: #e6a23c;
}

.exception-card.info .exception-icon {
  background: #409eff;
}

.exception-card.resolved .exception-icon {
  background: #67c23a;
}

.exception-content {
  flex: 1;
}

.exception-title {
  font-size: 14px;
  color: #666;
  margin-bottom: 8px;
}

.exception-value {
  font-size: 28px;
  font-weight: bold;
  color: #333;
}

.performance-metrics {
  margin-bottom: 20px;
}

.metric-display {
  text-align: center;
  padding: 20px;
}

.metric-value {
  font-size: 32px;
  font-weight: bold;
  color: #333;
  margin-bottom: 8px;
}

.metric-trend {
  font-size: 14px;
}

.trend-up {
  color: #52c41a;
}

.trend-down {
  color: #f56c6c;
}

.error-rate-high {
  color: #f56c6c;
  font-weight: bold;
}

.error-rate-normal {
  color: #333;
}

.diagnose-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 20px;
  font-weight: 500;
}

.diagnose-results {
  max-height: 400px;
  overflow-y: auto;
}

.diagnose-item {
  display: flex;
  align-items: flex-start;
  padding: 16px;
  margin-bottom: 12px;
  border-radius: 8px;
  border-left: 4px solid #e8e8e8;
}

.diagnose-item.success {
  background: #f6ffed;
  border-left-color: #52c41a;
}

.diagnose-item.warning {
  background: #fffbe6;
  border-left-color: #faad14;
}

.diagnose-item.error {
  background: #fff2f0;
  border-left-color: #f56c6c;
}

.diagnose-icon {
  margin-right: 12px;
  font-size: 20px;
}

.diagnose-item.success .diagnose-icon {
  color: #52c41a;
}

.diagnose-item.warning .diagnose-icon {
  color: #faad14;
}

.diagnose-item.error .diagnose-icon {
  color: #f56c6c;
}

.diagnose-content {
  flex: 1;
}

.diagnose-title {
  font-weight: 500;
  margin-bottom: 4px;
}

.diagnose-description {
  color: #666;
  font-size: 13px;
  margin-bottom: 4px;
}

.diagnose-suggestion {
  color: #1890ff;
  font-size: 12px;
}

.no-diagnose {
  text-align: center;
  padding: 40px;
}
</style> 