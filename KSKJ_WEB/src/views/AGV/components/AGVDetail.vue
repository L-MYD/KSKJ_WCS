<template>
  <div class="agv-detail">
    <!-- 顶部状态卡片 -->
    <div class="status-overview">
      <div class="status-card primary-card" :class="getStatusClass(agv.status)">
        <div class="card-glow"></div>
                  <div class="status-icon">
           <el-icon size="48"><Setting /></el-icon>
          </div>
        <div class="status-info">
          <h2>{{ agv.psname }}</h2>
          <div class="status-badge">
            <el-tag :type="getStatusType(agv.status)" size="large" effect="dark">
              {{ getStatusText(agv.status) }}
            </el-tag>
          </div>
          <div class="agv-id">AGV-{{ agv.id }}</div>
        </div>
        <div class="status-metrics">
          <div class="metric-item">
            <div class="metric-value">{{ agv.batterylevel }}%</div>
            <div class="metric-label">电量</div>
            <div class="metric-bar">
              <div class="metric-fill" :style="{ width: agv.batterylevel + '%', backgroundColor: getBatteryColor(agv.batterylevel) }"></div>
            </div>
          </div>
          <!-- <div class="metric-item">
            <div class="metric-value">{{ agv.signal }}%</div>
            <div class="metric-label">信号</div>
            <div class="metric-bar">
              <div class="metric-fill" :style="{ width: agv.signal + '%', backgroundColor: getSignalColor(agv.signal) }"></div>
            </div>
          </div> -->
        </div>
      </div>
    </div>

    <!-- 核心指标卡片组 -->
    <div class="metrics-grid">
      <div class="metric-card glass-card">
        <div class="card-header">
          <el-icon class="header-icon"><Position /></el-icon>
          <span>位置信息</span>
        </div>
        <!-- <div class="metric-content">
          <div class="position-display">
            <div class="coordinates">
              <span class="coord-label">X:</span>
              <span class="coord-value">{{ agv.position.x }}</span>
              <span class="coord-label">Y:</span>
              <span class="coord-value">{{ agv.position.y }}</span>
            </div>
            <div class="floor-info">
              <span class="floor-label">楼层</span>
              <span class="floor-value">F{{ agv.position.floor }}</span>
            </div>
          </div>
        </div> -->
      </div>

      <!-- <div class="metric-card glass-card">
        <div class="card-header">
          <el-icon class="header-icon"><Odometer /></el-icon>
          <span>速度信息</span>
        </div> -->
        <!-- <div class="metric-content">
          <div class="speed-display">
            <div class="current-speed">
              <span class="speed-value">{{ agv.speed }}</span>
              <span class="speed-unit">m/s</span>
            </div>
            <div class="max-speed">
              最大: {{ agv.maxSpeed }} m/s
            </div>
          </div>
        </div> -->
      </div>

      <!-- <div class="metric-card glass-card">
        <div class="card-header">
          <el-icon class="header-icon"><Cpu /></el-icon>
          <span>设备温度</span>
        </div>
        <div class="metric-content">
          <div class="temperature-display">
            <div class="temp-value" :class="getTemperatureClass(agv.temperature)">
              {{ agv.temperature }}°C
            </div>
            <div class="temp-status">
              {{ getTemperatureStatus(agv.temperature) }}
            </div>
          </div>
        </div>
      </div> -->

      <!-- <div class="metric-card glass-card">
        <div class="card-header">
          <el-icon class="header-icon"><ScaleToOriginal /></el-icon>
          <span>载重信息</span>
        </div>
        <div class="metric-content">
          <div class="load-display">
            <div class="load-progress">
              <div class="load-bar">
                <div class="load-fill" :style="{ width: (agv.loadWeight / agv.maxLoadWeight * 100) + '%' }"></div>
              </div>
              <div class="load-text">
                {{ agv.loadWeight }} / {{ agv.maxLoadWeight }} kg
              </div>
            </div>
          </div>
        </div>
      </div> -->
    </div>

    <!-- 基本信息详细卡片 -->
    <el-card class="detail-card info-card">
      <template #header>
        <div class="card-title">
          <el-icon><InfoFilled /></el-icon>
          <span>设备详情</span>
        </div>
      </template>
      <div class="info-grid">
        <!-- <div class="info-item">
          <span class="info-label">型号</span>
          <span class="info-value">{{ agv.pssncode }}</span>
        </div> -->
        <div class="info-item">
          <span class="info-label">序列号</span>
          <span class="info-value">{{ agv.pssncode }}</span>
        </div>
        <!-- <div class="info-item">
          <span class="info-label">固件版本</span>
          <span class="info-value">{{ agv.firmware }}</span>
        </div> -->
        <div class="info-item">
          <span class="info-label">IP地址</span>
          <span class="info-value">{{ agv.ipaddress }}</span>
        </div>
        <div class="info-item">
          <span class="info-label">当前任务</span>
          <span class="info-value">{{ agv.currenttaskId || '无' }}</span>
        </div>
        <!-- <div class="info-item">
          <span class="info-label">最后更新</span>
          <span class="info-value">{{ agv.lastUpdate }}</span>
        </div> -->
      </div>
    </el-card>

    <!-- 传感器状态 -->
    <!-- <el-card class="detail-card sensors-card">
      <template #header>
        <div class="card-title">
          <el-icon><Monitor /></el-icon>
          <span>传感器状态</span>
        </div>
      </template>
      <div class="sensors-grid">
                  <div class="sensor-card" :class="{ active: agv.sensors.lidar }">
            <div class="sensor-icon" :class="{ active: agv.sensors.lidar }">
             <el-icon size="32"><Search /></el-icon>
            </div>
          <div class="sensor-info">
            <div class="sensor-name">激光雷达</div>
            <div class="sensor-value" :class="{ online: agv.sensors.lidar }">
              {{ agv.sensors.lidar ? '正常' : '异常' }}
            </div>
          </div>
          <div class="sensor-indicator" :class="{ active: agv.sensors.lidar }"></div>
        </div>
        
        <div class="sensor-card" :class="{ active: agv.sensors.camera }">
          <div class="sensor-icon" :class="{ active: agv.sensors.camera }">
            <el-icon size="32"><Camera /></el-icon>
          </div>
          <div class="sensor-info">
            <div class="sensor-name">摄像头</div>
            <div class="sensor-value" :class="{ online: agv.sensors.camera }">
              {{ agv.sensors.camera ? '正常' : '异常' }}
            </div>
          </div>
          <div class="sensor-indicator" :class="{ active: agv.sensors.camera }"></div>
        </div>
        
        <div class="sensor-card" :class="{ active: agv.sensors.ultrasonic }">
          <div class="sensor-icon" :class="{ active: agv.sensors.ultrasonic }">
            <el-icon size="32"><Microphone /></el-icon>
          </div>
          <div class="sensor-info">
            <div class="sensor-name">超声波传感器</div>
            <div class="sensor-value" :class="{ online: agv.sensors.ultrasonic }">
              {{ agv.sensors.ultrasonic ? '正常' : '异常' }}
            </div>
          </div>
          <div class="sensor-indicator" :class="{ active: agv.sensors.ultrasonic }"></div>
        </div>
        
        <div class="sensor-card" :class="{ active: !agv.sensors.emergency }">
          <div class="sensor-icon" :class="{ active: !agv.sensors.emergency }">
            <el-icon size="32"><CircleClose /></el-icon>
          </div>
          <div class="sensor-info">
            <div class="sensor-name">急停按钮</div>
            <div class="sensor-value" :class="{ online: !agv.sensors.emergency }">
              {{ agv.sensors.emergency ? '已按下' : '正常' }}
            </div>
          </div>
          <div class="sensor-indicator" :class="{ active: !agv.sensors.emergency }"></div>
        </div>
      </div>
    </el-card> -->

    <!-- 运行统计 -->
    <!-- <div class="statistics-section">
      <el-card class="detail-card statistics-card">
        <template #header>
          <div class="card-title">
            <el-icon><TrendCharts /></el-icon>
            <span>运行统计</span>
          </div>
        </template>
        <div class="statistics-grid">
          <div class="stat-item">
            <div class="stat-icon tasks">
              <el-icon size="24"><List /></el-icon>
            </div>
            <div class="stat-content">
              <div class="stat-value">{{ agv.statistics.tasksCompleted }}</div>
              <div class="stat-label">总完成任务</div>
            </div>
            <div class="stat-progress">
              <div class="progress-ring">
                <svg width="60" height="60">
                  <circle cx="30" cy="30" r="25" stroke="rgba(255,255,255,0.2)" stroke-width="4" fill="none"/>
                  <circle cx="30" cy="30" r="25" stroke="#667eea" stroke-width="4" fill="none"
                    stroke-dasharray="157" stroke-dashoffset="47" stroke-linecap="round"/>
                </svg>
              </div>
            </div>
          </div>
          
          <div class="stat-item">
            <div class="stat-icon today">
              <el-icon size="24"><Clock /></el-icon>
            </div>
            <div class="stat-content">
              <div class="stat-value">{{ agv.statistics.tasksToday }}</div>
              <div class="stat-label">今日任务</div>
            </div>
            <div class="stat-progress">
              <div class="progress-ring">
                <svg width="60" height="60">
                  <circle cx="30" cy="30" r="25" stroke="rgba(255,255,255,0.2)" stroke-width="4" fill="none"/>
                  <circle cx="30" cy="30" r="25" stroke="#43e97b" stroke-width="4" fill="none"
                    stroke-dasharray="157" stroke-dashoffset="78" stroke-linecap="round"/>
                </svg>
              </div>
            </div>
          </div>
          
          <div class="stat-item">
            <div class="stat-icon speed">
              <el-icon size="24"><Odometer /></el-icon>
            </div>
            <div class="stat-content">
              <div class="stat-value">{{ agv.statistics.averageSpeed }}</div>
              <div class="stat-label">平均速度 (m/s)</div>
            </div>
            <div class="stat-progress">
              <div class="progress-ring">
                <svg width="60" height="60">
                  <circle cx="30" cy="30" r="25" stroke="rgba(255,255,255,0.2)" stroke-width="4" fill="none"/>
                  <circle cx="30" cy="30" r="25" stroke="#fa709a" stroke-width="4" fill="none"
                    stroke-dasharray="157" stroke-dashoffset="94" stroke-linecap="round"/>
                </svg>
              </div>
            </div>
          </div>
          
          <div class="stat-item">
            <div class="stat-icon efficiency">
              <el-icon size="24"><TrendCharts /></el-icon>
            </div>
            <div class="stat-content">
              <div class="stat-value">{{ agv.statistics.efficiency }}%</div>
              <div class="stat-label">工作效率</div>
            </div>
            <div class="stat-progress">
              <div class="progress-ring">
                <svg width="60" height="60">
                  <circle cx="30" cy="30" r="25" stroke="rgba(255,255,255,0.2)" stroke-width="4" fill="none"/>
                  <circle cx="30" cy="30" r="25" stroke="#fee140" stroke-width="4" fill="none"
                    stroke-dasharray="157" stroke-dashoffset="31" stroke-linecap="round"/>
                </svg>
              </div>
            </div>
          </div>
          
           <div class="stat-item">
            <div class="stat-icon distance">
              <el-icon size="24"><Position /></el-icon>
            </div>
            <div class="stat-content">
              <div class="stat-value">{{ (agv.totalDistance / 1000).toFixed(1) }}</div>
              <div class="stat-label">总行驶距离 (km)</div>
            </div>
            <div class="stat-progress">
              <div class="progress-ring">
                <svg width="60" height="60">
                  <circle cx="30" cy="30" r="25" stroke="rgba(255,255,255,0.2)" stroke-width="4" fill="none"/>
                  <circle cx="30" cy="30" r="25" stroke="#4facfe" stroke-width="4" fill="none"
                    stroke-dasharray="157" stroke-dashoffset="63" stroke-linecap="round"/>
                </svg>
              </div>
            </div>
          </div> -->
          
          <!-- <div class="stat-item">
            <div class="stat-icon runtime">
              <el-icon size="24"><Timer /></el-icon>
            </div>
            <div class="stat-content">
              <div class="stat-value">{{ (agv.totalRunTime / 60).toFixed(1) }}</div>
              <div class="stat-label">总运行时间 (h)</div>
            </div>
            <div class="stat-progress">
              <div class="progress-ring">
                <svg width="60" height="60">
                  <circle cx="30" cy="30" r="25" stroke="rgba(255,255,255,0.2)" stroke-width="4" fill="none"/>
                  <circle cx="30" cy="30" r="25" stroke="#764ba2" stroke-width="4" fill="none"
                    stroke-dasharray="157" stroke-dashoffset="110" stroke-linecap="round"/>
                </svg>
              </div>
            </div>
          </div> -->
        <!-- </div>
      </el-card> -->
      
      <!-- <el-card class="detail-card chart-card">
        <template #header>
          <div class="card-title">
            <el-icon><TrendCharts /></el-icon>
            <span>性能图表</span>
          </div>
        </template>
        <div class="chart-container">
          <v-chart :option="performanceChartOption" style="height: 300px;" />
        </div>
      </el-card> -->
    <!-- </div> -->
    <!-- 维护信息 -->
    <!-- <el-card class="detail-card maintenance-card">
      <template #header>
        <div class="card-title">
          <el-icon><Tools /></el-icon>
          <span>维护信息</span>
          <el-button type="primary" size="small" @click="handleScheduleMaintenance" class="glow-button">
            <el-icon><Plus /></el-icon>
            安排维护
          </el-button>
        </div>
      </template>
      <div class="maintenance-content">
        <div class="maintenance-status-card">
          <div class="status-header">
            <h4>维护状态</h4>
            <el-tag :type="getMaintenanceType(agv.maintenance.maintenanceLevel)" size="large" effect="dark">
              {{ getMaintenanceText(agv.maintenance.maintenanceLevel) }}
            </el-tag>
          </div>
          <div class="maintenance-dates">
            <div class="date-card">
              <div class="date-icon">
                <el-icon><Clock /></el-icon>
              </div>
              <div class="date-info">
                <span class="date-label">上次维护</span>
                <span class="date-value">{{ agv.maintenance.lastMaintenance }}</span>
              </div>
            </div>
            <div class="date-card">
              <div class="date-icon">
                <el-icon><Timer /></el-icon>
              </div>
              <div class="date-info">
                <span class="date-label">下次维护</span>
                <span class="date-value">{{ agv.maintenance.nextMaintenance }}</span>
              </div>
            </div>
          </div>
        </div>
        
        <div class="maintenance-log-card">
          <h4>维护记录</h4>
          <div class="log-container">
            <el-table 
              :data="maintenanceLog" 
              size="small" 
              max-height="200"
              style="background: transparent;"
              :header-cell-style="{ background: 'rgba(255, 255, 255, 0.05)', color: 'rgba(255, 255, 255, 0.9)', border: 'none' }"
              :cell-style="{ background: 'transparent', color: 'rgba(255, 255, 255, 0.8)', border: 'none' }"
            >
              <el-table-column prop="date" label="日期" width="100" />
              <el-table-column prop="type" label="类型" width="100" />
              <el-table-column prop="status" label="状态" width="80">
                <template #default="{ row }">
                  <el-tag :type="getMaintenanceStatusType(row.status)" size="small" effect="dark">
                    {{ getMaintenanceStatusText(row.status) }}
                  </el-tag>
                </template>
              </el-table-column>
              <el-table-column prop="description" label="描述" show-overflow-tooltip />
              <el-table-column prop="technician" label="技术员" width="80" />
              <el-table-column prop="duration" label="耗时" width="60">
                <template #default="{ row }">
                  {{ row.duration }}h
                </template>
              </el-table-column>
            </el-table>
          </div>
        </div>
      </div>
    </el-card> -->

    <!-- 错误信息 -->
    <!-- <el-card v-if="agv.errorCode || agv.errorMessage" class="detail-card error-card">
      <template #header>
        <div class="card-title error-title">
          <el-icon><Warning /></el-icon>
          <span>错误信息</span>
        </div>
      </template>
      <div class="error-content">
        <div class="error-alert">
          <div class="error-icon">
            <el-icon size="32"><Warning /></el-icon>
          </div>
          <div class="error-details">
            <div class="error-code">错误代码: {{ agv.errorCode }}</div>
            <div class="error-message">{{ agv.errorMessage }}</div>
          </div>
        </div>
        <div class="error-actions">
          <el-button type="primary" @click="handleResetError" class="action-button reset-button">
            <el-icon><Refresh /></el-icon>
            重置错误
          </el-button>
          <el-button @click="handleReportError" class="action-button report-button">
            <el-icon><Warning /></el-icon>
            报告故障
          </el-button>
        </div>
      </div>
    </el-card> -->

    <!-- 安排维护对话框 -->
    <!-- <el-dialog
      v-model="maintenanceVisible"
      title="安排维护"
      width="500px"
    >
      <el-form :model="maintenanceForm" label-width="80px">
        <el-form-item label="维护类型">
          <el-select v-model="maintenanceForm.type" placeholder="请选择维护类型">
            <el-option label="定期保养" value="定期保养" />
            <el-option label="故障维修" value="故障维修" />
            <el-option label="升级更新" value="升级更新" />
            <el-option label="清洁保养" value="清洁保养" />
          </el-select>
        </el-form-item>
        <el-form-item label="计划日期">
          <el-date-picker
            v-model="maintenanceForm.date"
            type="date"
            placeholder="选择日期"
            style="width: 100%;"
          />
        </el-form-item>
        <el-form-item label="描述">
          <el-input
            v-model="maintenanceForm.description"
            type="textarea"
            :rows="3"
            placeholder="请输入维护描述"
          />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="maintenanceVisible = false">取消</el-button>
        <el-button type="primary" @click="handleSaveMaintenance">确定</el-button>
      </template>
    </el-dialog> -->
  <!-- </div> -->
