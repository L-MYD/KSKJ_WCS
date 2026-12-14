<template>
  <div class="agv-monitor">
    <!-- 监控头部 -->
    <div class="monitor-header">
      <div class="agv-info">
        <h3>{{ ps.psname }} ({{ ps.pssncode }})</h3>
        <el-tag :type="getStatusType(ps.status)" size="large">
          {{ getStatusText(ps.status) }}
        </el-tag>
      </div>
      <div class="monitor-actions">
        <el-button-group>
          <el-button @click="handleRefresh">
            <el-icon><Refresh /></el-icon>
            刷新
          </el-button>
          <el-button @click="handleEmergencyStop" type="danger">
            <el-icon><Warning /></el-icon>
            急停
          </el-button>
        </el-button-group>
      </div>
    </div>

    <!-- 实时状态卡片 -->
    <el-row :gutter="20" class="status-row">
      <el-col :span="6">
        <el-card class="status-card">
          <div class="status-item">
            <div class="status-icon battery">
              <el-icon size="24"><Lightning /></el-icon>
            </div>
            <div class="status-content">
              <div class="status-value">{{ realTimeStatus.battery }}%</div>
              <div class="status-label">电池电量</div>
              <el-progress 
                :percentage="realTimeStatus.battery" 
                :color="getBatteryColor(realTimeStatus.battery)"
                :show-text="false"
                size="small"
              />
            </div>
          </div>
        </el-card>
      </el-col>
 
    </el-row>

  
    <!-- 控制面板和统计 -->
    <el-row :gutter="20" class="control-row">
      <!-- 远程控制 -->
      <el-col :span="8">
        <el-card  class="caoz-card"> 
          <!-- class=".caoz-card" -->
          <template #header>
            <span>远程控制</span>
          </template>
          <div class="control-panel">
            <div class="control-buttons">
              <el-button 
                type="success" 
                @click="handleControl('start')"
                :disabled="ps.status === 'working'"
                block
              >
                <el-icon><VideoPlay /></el-icon>
                启动
              </el-button>
              <el-button 
                type="warning" 
                @click="handleControl('pause')"
                :disabled="ps.status !== 'working'"
                block
              >
                <el-icon><VideoPause /></el-icon>
                暂停
              </el-button>
              <el-button 
                type="info" 
                @click="handleControl('stop')"
                :disabled="ps.status === 'offline'"
                block
              >
                <el-icon><VideoStop /></el-icon>
                停止
              </el-button>
              <el-button 
                type="primary" 
                @click="handleControl('charge')"
                :disabled="ps.status === 'charging'"
                block
              >
                <el-icon><Lightning /></el-icon>
                充电
              </el-button>
            </div>
            <el-divider />
   
          </div>
        </el-card>
      </el-col>

  
      <!-- 系统信息 -->
      <el-col :span="8">
        <el-card  class="caoz-card">
          <template #header>
            <span>系统信息</span>
          </template>
          <div class="system-info">
            <div class="info-item">
              <span class="label">型号:</span>
              <span class="value">{{ ps.pstype }}</span>
            </div>
  
            <div class="info-item">
              <span class="label">IP地址:</span>
              <span class="value">{{ ps.ipaddress }}</span>
            </div>
            <div class="info-item">
              <span class="label">最后更新:</span>
              <span class="value">{{ realTimeStatus.timestamp }}</span>
            </div>
          </div>
        </el-card>
      </el-col>
    </el-row>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted, onUnmounted, reactive } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import { agvApi } from '@/api'
import type { AGV,PS, AGVRealTimeStatus,PSRealTimeStatus } from '@/types'

interface Props {
  ps: PS
}

const props = defineProps<Props>()
const emit = defineEmits<{
  close: []
}>()

// 响应式数据
const realTimeStatus = ref<PSRealTimeStatus>({
  id: props.ps.id,
  timestamp: new Date().toLocaleString(),
  
  battery: props.ps.batterylevel,
  status: props.ps.status,
})

const pathData = ref({
  current: [] as any[],
  planned: [] as any[]
})

const gotoForm = reactive({
  x: 0,
  y: 0,
  floor: 1
})

const mapContainer = ref()

// 定时器
let updateTimer: NodeJS.Timeout | null = null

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



const getPathPointStyle = (point: any) => {
  const x = (point.x / 1000) * 100
  const y = (point.y / 800) * 100
  return {
    left: `${x}%`,
    top: `${y}%`
  }
}

// 数据加载
const loadRealTimeStatus = async () => {
  try {
    const response = await agvApi.getRealTimeStatus(props.ps.id)
    realTimeStatus.value = response.data
  } catch (error) {
    console.error('加载实时状态失败:', error)
  }
}

const loadPathData = async () => {
  try {
    const response = await agvApi.getPath(props.ps.id)
    pathData.value = response.data
  } catch (error) {
    console.error('加载路径数据失败:', error)
  }
}

// 事件处理
const handleRefresh = () => {
  loadRealTimeStatus()
  loadPathData()
}

const handleEmergencyStop = async () => {
  try {
    await ElMessageBox.confirm(
      '确定要执行急停操作吗？这将立即停止AGV的所有动作。',
      '确认急停',
      {
        confirmButtonText: '确定',
        cancelButtonText: '取消',
        type: 'warning'
      }
    )
    await agvApi.emergencyStop(props.ps.id)
    ElMessage.success('急停指令发送成功')
    loadRealTimeStatus()
  } catch (error) {
    if (error !== 'cancel') {
      console.error('急停失败:', error)
      ElMessage.error('急停指令发送失败')
    }
  }
}

const handleControl = async (command: string) => {
  try {
    await agvApi.control(props.ps.id, command)
    ElMessage.success(`${command}指令发送成功`)
    loadRealTimeStatus()
  } catch (error) {
    console.error('控制失败:', error)
    ElMessage.error('控制指令发送失败')
  }
}



