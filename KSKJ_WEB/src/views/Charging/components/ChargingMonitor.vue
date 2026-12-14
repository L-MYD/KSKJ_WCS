<template>
  <div class="charging-monitor">
    <!-- 监控头部 -->
    <div class="monitor-header">
      <div class="station-info">
        <h3>{{ station.name }} ({{ station.id }})</h3>
        <el-tag :type="getStatusType(station.status)" size="large">
          {{ getStatusText(station.status) }}
        </el-tag>
      </div>
      <div class="header-actions">
        <el-button @click="handleRefresh">
          <el-icon><Refresh /></el-icon>
          刷新
        </el-button>
        <el-button type="danger" @click="handleEmergencyStop">
          <el-icon><Warning /></el-icon>
          紧急停止
        </el-button>
        <el-button @click="$emit('close')">
          <el-icon><Close /></el-icon>
          关闭
        </el-button>
      </div>
    </div>

    <el-row :gutter="20">
      <!-- 左侧：实时状态 -->
      <el-col :span="16">
        <!-- 实时数据卡片 -->
        <el-row :gutter="16" class="status-cards">
          <el-col :span="6">
            <el-card class="status-card power-card">
              <div class="card-content">
                <div class="card-icon">
                  <el-icon size="24"><Lightning /></el-icon>
                </div>
                <div class="card-info">
                  <div class="card-value">{{ realTimeData.outputPower }}W</div>
                  <div class="card-label">输出功率</div>
                  <div class="card-progress">
                    <el-progress 
                      :percentage="(realTimeData.outputPower / station.maxPower) * 100"
                      :show-text="false"
                      size="small"
                    />
                  </div>
                </div>
              </div>
            </el-card>
          </el-col>
          <el-col :span="6">
            <el-card class="status-card voltage-card">
              <div class="card-content">
                <div class="card-icon">
                  <el-icon size="24"><Promotion /></el-icon>
                </div>
                <div class="card-info">
                  <div class="card-value">{{ realTimeData.outputVoltage }}V</div>
                  <div class="card-label">输出电压</div>
                  <div class="card-sub">标准: 220-240V</div>
                </div>
              </div>
            </el-card>
          </el-col>
          <el-col :span="6">
            <el-card class="status-card current-card">
              <div class="card-content">
                <div class="card-icon">
                  <el-icon size="24"><Connection /></el-icon>
                </div>
                <div class="card-info">
                  <div class="card-value">{{ realTimeData.outputCurrent }}A</div>
                  <div class="card-label">输出电流</div>
                  <div class="card-sub">最大: 30A</div>
                </div>
              </div>
            </el-card>
          </el-col>
          <el-col :span="6">
            <el-card class="status-card efficiency-card">
              <div class="card-content">
                <div class="card-icon">
                  <el-icon size="24"><TrendCharts /></el-icon>
                </div>
                <div class="card-info">
                  <div class="card-value">{{ realTimeData.efficiency }}%</div>
                  <div class="card-label">充电效率</div>
                  <div class="card-sub" :class="getEfficiencyClass(realTimeData.efficiency)">
                    {{ getEfficiencyText(realTimeData.efficiency) }}
                  </div>
                </div>
              </div>
            </el-card>
          </el-col>
        </el-row>

        <!-- 充电进度 -->
        <el-card v-if="station.status === 'occupied'" class="charging-progress">
          <template #header>
            <div class="card-header">
              <span>充电进度 - {{ station.agvId }}</span>
              <el-tag type="warning">充电中</el-tag>
            </div>
          </template>
          <div class="progress-content">
            <div class="progress-info">
              <div class="progress-item">
                <span class="label">充电时间:</span>
                <span class="value">{{ formatTime(realTimeData.chargingTime) }}</span>
              </div>
              <div class="progress-item">
                <span class="label">已输出电量:</span>
                <span class="value">{{ realTimeData.energyDelivered }} kWh</span>
              </div>
              <div class="progress-item">
                <span class="label">充电进度:</span>
                <span class="value">{{ realTimeData.chargingProgress }}%</span>
              </div>
            </div>
            <div class="progress-bar">
              <el-progress 
                :percentage="realTimeData.chargingProgress"
                :stroke-width="20"
                :text-inside="true"
                status="success"
              />
            </div>
          </div>
        </el-card>

        <!-- 实时图表 -->
        <el-card class="chart-card">
          <template #header>
            <div class="card-header">
              <span>实时监控图表</span>
              <el-radio-group v-model="chartType" size="small">
                <el-radio-button label="power">功率</el-radio-button>
                <el-radio-button label="voltage">电压</el-radio-button>
                <el-radio-button label="current">电流</el-radio-button>
              </el-radio-group>
            </div>
          </template>
          <div class="chart-container">
            <v-chart :option="chartOption" style="height: 300px;" />
          </div>
        </el-card>
      </el-col>

      <!-- 右侧：控制面板和设备信息 -->
      <el-col :span="8">
        <!-- 控制面板 -->
        <el-card class="control-panel">
          <template #header>
            <span>控制面板</span>
          </template>
          <div class="control-content">
            <div class="control-section">
              <h4>充电控制</h4>
              <div class="control-buttons">
                <el-button 
                  type="success" 
                  :disabled="station.status !== 'available'"
                  @click="handleStartCharging"
                  block
                >
                  <el-icon><VideoPlay /></el-icon>
                  启动充电
                </el-button>
                <el-button 
                  type="warning" 
                  :disabled="station.status !== 'occupied'"
                  @click="handleStopCharging"
                  block
                >
                  <el-icon><VideoPause /></el-icon>
                  停止充电
                </el-button>
                <el-button 
                  type="danger" 
                  @click="handleEmergencyStop"
                  block
                >
                  <el-icon><Warning /></el-icon>
                  紧急停止
                </el-button>
              </div>
            </div>

            <el-divider />

            <div class="control-section">
              <h4>维护控制</h4>
              <div class="control-buttons">
                <el-button 
                  type="info" 
                  @click="handleMaintenance"
                  block
                >
                  <el-icon><Tools /></el-icon>
                  维护模式
                </el-button>
                <el-button 
                  @click="handleReset"
                  block
                >
                  <el-icon><RefreshRight /></el-icon>
                  重置设备
                </el-button>
              </div>
            </div>
          </div>
        </el-card>

        <!-- 设备状态 -->
        <el-card class="device-status">
          <template #header>
            <span>设备状态</span>
          </template>
          <div class="status-content">
            <div class="status-item">
              <span class="label">设备温度:</span>
              <span class="value" :class="getTemperatureClass(realTimeData.temperature)">
                {{ realTimeData.temperature }}°C
              </span>
            </div>
            <div class="status-item">
              <span class="label">环境湿度:</span>
              <span class="value">{{ realTimeData.humidity }}%</span>
            </div>
            <div class="status-item">
              <span class="label">运行时间:</span>
              <span class="value">{{ formatUptime(station.totalChargingTime) }}</span>
            </div>
            <div class="status-item">
              <span class="label">充电次数:</span>
              <span class="value">{{ station.totalChargingCount }} 次</span>
            </div>
            <div class="status-item">
              <span class="label">总输出电量:</span>
              <span class="value">{{ station.totalEnergyOutput }} kWh</span>
            </div>
          </div>
        </el-card>

        <!-- 设备信息 -->
        <el-card class="device-info">
          <template #header>
            <span>设备信息</span>
          </template>
          <div class="info-content">
            <div class="info-item">
              <span class="label">型号:</span>
              <span class="value">{{ station.model }}</span>
            </div>
            <div class="info-item">
              <span class="label">序列号:</span>
              <span class="value">{{ station.serialNumber }}</span>
            </div>
            <div class="info-item">
              <span class="label">固件版本:</span>
              <span class="value">{{ station.firmware }}</span>
            </div>
            <div class="info-item">
              <span class="label">IP地址:</span>
              <span class="value">{{ station.ip }}</span>
            </div>
            <div class="info-item">
              <span class="label">最大功率:</span>
              <span class="value">{{ station.maxPower }}W</span>
            </div>
          </div>
        </el-card>

        <!-- 故障信息 -->
        <el-card v-if="station.errorCode" class="error-info">
          <template #header>
            <span style="color: #f56c6c;">
              <el-icon><Warning /></el-icon>
              故障信息
            </span>
          </template>
          <div class="error-content">
            <div class="error-item">
              <span class="label">错误代码:</span>
              <span class="value error-code">{{ station.errorCode }}</span>
            </div>
            <div class="error-item">
              <span class="label">错误描述:</span>
              <span class="value">{{ station.errorMessage }}</span>
            </div>
            <div class="error-actions">
              <el-button type="primary" size="small" @click="handleResetError">
                重置错误
              </el-button>
              <el-button size="small" @click="handleReportError">
                报告故障
              </el-button>
            </div>
          </div>
        </el-card>
      </el-col>
    </el-row>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted, onUnmounted, computed } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import { use } from 'echarts/core'