</template>

<script setup lang="ts">
import { ref, onMounted, reactive, computed } from 'vue'
import { ElMessage } from 'element-plus'
import { 
  Position, Odometer, ScaleToOriginal, 
  InfoFilled, Monitor, Camera, Microphone, CircleClose,
  List, Clock, TrendCharts, Timer, Plus, Refresh, Warning, Tools,
  Setting, Cpu, Search
} from '@element-plus/icons-vue'
import { use } from 'echarts/core'
import { CanvasRenderer } from 'echarts/renderers'
import { LineChart } from 'echarts/charts'
import { TitleComponent, TooltipComponent, LegendComponent, GridComponent } from 'echarts/components'
import VChart from 'vue-echarts'
import { agvApi } from '@/api'
import type { AGV,TesAgv } from '@/types'

use([
  CanvasRenderer,
  LineChart,
  TitleComponent,
  TooltipComponent,
  LegendComponent,
  GridComponent
])

interface Props {
  agv: TesAgv
}

const props = defineProps<Props>()

// 响应式数据
const maintenanceLog = ref<any[]>([])
const maintenanceVisible = ref(false)
const statisticsData = ref<any>({})

const maintenanceForm = reactive({
  type: '',
  date: '',
  description: ''
})

// 性能图表配置
const performanceChartOption = computed(() => ({
  backgroundColor: 'transparent',
  tooltip: {
    trigger: 'axis',
    backgroundColor: 'rgba(0, 0, 0, 0.8)',
    borderColor: 'rgba(255, 255, 255, 0.2)',
    textStyle: {
      color: '#fff'
    }
  },
  legend: {
    data: ['速度', '电量', '温度'],
    textStyle: {
      color: 'rgba(255, 255, 255, 0.9)'
    },
    top: 10
  },
  grid: {
    left: '3%',
    right: '4%',
    bottom: '3%',
    top: '15%',
    containLabel: true
  },
  xAxis: {
    type: 'category',
    data: ['00:00', '04:00', '08:00', '12:00', '16:00', '20:00', '24:00'],
    axisLine: {
      lineStyle: {
        color: 'rgba(255, 255, 255, 0.3)'
      }
    },
    axisLabel: {
      color: 'rgba(255, 255, 255, 0.7)'
    }
  },
  yAxis: {
    type: 'value',
    axisLine: {
      lineStyle: {
        color: 'rgba(255, 255, 255, 0.3)'
      }
    },
    axisLabel: {
      color: 'rgba(255, 255, 255, 0.7)'
    },
    splitLine: {
      lineStyle: {
        color: 'rgba(255, 255, 255, 0.1)'
      }
    }
  },
  series: [
    {
      name: '速度',
      type: 'line',
      data: [25, 30, 28, 35, 32, 28, 25],
      smooth: true,
      lineStyle: {
        color: '#667eea',
        width: 3
      },
      itemStyle: {
        color: '#667eea'
      },
      areaStyle: {
        color: {
          type: 'linear',
          x: 0,
          y: 0,
          x2: 0,
          y2: 1,
          colorStops: [
            { offset: 0, color: 'rgba(102, 126, 234, 0.3)' },
            { offset: 1, color: 'rgba(102, 126, 234, 0.05)' }
          ]
        }
      }
    },
    {
      name: '电量',
      type: 'line',
      data: [100, 95, 88, 82, 75, 68, 60],
      smooth: true,
      lineStyle: {
        color: '#43e97b',
        width: 3
      },
      itemStyle: {
        color: '#43e97b'
      },
      areaStyle: {
        color: {
          type: 'linear',
          x: 0,
          y: 0,
          x2: 0,
          y2: 1,
          colorStops: [
            { offset: 0, color: 'rgba(67, 233, 123, 0.3)' },
            { offset: 1, color: 'rgba(67, 233, 123, 0.05)' }
          ]
        }
      }
    },
    {
      name: '温度',
      type: 'line',
      data: [25, 28, 32, 35, 38, 36, 30],
      smooth: true,
      lineStyle: {
        color: '#fa709a',
        width: 3
      },
      itemStyle: {
        color: '#fa709a'
      },
      areaStyle: {
        color: {
          type: 'linear',
          x: 0,
          y: 0,
          x2: 0,
          y2: 1,
          colorStops: [
            { offset: 0, color: 'rgba(250, 112, 154, 0.3)' },
            { offset: 1, color: 'rgba(250, 112, 154, 0.05)' }
          ]
        }
      }
    }
  ]
}))