const handleCenterMap = () => {
  // 地图居中逻辑
  ElMessage.info('地图已居中到AGV位置')
}

// 启动实时更新
const startRealTimeUpdate = () => {
  updateTimer = setInterval(() => {
    loadRealTimeStatus()
  }, 2000) // 每2秒更新一次
}

const stopRealTimeUpdate = () => {
  if (updateTimer) {
    clearInterval(updateTimer)
    updateTimer = null
  }
}

onMounted(() => {
  loadRealTimeStatus()
  loadPathData()
  startRealTimeUpdate()
})

onUnmounted(() => {
  stopRealTimeUpdate()
})
</script>

<style scoped>
.agv-monitor {
  padding: 0;
  
  background: linear-gradient(135deg, #f5f7fa 0%, #c3cfe2 100%); /* 渐变背景 */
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

.agv-info h3 {
  margin: 0 0 8px 0;
  color: #333;
}

.status-row {
  margin-bottom: 20px;
}

.status-card {
  height: 120px;
  background: linear-gradient(135deg, #f5f7fa 0%, #c3cfe2 100%); /* 渐变背景 */
}
.caoz-card {
  height: 240px;
  background: linear-gradient(135deg, #f5f7fa 0%, #c3cfe2 100%); /* 渐变背景 */
}

.status-item {
  display: flex;
  align-items: center;
  height: 100%;
}

.status-icon {
  margin-right: 16px;
  padding: 12px;
  border-radius: 8px;
}

.status-icon.battery {
  background: #fff7e6;
  color: #fa8c16;
}

.status-icon.speed {
  background: #f6ffed;
  color: #52c41a;
}

.status-icon.temperature {
  background: #fff2f0;
  color: #ff4d4f;
}

.status-icon.signal {
  background: #f0f9ff;
  color: #1890ff;
}

.status-content {
  flex: 1;
}

.status-value {
  font-size: 24px;
  font-weight: bold;
  color: #333;
  line-height: 1;
}

.status-label {
  font-size: 12px;
  color: #666;
  margin: 4px 0;
}

.status-detail {
  font-size: 11px;
  color: #999;
}

.main-row {
  margin-bottom: 20px;
}

.position-map {
  height: 300px;
}

.map-container {
  height: 240px;
  background: #f5f5f5;
  border: 1px solid #e8e8e8;
  border-radius: 4px;
  position: relative;
  overflow: hidden;
}

.map-grid {
  width: 100%;
  height: 100%;
  position: relative;
  background-image: 
    linear-gradient(to right, #e8e8e8 1px, transparent 1px),
    linear-gradient(to bottom, #e8e8e8 1px, transparent 1px);
  background-size: 20px 20px;
}

.agv-position {
  position: absolute;
  width: 24px;
  height: 24px;
  background: #1890ff;
  color: white;
  border-radius: 50%;
  display: flex;
  align-items: center;
  justify-content: center;
  transform-origin: center;
  z-index: 10;
  box-shadow: 0 2px 8px rgba(24, 144, 255, 0.3);
}

.path-point {
  position: absolute;
  width: 6px;
  height: 6px;
  background: #52c41a;
  border-radius: 50%;
  z-index: 5;
}

.position-info {
  margin-top: 10px;
  display: flex;
  gap: 20px;
}

.info-item {
  display: flex;
  gap: 8px;
}

.info-item .label {
  color: #666;
  font-size: 12px;
}

.info-item .value {
  color: #333;
  font-size: 12px;
  font-weight: 500;
}

.sensors-grid {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 16px;
}

.sensor-item {
  display: flex;
  align-items: center;
  padding: 12px;
  border: 1px solid #e8e8e8;
  border-radius: 8px;
}

.sensor-icon {
  margin-right: 12px;
  padding: 8px;
  border-radius: 6px;
  background: #f5f5f5;
  color: #999;
}

.sensor-icon.active {
  background: #f6ffed;
  color: #52c41a;
}

.sensor-name {
  font-size: 14px;
  color: #333;
  margin-bottom: 4px;
}

.sensor-status {
  font-size: 12px;
  color: #ff4d4f;
}

.sensor-status.online {
  color: #52c41a;
}

.control-row {
  margin-bottom: 20px;
}

.control-panel {
  padding: 0;
   background: linear-gradient(135deg, #f5f7fa 0%, #c3cfe2 100%); /* 渐变背景 */
}

.control-buttons {
  display: flex;
  flex-direction: column;
  gap: 8px;
}

.goto-control h4 {
  margin: 0 0 12px 0;
  font-size: 14px;
  color: #333;
}

.statistics {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 16px;
}

.stat-item {
  text-align: center;
  padding: 12px;
  border: 1px solid #e8e8e8;
  border-radius: 8px;
}

.stat-label {
  font-size: 12px;
  color: #666;
  margin-bottom: 4px;
}

.stat-value {
  font-size: 18px;
  font-weight: bold;
  color: #333;
}

.system-info {
  display: flex;
  flex-direction: column;
  gap: 12px;
}

.system-info .info-item {
  display: flex;
  justify-content: space-between;
  padding: 8px 0;
  border-bottom: 1px solid #f0f0f0;
}

.system-info .info-item:last-child {
  border-bottom: none;
}

.system-info .label {
  color: #666;
  font-size: 12px;
}

.system-info .value {
  color: #333;
  font-size: 12px;
  font-weight: 500;
}

.temperature-high {
  color: #ff4d4f !important;
}

.temperature-warning {
  color: #faad14 !important;
}

.temperature-normal {
  color: #52c41a !important;
}

.card-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
}
</style> 