import { CanvasRenderer } from 'echarts/renderers'
import { LineChart } from 'echarts/charts'
import { TitleComponent, TooltipComponent, LegendComponent, GridComponent } from 'echarts/components'
import VChart from 'vue-echarts'
import { chargingApi } from '@/api'
import type { ChargingStation } from '@/types'

use([
  CanvasRenderer,
  LineChart,
  TitleComponent,
  TooltipComponent,
  LegendComponent,
  GridComponent
])

interface Props {
  station: ChargingStation
}

const props = defineProps<Props>()
const emit = defineEmits<{
  close: []
}>()

const realTimeData = ref({
  outputVoltage: 230,
  outputCurrent: 15,
  outputPower: 3450,
  chargingTime: 45,
  energyDelivered: 25,
  chargingProgress: 65,
  temperature: 32,
  humidity: 50,
  efficiency: 92
})

const chartType = ref('power')
const chartData = ref({
  power: [] as number[],
  voltage: [] as number[],
  current: [] as number[],
  timestamps: [] as string[]
})

let updateTimer: NodeJS.Timeout | null = null

// 图表配置
const chartOption = computed(() => {
  const data = chartData.value[chartType.value as keyof typeof chartData.value] as number[]
  const unit = chartType.value === 'power' ? 'W' : chartType.value === 'voltage' ? 'V' : 'A'
  const name = chartType.value === 'power' ? '功率' : chartType.value === 'voltage' ? '电压' : '电流'
  
  return {
    tooltip: {
      trigger: 'axis',
      formatter: `{b}<br/>${name}: {c}${unit}`
    },
    grid: {
      left: '3%',
      right: '4%',
      bottom: '3%',
      containLabel: true
    },
    xAxis: {
      type: 'category',
      data: chartData.value.timestamps,
      boundaryGap: false
    },
    yAxis: {
      type: 'value',
      name: `${name}(${unit})`
    },
    series: [{
      name: name,
      type: 'line',
      data: data,
      smooth: true,
      lineStyle: {
        color: chartType.value === 'power' ? '#1890ff' : chartType.value === 'voltage' ? '#52c41a' : '#faad14'
      },
      areaStyle: {
        opacity: 0.3
      }
    }]
  }
})