// 工具函数
const getStatusText = (status: string) => {
  const map: Record<string, string> = {
    online: '在线',
    offline: '离线',
    charging: '充电中',
    working: '工作中',
    idle: '空闲',
    error: '故障',
    maintenance: '维护中'
  }
  return map[status] || status
}

const getStatusType = (status: string) => {
  const map: Record<string, string> = {
    online: 'success',
    offline: 'info',
    charging: 'warning',
    working: 'primary',
    idle: '',
    error: 'danger',
    maintenance: 'warning'
  }
  return map[status] || 'info'
}

const getBatteryColor = (battery: number) => {
  if (battery > 60) return '#67c23a'
  if (battery > 30) return '#e6a23c'
  return '#f56c6c'
}

const getSignalColor = (signal: number) => {
  if (signal > 80) return '#67c23a'
  if (signal > 50) return '#e6a23c'
  return '#f56c6c'
}

const getTemperatureClass = (temperature: number) => {
  if (temperature > 40) return 'temperature-high'
  if (temperature > 35) return 'temperature-warning'
  return 'temperature-normal'
}

const getTemperatureStatus = (temperature: number) => {
  if (temperature > 40) return '过热'
  if (temperature > 35) return '偏高'
  return '正常'
}

const getStatusClass = (status: string) => {
  const map: Record<string, string> = {
    online: 'status-online',
    offline: 'status-offline',
    charging: 'status-charging',
    working: 'status-working',
    idle: 'status-idle',
    error: 'status-error',
    maintenance: 'status-maintenance'
  }
  return map[status] || 'status-default'
}