// 工具函数
const getStatusText = (status: string) => {
  const map: Record<string, string> = {
    available: '可用',
    occupied: '占用',
    maintenance: '维护',
    error: '故障',
    offline: '离线'
  }
  return map[status] || status
}

const getStatusType = (status: string) => {
  const map: Record<string, string> = {
    available: 'success',
    occupied: 'warning',
    maintenance: 'info',
    error: 'danger',
    offline: 'info'
  }
  return map[status] || 'info'
}

const getEfficiencyClass = (efficiency: number) => {
  if (efficiency > 95) return 'efficiency-excellent'
  if (efficiency > 90) return 'efficiency-good'
  if (efficiency > 85) return 'efficiency-normal'
  return 'efficiency-poor'
}

const getEfficiencyText = (efficiency: number) => {
  if (efficiency > 95) return '优秀'
  if (efficiency > 90) return '良好'
  if (efficiency > 85) return '正常'
  return '较差'
}

const getTemperatureClass = (temperature: number) => {
  if (temperature > 40) return 'temperature-high'
  if (temperature > 35) return 'temperature-warning'
  return 'temperature-normal'
}

const formatTime = (minutes: number) => {
  const hours = Math.floor(minutes / 60)
  const mins = minutes % 60
  return `${hours}h ${mins}m`
}

const formatUptime = (hours: number) => {
  const days = Math.floor(hours / 24)
  const remainingHours = hours % 24
  return `${days}天 ${remainingHours}小时`
}

// 数据更新
const updateRealTimeData = async () => {
  try {
    const response = await chargingApi.getRealTimeData(props.station.id)
    realTimeData.value = response.data
    
    // 更新图表数据
    const now = new Date().toLocaleTimeString()
    chartData.value.timestamps.push(now)
    chartData.value.power.push(realTimeData.value.outputPower)
    chartData.value.voltage.push(realTimeData.value.outputVoltage)
    chartData.value.current.push(realTimeData.value.outputCurrent)
    
    // 保持最近20个数据点
    if (chartData.value.timestamps.length > 20) {
      chartData.value.timestamps.shift()
      chartData.value.power.shift()
      chartData.value.voltage.shift()
      chartData.value.current.shift()
    }
  } catch (error) {
    console.error('更新实时数据失败:', error)
  }
}

const startRealTimeUpdate = () => {
  updateRealTimeData()
  updateTimer = setInterval(updateRealTimeData, 2000) // 每2秒更新
}

const stopRealTimeUpdate = () => {
  if (updateTimer) {
    clearInterval(updateTimer)
    updateTimer = null
  }
}

// 控制操作
const handleRefresh = () => {
  updateRealTimeData()
  ElMessage.success('数据已刷新')
}

const handleStartCharging = async () => {
  try {
    const { value: agvId } = await ElMessageBox.prompt(
      '请输入要充电的AGV ID',
      '启动充电',
      {
        confirmButtonText: '确定',
        cancelButtonText: '取消',
        inputPattern: /^AGV-\d+$/,
        inputErrorMessage: 'AGV ID格式不正确'
      }
    )
    await chargingApi.startCharging(props.station.id, agvId)
    ElMessage.success('充电启动成功')
  } catch (error) {
    if (error !== 'cancel') {
      console.error('启动充电失败:', error)
      ElMessage.error('启动充电失败')
    }
  }
}

const handleStopCharging = async () => {
  try {
    await ElMessageBox.confirm(
      '确定要停止充电吗？',
      '确认停止',
      {
        confirmButtonText: '确定',
        cancelButtonText: '取消',
        type: 'warning'
      }
    )
    await chargingApi.stopCharging(props.station.id)
    ElMessage.success('充电已停止')
  } catch (error) {
    if (error !== 'cancel') {
      console.error('停止充电失败:', error)
      ElMessage.error('停止充电失败')
    }
  }
}

const handleEmergencyStop = async () => {
  try {
    await ElMessageBox.confirm(
      '确定要执行紧急停止操作吗？这将立即停止充电桩的所有操作。',
      '确认紧急停止',
      {
        confirmButtonText: '确定',
        cancelButtonText: '取消',
        type: 'error'
      }
    )
    await chargingApi.emergencyStop(props.station.id)
    ElMessage.success('紧急停止执行成功')
  } catch (error) {
    if (error !== 'cancel') {
      console.error('紧急停止失败:', error)
      ElMessage.error('紧急停止失败')
    }
  }
}

const handleMaintenance = () => {
  ElMessage.info('维护模式功能开发中...')
}