const getMaintenanceText = (level: string) => {
  const map: Record<string, string> = {
    good: '良好',
    warning: '需要关注',
    critical: '需要维护'
  }
  return map[level] || level
}

const getMaintenanceType = (level: string) => {
  const map: Record<string, string> = {
    good: 'success',
    warning: 'warning',
    critical: 'danger'
  }
  return map[level] || 'info'
}

const getMaintenanceStatusText = (status: string) => {
  const map: Record<string, string> = {
    completed: '已完成',
    scheduled: '已安排',
    in_progress: '进行中'
  }
  return map[status] || status
}

const getMaintenanceStatusType = (status: string) => {
  const map: Record<string, string> = {
    completed: 'success',
    scheduled: 'warning',
    in_progress: 'primary'
  }
  return map[status] || 'info'
}

// 数据加载
// const loadMaintenanceLog = async () => {
//   try {
//     const response = await agvApi.getMaintenanceLog(props.agv.id)
//     maintenanceLog.value = Array.isArray(response.data) ? response.data : (response.data && response.data.list ? response.data.list : [])
//   } catch (error) {
//     console.error('加载维护记录失败:', error)
//     maintenanceLog.value = []
//   }
// }

const loadStatistics = async () => {
  try {
    const response = await agvApi.getStatistics(props.agv.id, 'daily')
    statisticsData.value = response.data
  } catch (error) {
    console.error('加载统计数据失败:', error)
  }
}