const handleReset = () => {
  ElMessage.info('设备重置功能开发中...')
}

const handleResetError = () => {
  ElMessage.success('错误已重置')
}

const handleReportError = () => {
  ElMessage.info('故障报告功能开发中...')
}

onMounted(() => {
  startRealTimeUpdate()
})

onUnmounted(() => {
  stopRealTimeUpdate()
})
</script>

<style scoped>
.charging-monitor {
  padding: 0;
}

.monitor-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 20px;
  padding: 16px;
  background: #f8f9fa;
  border-radius: 8px;
}

.station-info {
  display: flex;
  align-items: center;
  gap: 16px;
}

.station-info h3 {
  margin: 0;
  color: #333;
}

.header-actions {
  display: flex;
  gap: 12px;
}

.status-cards {
  margin-bottom: 20px;
}

.status-card {
  height: 100px;
}

.card-content {
  display: flex;
  align-items: center;
  height: 100%;
}

.card-icon {
  margin-right: 16px;
  padding: 12px;
  border-radius: 8px;
  background: #f0f9ff;
  color: #1890ff;
}

.voltage-card .card-icon {
  background: #f6ffed;
  color: #52c41a;
}

.current-card .card-icon {
  background: #fff7e6;
  color: #faad14;
}

.efficiency-card .card-icon {
  background: #f9f0ff;
  color: #722ed1;
}

.card-info {
  flex: 1;
}

.card-value {
  font-size: 20px;
  font-weight: bold;
  color: #333;
  line-height: 1;
}

.card-label {
  font-size: 12px;
  color: #666;
  margin: 4px 0;
}

.card-sub {
  font-size: 11px;
  color: #999;
}

.card-progress {
  margin-top: 8px;
}

.charging-progress {
  margin-bottom: 20px;
}

.card-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
}

.progress-content {
  display: flex;
  gap: 20px;
  align-items: center;
}

.progress-info {
  flex: 1;
}

.progress-item {
  display: flex;
  justify-content: space-between;
  margin-bottom: 8px;
}

.progress-item .label {
  color: #666;
}

.progress-item .value {
  font-weight: bold;
  color: #333;
}

.progress-bar {
  flex: 2;
}

.chart-card {
  margin-bottom: 20px;
}

.chart-container {
  height: 300px;
}

.control-panel {
  margin-bottom: 20px;
}

.control-content {
  padding: 0;
}

.control-section h4 {
  margin: 0 0 16px 0;
  color: #333;
  font-size: 14px;
}

.control-buttons {
  display: flex;
  flex-direction: column;
  gap: 12px;
}

.device-status,
.device-info {
  margin-bottom: 20px;
}

.status-content,
.info-content {
  padding: 0;
}

.status-item,
.info-item {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 8px 0;
  border-bottom: 1px solid #f0f0f0;
}

.status-item:last-child,
.info-item:last-child {
  border-bottom: none;
}

.status-item .label,
.info-item .label {
  color: #666;
  font-size: 13px;
}

.status-item .value,
.info-item .value {
  font-weight: 500;
  color: #333;
  font-size: 13px;
}

.error-info {
  border: 1px solid #ff4d4f;
}

.error-content {
  padding: 0;
}

.error-item {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 8px 0;
  border-bottom: 1px solid #f0f0f0;
}

.error-item:last-child {
  border-bottom: none;
}

.error-code {
  color: #ff4d4f;
  font-family: monospace;
  font-weight: bold;
}

.error-actions {
  margin-top: 16px;
  display: flex;
  gap: 12px;
}

.efficiency-excellent {
  color: #52c41a;
}

.efficiency-good {
  color: #1890ff;
}

.efficiency-normal {
  color: #faad14;
}

.efficiency-poor {
  color: #ff4d4f;
}

.temperature-high {
  color: #ff4d4f;
  font-weight: bold;
}

.temperature-warning {
  color: #faad14;
}

.temperature-normal {
  color: #52c41a;
}
</style> 