// 事件处理
const handleScheduleMaintenance = () => {
  maintenanceForm.type = ''
  maintenanceForm.date = ''
  maintenanceForm.description = ''
  maintenanceVisible.value = true
}

// const handleSaveMaintenance = async () => {
//   try {
//     await agvApi.scheduleMaintenance(
//       props.agv.id, 
//       maintenanceForm.date, 
//       maintenanceForm.type
//     )
//     ElMessage.success('维护安排成功')
//     maintenanceVisible.value = false
//     loadMaintenanceLog()
//   } catch (error) {
//     console.error('安排维护失败:', error)
//     ElMessage.error('安排维护失败')
//   }
// }

const handleResetError = async () => {
  try {
    await agvApi.resetError(props.agv.id)
    ElMessage.success('错误重置成功')
  } catch (error) {
    console.error('重置错误失败:', error)
    ElMessage.error('重置错误失败')
  }
}

const handleReportError = () => {
  ElMessage.info('故障报告功能开发中...')
}

onMounted(() => {
  // loadMaintenanceLog()
  loadStatistics()
})
</script>

<style scoped>
.agv-detail {
  padding: 0;
  background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
  min-height: 100vh;
  position: relative;
}

.agv-detail::before {
  content: '';
  position: absolute;
  top: 0;
  left: 0;
  right: 0;
  bottom: 0;
  background: 
    radial-gradient(circle at 20% 80%, rgba(120, 119, 198, 0.3) 0%, transparent 50%),
    radial-gradient(circle at 80% 20%, rgba(255, 119, 198, 0.3) 0%, transparent 50%),
    radial-gradient(circle at 40% 40%, rgba(120, 219, 255, 0.2) 0%, transparent 50%);
  pointer-events: none;
}

/* 状态概览卡片 */
.status-overview {
  margin-bottom: 24px;
  position: relative;
  z-index: 1;
}

.status-card {
  background: rgba(255, 255, 255, 0.1);
  backdrop-filter: blur(20px);
  border: 1px solid rgba(255, 255, 255, 0.2);
  border-radius: 20px;
  padding: 32px;
  display: flex;
  align-items: center;
  gap: 32px;
  position: relative;
  overflow: hidden;
  transition: all 0.3s ease;
  box-shadow: 
    0 8px 32px rgba(0, 0, 0, 0.1),
    inset 0 1px 0 rgba(255, 255, 255, 0.2);
}

.status-card:hover {
  transform: translateY(-4px);
  box-shadow: 
    0 16px 48px rgba(0, 0, 0, 0.15),
    inset 0 1px 0 rgba(255, 255, 255, 0.3);
}

.card-glow {
  position: absolute;
  top: -50%;
  left: -50%;
  width: 200%;
  height: 200%;
  background: conic-gradient(from 0deg, transparent, rgba(255, 255, 255, 0.1), transparent);
  animation: rotate 8s linear infinite;
  opacity: 0.5;
}

@keyframes rotate {
  from { transform: rotate(0deg); }
  to { transform: rotate(360deg); }
}

.status-icon {
  color: rgba(255, 255, 255, 0.9);
  padding: 20px;
  background: rgba(255, 255, 255, 0.1);
  border-radius: 16px;
  backdrop-filter: blur(10px);
}

.status-info h2 {
  color: white;
  font-size: 28px;
  font-weight: 700;
  margin: 0 0 12px 0;
  text-shadow: 0 2px 4px rgba(0, 0, 0, 0.3);
}

.status-badge {
  margin-bottom: 8px;
}

.agv-id {
  color: rgba(255, 255, 255, 0.8);
  font-size: 14px;
  font-weight: 500;
}

.status-metrics {
  display: flex;
  gap: 24px;
  margin-left: auto;
}

.metric-item {
  text-align: center;
  min-width: 80px;
}

.metric-value {
  color: white;
  font-size: 24px;
  font-weight: 700;
  line-height: 1;
  text-shadow: 0 2px 4px rgba(0, 0, 0, 0.3);
}

.metric-label {
  color: rgba(255, 255, 255, 0.8);
  font-size: 12px;
  margin: 4px 0;
}

.metric-bar {
  width: 60px;
  height: 4px;
  background: rgba(255, 255, 255, 0.2);
  border-radius: 2px;
  overflow: hidden;
  margin: 0 auto;
}

.metric-fill {
  height: 100%;
  border-radius: 2px;
  transition: all 0.3s ease;
  box-shadow: 0 0 8px rgba(255, 255, 255, 0.3);
}

/* 状态特定样式 */
.status-online {
  background: linear-gradient(135deg, #4facfe 0%, #00f2fe 100%);
}

.status-working {
  background: linear-gradient(135deg, #43e97b 0%, #38f9d7 100%);
}

.status-charging {
  background: linear-gradient(135deg, #fa709a 0%, #fee140 100%);
}

.status-error {
  background: linear-gradient(135deg, #ff6b6b 0%, #ee5a24 100%);
}

.status-offline {
  background: linear-gradient(135deg, #74b9ff 0%, #0984e3 100%);
}

/* 指标卡片网格 */
.metrics-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(280px, 1fr));
  gap: 20px;
  margin-bottom: 24px;
  position: relative;
  z-index: 1;
}

.metric-card {
  background: rgba(255, 255, 255, 0.1);
  backdrop-filter: blur(20px);
  border: 1px solid rgba(255, 255, 255, 0.2);
  border-radius: 16px;
  padding: 24px;
  transition: all 0.3s ease;
  position: relative;
  overflow: hidden;
}

.metric-card::before {
  content: '';
  position: absolute;
  top: 0;
  left: 0;
  right: 0;
  height: 3px;
  background: linear-gradient(90deg, #667eea, #764ba2);
  opacity: 0;
  transition: opacity 0.3s ease;
}

.metric-card:hover {
  transform: translateY(-4px);
  box-shadow: 0 12px 32px rgba(0, 0, 0, 0.15);
}

.metric-card:hover::before {
  opacity: 1;
}

.card-header {
  display: flex;
  align-items: center;
  gap: 8px;
  margin-bottom: 16px;
  color: rgba(255, 255, 255, 0.9);
  font-weight: 600;
}

.header-icon {
  color: #667eea;
}

.metric-content {
  color: white;
}

/* 位置显示 */
.position-display {
  text-align: center;
}

.coordinates {
  display: flex;
  justify-content: center;
  gap: 16px;
  margin-bottom: 12px;
}

.coord-label {
  color: rgba(255, 255, 255, 0.7);
  font-size: 14px;
}

.coord-value {
  color: white;
  font-size: 18px;
  font-weight: 700;
  margin-left: 4px;
}

.floor-info {
  display: flex;
  justify-content: center;
  align-items: center;
  gap: 8px;
}

.floor-label {
  color: rgba(255, 255, 255, 0.7);
  font-size: 14px;
}

.floor-value {
  color: #667eea;
  font-size: 16px;
  font-weight: 700;
  background: rgba(102, 126, 234, 0.2);
  padding: 4px 12px;
  border-radius: 12px;
}

/* 速度显示 */
.speed-display {
  text-align: center;
}

.current-speed {
  margin-bottom: 8px;
}

.speed-value {
  font-size: 32px;
  font-weight: 700;
  color: white;
}

.speed-unit {
  font-size: 14px;
  color: rgba(255, 255, 255, 0.7);
  margin-left: 4px;
}

.max-speed {
  color: rgba(255, 255, 255, 0.7);
  font-size: 12px;
}

/* 温度显示 */
.temperature-display {
  text-align: center;
}

.temp-value {
  font-size: 32px;
  font-weight: 700;
  margin-bottom: 8px;
}

.temp-status {
  font-size: 12px;
  color: rgba(255, 255, 255, 0.7);
}

/* 载重显示 */
.load-display {
  text-align: center;
}

.load-progress {
  width: 100%;
}

.load-bar {
  width: 100%;
  height: 8px;
  background: rgba(255, 255, 255, 0.2);
  border-radius: 4px;
  overflow: hidden;
  margin-bottom: 12px;
}

.load-fill {
  height: 100%;
  background: linear-gradient(90deg, #43e97b, #38f9d7);
  border-radius: 4px;
  transition: all 0.3s ease;
}

.load-text {
  color: white;
  font-size: 14px;
  font-weight: 600;
}

/* 详细信息卡片 */
.detail-card {
  margin-bottom: 10px;
  position: relative;
  z-index: 1;
  background: rgba(255, 255, 255, 0.1);
  backdrop-filter: blur(20px);
  border: 1px solid rgba(255, 255, 255, 0.2);
  border-radius: 16px;
}

.detail-card:last-child {
  margin-bottom: 0;
}

.info-card {
  transition: all 0.3s ease;
}

.info-card:hover {
  transform: translateY(-2px);
  box-shadow: 0 8px 24px rgba(0, 0, 0, 0.1);
}

.card-title {
  display: flex;
  align-items: center;
  gap: 8px;
  color: rgba(255, 255, 255, 0.9);
  font-weight: 600;
}

.info-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(250px, 1fr));
  gap: 20px;
}

.info-item {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 16px;
  background: rgba(255, 255, 255, 0.05);
  border-radius: 12px;
  border: 1px solid rgba(255, 255, 255, 0.1);
  transition: all 0.3s ease;
}

.info-item:hover {
  background: rgba(255, 255, 255, 0.1);
  transform: translateX(4px);
}

.info-label {
  color: rgba(255, 255, 255, 0.7);
  font-size: 14px;
  font-weight: 500;
}

.info-value {
  color: white;
  font-size: 14px;
  font-weight: 600;
}

/* 传感器网格 */
.sensors-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
  gap: 16px;
}

.sensor-card {
  background: rgba(255, 255, 255, 0.05);
  border: 1px solid rgba(255, 255, 255, 0.1);
  border-radius: 12px;
  padding: 20px;
  text-align: center;
  position: relative;
  transition: all 0.3s ease;
  overflow: hidden;
}

.sensor-card::before {
  content: '';
  position: absolute;
  top: 0;
  left: 0;
  right: 0;
  height: 3px;
  background: linear-gradient(90deg, #ff6b6b, #ee5a24);
  opacity: 0;
  transition: opacity 0.3s ease;
}

.sensor-card.active::before {
  background: linear-gradient(90deg, #43e97b, #38f9d7);
  opacity: 1;
}

.sensor-card:hover {
  transform: translateY(-4px);
  background: rgba(255, 255, 255, 0.1);
}

.sensor-icon {
  margin: 0 auto 16px;
  padding: 16px;
  border-radius: 12px;
  background: rgba(255, 107, 107, 0.2);
  color: #ff6b6b;
  width: fit-content;
  transition: all 0.3s ease;
}

.sensor-icon.active {
  background: rgba(67, 233, 123, 0.2);
  color: #43e97b;
  box-shadow: 0 0 20px rgba(67, 233, 123, 0.3);
}

.sensor-info {
  margin-bottom: 16px;
}

.sensor-name {
  font-size: 14px;
  color: rgba(255, 255, 255, 0.9);
  margin-bottom: 8px;
  font-weight: 600;
}

.sensor-value {
  font-size: 12px;
  color: #ff6b6b;
  font-weight: 600;
  padding: 4px 12px;
  border-radius: 12px;
  background: rgba(255, 107, 107, 0.1);
  display: inline-block;
}

.sensor-value.online {
  color: #43e97b;
  background: rgba(67, 233, 123, 0.1);
}

.sensor-indicator {
  width: 8px;
  height: 8px;
  border-radius: 50%;
  background: #ff6b6b;
  margin: 0 auto;
  position: relative;
  transition: all 0.3s ease;
}

.sensor-indicator.active {
  background: #43e97b;
  box-shadow: 0 0 12px rgba(67, 233, 123, 0.6);
}

.sensor-indicator.active::before {
  content: '';
  position: absolute;
  top: -4px;
  left: -4px;
  right: -4px;
  bottom: -4px;
  border: 2px solid rgba(67, 233, 123, 0.3);
  border-radius: 50%;
  animation: pulse 2s infinite;
}

@keyframes pulse {
  0% {
    transform: scale(1);
    opacity: 1;
  }
  100% {
    transform: scale(1.5);
    opacity: 0;
  }
}

/* 统计部分 */
.statistics-section {
  display: grid;
  grid-template-columns: 2fr 1fr;
  gap: 10px;
  margin-bottom: 24px;
}

.statistics-grid {
  display: grid;
  grid-template-columns: repeat(3, 1fr);
  gap: 20px;
}

.stat-item {
  display: flex;
  flex-direction: column;
  align-items: center;
  padding: 24px;
  background: rgba(255, 255, 255, 0.05);
  border: 1px solid rgba(255, 255, 255, 0.1);
  border-radius: 16px;
  text-align: center;
  position: relative;
  transition: all 0.3s ease;
  overflow: hidden;
}

.stat-item::before {
  content: '';
  position: absolute;
  top: 0;
  left: 0;
  right: 0;
  height: 3px;
  background: linear-gradient(90deg, #667eea, #764ba2);
  opacity: 0;
  transition: opacity 0.3s ease;
}

.stat-item:hover {
  transform: translateY(-4px);
  background: rgba(255, 255, 255, 0.1);
}

.stat-item:hover::before {
  opacity: 1;
}

.stat-icon {
  margin-bottom: 16px;
  padding: 16px;
  border-radius: 12px;
  transition: all 0.3s ease;
}

.stat-icon.tasks {
  background: rgba(102, 126, 234, 0.2);
  color: #667eea;
}

.stat-icon.today {
  background: rgba(67, 233, 123, 0.2);
  color: #43e97b;
}

.stat-icon.speed {
  background: rgba(250, 112, 154, 0.2);
  color: #fa709a;
}

.stat-icon.efficiency {
  background: rgba(254, 225, 64, 0.2);
  color: #fee140;
}

.stat-icon.distance {
  background: rgba(79, 172, 254, 0.2);
  color: #4facfe;
}

.stat-icon.runtime {
  background: rgba(118, 75, 162, 0.2);
  color: #764ba2;
}

.stat-content {
  margin-bottom: 16px;
}

.stat-value {
  font-size: 28px;
  font-weight: 700;
  color: white;
  line-height: 1;
  margin-bottom: 8px;
  text-shadow: 0 2px 4px rgba(0, 0, 0, 0.3);
}

.stat-label {
  font-size: 12px;
  color: rgba(255, 255, 255, 0.7);
  font-weight: 500;
}

.stat-progress {
  position: relative;
}

.progress-ring {
  position: relative;
}

.progress-ring svg {
  transform: rotate(-90deg);
  filter: drop-shadow(0 0 8px rgba(255, 255, 255, 0.2));
}

.progress-ring circle:last-child {
  animation: progressAnimation 2s ease-in-out;
}

@keyframes progressAnimation {
  from {
    stroke-dashoffset: 157;
  }
}

/* 图表卡片 */
.chart-card {
  background: rgba(255, 255, 255, 0.05);
}

.chart-container {
  background: rgba(255, 255, 255, 0.02);
  border-radius: 12px;
  padding: 16px;
}

.chart-container {
  height: 250px;
}

/* 维护信息 */
.maintenance-content {
  display: grid;
  grid-template-columns: 1fr 2fr;
  gap: 24px;
}

.maintenance-status-card {
  background: rgba(255, 255, 255, 0.05);
  border: 1px solid rgba(255, 255, 255, 0.1);
  border-radius: 12px;
  padding: 24px;
  height: fit-content;
}

.status-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 24px;
}

.status-header h4 {
  margin: 0;
  font-size: 16px;
  color: rgba(255, 255, 255, 0.9);
  font-weight: 600;
}

.maintenance-dates {
  display: flex;
  flex-direction: column;
  gap: 16px;
}

.date-card {
  display: flex;
  align-items: center;
  gap: 16px;
  padding: 16px;
  background: rgba(255, 255, 255, 0.05);
  border-radius: 12px;
  border: 1px solid rgba(255, 255, 255, 0.1);
  transition: all 0.3s ease;
}

.date-card:hover {
  background: rgba(255, 255, 255, 0.1);
  transform: translateX(4px);
}

.date-icon {
  padding: 12px;
  background: rgba(102, 126, 234, 0.2);
  color: #667eea;
  border-radius: 8px;
}

.date-info {
  flex: 1;
}

.date-label {
  display: block;
  color: rgba(255, 255, 255, 0.7);
  font-size: 12px;
  margin-bottom: 4px;
}

.date-value {
  color: white;
  font-size: 14px;
  font-weight: 600;
}

.maintenance-log-card {
  background: rgba(255, 255, 255, 0.05);
  border: 1px solid rgba(255, 255, 255, 0.1);
  border-radius: 12px;
  padding: 24px;
}

.maintenance-log-card h4 {
  margin: 0 0 16px 0;
  font-size: 16px;
  color: rgba(255, 255, 255, 0.9);
  font-weight: 600;
}

.log-container {
  background: rgba(255, 255, 255, 0.02);
  border-radius: 8px;
  overflow: hidden;
}

/* 发光按钮 */
.glow-button {
  background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
  border: none;
  box-shadow: 0 4px 15px rgba(102, 126, 234, 0.3);
  transition: all 0.3s ease;
  margin-left: auto;
}

.glow-button:hover {
  transform: translateY(-2px);
  box-shadow: 0 8px 25px rgba(102, 126, 234, 0.5);
}

/* 错误卡片 */
.error-card {
  border: 1px solid rgba(255, 107, 107, 0.3);
  background: rgba(255, 107, 107, 0.05);
  position: relative;
  overflow: hidden;
}

.error-card::before {
  content: '';
  position: absolute;
  top: 0;
  left: 0;
  right: 0;
  height: 3px;
  background: linear-gradient(90deg, #ff6b6b, #ee5a24);
}

.error-title {
  color: #ff6b6b !important;
}

.error-content {
  padding: 0;
}

.error-alert {
  display: flex;
  align-items: center;
  gap: 20px;
  padding: 24px;
  background: rgba(255, 107, 107, 0.1);
  border-radius: 12px;
  margin-bottom: 20px;
}

.error-icon {
  padding: 16px;
  background: rgba(255, 107, 107, 0.2);
  color: #ff6b6b;
  border-radius: 12px;
}

.error-details {
  flex: 1;
}

.error-code {
  font-size: 16px;
  font-weight: 600;
  color: #ff6b6b;
  margin-bottom: 8px;
}

.error-message {
  font-size: 14px;
  color: rgba(255, 255, 255, 0.8);
  line-height: 1.5;
}

.error-actions {
  display: flex;
  gap: 12px;
  justify-content: center;
}

.action-button {
  border-radius: 8px;
  padding: 12px 24px;
  font-weight: 600;
  transition: all 0.3s ease;
}

.reset-button {
  background: linear-gradient(135deg, #43e97b 0%, #38f9d7 100%);
  border: none;
  color: white;
}

.reset-button:hover {
  transform: translateY(-2px);
  box-shadow: 0 8px 25px rgba(67, 233, 123, 0.4);
}

.report-button {
  background: rgba(255, 255, 255, 0.1);
  border: 1px solid rgba(255, 255, 255, 0.2);
  color: rgba(255, 255, 255, 0.9);
}

.report-button:hover {
  background: rgba(255, 255, 255, 0.2);
  transform: translateY(-2px);
}

.temperature-high {
  color: #ff4d4f !important;
  font-weight: bold;
}

.temperature-warning {
  color: #faad14 !important;
}

.temperature-normal {
  color: #52c41a !important;
}

/* 响应式设计 */
@media (max-width: 1200px) {
  .statistics-section {
    grid-template-columns: 1fr;
  }
  
  .statistics-grid {
    grid-template-columns: repeat(2, 1fr);
  }
  
  .maintenance-content {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 768px) {
  .agv-detail {
    padding: 16px;
  }
  
  .status-card {
    flex-direction: column;
    text-align: center;
    gap: 20px;
  }
  
  .status-metrics {
    margin-left: 0;
    justify-content: center;
  }
  
  .metrics-grid {
    grid-template-columns: 1fr;
  }
  
  .statistics-grid {
    grid-template-columns: 1fr;
  }
  
  .sensors-grid {
    grid-template-columns: repeat(2, 1fr);
  }
  
  .info-grid {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 480px) {
  .sensors-grid {
    grid-template-columns: 1fr;
  }
  
  .error-actions {
    flex-direction: column;
  }
  
  .status-metrics {
    flex-direction: column;
    gap: 16px;
  }
}
</style> 