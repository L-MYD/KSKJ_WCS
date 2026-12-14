<template>
  <div class="agv-monitor">
    <!-- 监控头部 -->
    <div class="monitor-header">
      <div class="agv-info">
        <h3>{{ agv.psname }} ({{ agv.pssncode }})</h3>
        <el-tag :type="getStatusType(agv.status)" size="large">
          {{ getStatusText(agv.status) }}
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
      <el-col :span="6">
        <el-card class="status-card">
          <div class="status-item">
            <div class="status-icon speed">
              <el-icon size="24"><Odometer /></el-icon>
            </div>
            <!-- <div class="status-content">
              <div class="status-value">{{ realTimeStatus.speed }} m/s</div>
              <div class="status-label">当前速度</div>
              <div class="status-detail">最大: {{ agv.Speed }} m/s</div>
            </div> -->
          </div>
        </el-card>
      </el-col>
      <!-- <el-col :span="6">
        <el-card class="status-card">
          <div class="status-item">
            <div class="status-icon temperature">
              <el-icon size="24"><Sunny /></el-icon>
            </div>
            <div class="status-content">
              <div class="status-value" :class="getTemperatureClass(realTimeStatus.temperature)">
                {{ realTimeStatus.temperature }}°C
              </div>
              <div class="status-label">设备温度</div>
              <div class="status-detail">正常范围: 20-35°C</div>
            </div>
          </div>
        </el-card>
      </el-col> -->
      <!-- <el-col :span="6">
        <el-card class="status-card">
          <div class="status-item">
            <div class="status-icon signal">
              <el-icon size="24"><Connection /></el-icon>
            </div> -->
            <!-- <div class="status-content">
              <div class="status-value">{{ realTimeStatus.signal }}%</div>
              <div class="status-label">信号强度</div>
              <el-progress 
                :percentage="realTimeStatus.signal" 
                :color="getSignalColor(realTimeStatus.signal)"
                :show-text="false"
                size="small"
              />
            </div> -->
          <!-- </div>
        </el-card>
      </el-col> -->
    </el-row>

    <!-- 主要监控区域 -->
    <!-- <el-row :gutter="20" class="main-row">
    位置和路径 -->
      <!-- <el-col :span="12">
        <el-card>
          <template #header>
            <div class="card-header">
              <span>位置追踪</span>
              <el-button type="text" @click="handleCenterMap">
                <el-icon><Aim /></el-icon>
                居中
              </el-button>
            </div>
          </template>
          <div class="position-map"> -->
            <!-- <div class="map-container" ref="mapContainer"> -->
              <!-- 简化的地图显示 -->
              <!-- <div class="map-grid">
                <div 
                  class="agv-position" 
                  :style="getAGVPositionStyle()"
                  :title="`位置: (${realTimeStatus.position.x}, ${realTimeStatus.position.y})`"
                >
                  <el-icon size="20"><Truck /></el-icon>
                </div> -->
                <!-- 路径点 -->
                <!-- <div 
                  v-for="(point, index) in pathData.current" 
                  :key="index"
                  class="path-point"
                  :style="getPathPointStyle(point)"
                />
              </div>
            </div> -->
            <!-- <div class="position-info">
              <div class="info-item">
                <span class="label">当前位置:</span>
                <span class="value">
                  ({{ realTimeStatus.position.x }}, {{ realTimeStatus.position.y }}) 
                  F{{ realTimeStatus.position.floor }}
                </span>
              </div> -->
              <!-- <div class="info-item">
                <span class="label">朝向角度:</span>
                <span class="value">{{ realTimeStatus.position.angle }}°</span>
              </div> -->
            <!-- </div>
          </div>
        </el-card>
      </el-col> -->

      <!-- 传感器状态 -->
      <!-- <el-col :span="12">
        <el-card>
          <template #header>
            <span>传感器状态</span>
          </template>
          <div class="sensors-grid">
            <div class="sensor-item">
              <div class="sensor-icon" :class="{ active: realTimeStatus.sensors.lidar }">
                <el-icon size="24"><Radar /></el-icon>
              </div>
              <div class="sensor-info">
                <div class="sensor-name">激光雷达</div>
                <div class="sensor-status" :class="{ online: realTimeStatus.sensors.lidar }">
                  {{ realTimeStatus.sensors.lidar ? '正常' : '异常' }}
                </div>
              </div>
            </div>
            <div class="sensor-item">
              <div class="sensor-icon" :class="{ active: realTimeStatus.sensors.camera }">
                <el-icon size="24"><Camera /></el-icon>
              </div>
              <div class="sensor-info">
                <div class="sensor-name">摄像头</div>
                <div class="sensor-status" :class="{ online: realTimeStatus.sensors.camera }">
                  {{ realTimeStatus.sensors.camera ? '正常' : '异常' }}
                </div>
              </div>
            </div>
            <div class="sensor-item">
              <div class="sensor-icon" :class="{ active: realTimeStatus.sensors.ultrasonic }">
                <el-icon size="24"><Microphone /></el-icon>
              </div>
              <div class="sensor-info">
                <div class="sensor-name">超声波</div>
                <div class="sensor-status" :class="{ online: realTimeStatus.sensors.ultrasonic }">
                  {{ realTimeStatus.sensors.ultrasonic ? '正常' : '异常' }}
                </div>
              </div>
            </div>
            <div class="sensor-item">
              <div class="sensor-icon" :class="{ active: !realTimeStatus.sensors.emergency }">
                <el-icon size="24"><CircleClose /></el-icon>
              </div>
              <div class="sensor-info">
                <div class="sensor-name">急停按钮</div>
                <div class="sensor-status" :class="{ online: !realTimeStatus.sensors.emergency }">
                  {{ realTimeStatus.sensors.emergency ? '已按下' : '正常' }}
                </div>
              </div>
            </div>
          </div>
        </el-card>
      </el-col>
    </el-row> -->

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
                :disabled="agv.status === 'working'"
                block
              >
                <el-icon><VideoPlay /></el-icon>
                启动
              </el-button>
              <el-button 
                type="warning" 
                @click="handleControl('pause')"
                :disabled="agv.status !== 'working'"
                block
              >
                <el-icon><VideoPause /></el-icon>
                暂停
              </el-button>
              <el-button 
                type="info" 
                @click="handleControl('stop')"
                :disabled="agv.status === 'offline'"
                block
              >
                <el-icon><VideoStop /></el-icon>
                停止
              </el-button>
              <el-button 
                type="primary" 
                @click="handleControl('charge')"
                :disabled="agv.status === 'charging'"
                block
              >
                <el-icon><Lightning /></el-icon>
                充电
              </el-button>
            </div>
            <el-divider />
            <!-- <div class="goto-control">
              <h4>位置控制</h4>
              <el-form :model="gotoForm" size="small">
                <el-row :gutter="10">
                  <el-col :span="8">
                    <el-input-number v-model="gotoForm.x" placeholder="X" style="width: 100%;" />
                  </el-col>
                  <el-col :span="8">
                    <el-input-number v-model="gotoForm.y" placeholder="Y" style="width: 100%;" />
                  </el-col>
                  <el-col :span="8">
                    <el-input-number v-model="gotoForm.floor" placeholder="楼层" :min="1" style="width: 100%;" />
                  </el-col>
                </el-row>
                <el-button type="primary" @click="handleGoto" size="small" block style="margin-top: 10px;">
                  前往位置
                </el-button>
              </el-form>
            </div> -->
          </div>
        </el-card>
      </el-col>

      <!-- 实时统计 -->
      <!-- <el-col :span="8"> -->
        <!-- <el-card>
          <template #header>
            <span>运行统计</span>
          </template> -->
          <!-- <div class="statistics">
            <div class="stat-item">
              <div class="stat-label">今日任务</div>
              <div class="stat-value">{{ agv.statistics.tasksToday }}</div>
            </div>
            <div class="stat-item">
              <div class="stat-label">总完成任务</div>
              <div class="stat-value">{{ agv.statistics.tasksCompleted }}</div>
            </div>
            <div class="stat-item">
              <div class="stat-label">平均速度</div>
              <div class="stat-value">{{ agv.statistics.averageSpeed }} m/s</div>
            </div>
            <div class="stat-item">
              <div class="stat-label">工作效率</div>
              <div class="stat-value">{{ agv.statistics.efficiency }}%</div>
            </div> -->
            <!-- <div class="stat-item">
              <div class="stat-label">总行驶距离</div>
              <div class="stat-value">{{ (agv.totalDistance / 1000).toFixed(1) }} km</div>
            </div> -->
            <!-- <div class="stat-item">
              <div class="stat-label">总运行时间</div>
              <div class="stat-value">{{ (agv.totalRunTime / 60).toFixed(1) }} h</div>
            </div> -->
          <!-- </div> -->
        <!-- </el-card>
      </el-col> -->

      <!-- 系统信息 -->
      <el-col :span="8">
        <el-card  class="caoz-card">
          <template #header>
            <span>系统信息</span>
          </template>
          <div class="system-info">
            <div class="info-item">
              <span class="label">型号:</span>
              <span class="value">{{ agv.pssncode }}</span>
            </div>
            <div class="info-item">
              <span class="label">序列号:</span>
              <span class="value">{{ agv.pssncode }}</span>
            </div>
            <!-- <div class="info-item">
              <span class="label">固件版本:</span>
              <span class="value">{{ agv.firmware }}</span>
            </div> -->
            <div class="info-item">
              <span class="label">IP地址:</span>
              <span class="value">{{ agv.ipaddress }}</span>
            </div>
            <!-- <div class="info-item">
              <span class="label">载重:</span>
              <span class="value">{{ agv.loadWeight }}/{{ agv.maxLoadWeight }} kg</span>
            </div> -->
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
import type { AGV, AGVRealTimeStatus ,PSRealTimeStatus,TesAgv} from '@/types'

interface Props {
  agv: TesAgv
}

const props = defineProps<Props>()
const emit = defineEmits<{
  close: []
}>()

// 响应式数据
const realTimeStatus = ref<PSRealTimeStatus>({
  id: props.agv.id,
  timestamp: new Date().toLocaleString(),

  battery: props.agv.batterylevel,
  status: props.agv.status,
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

// const getAGVPositionStyle = () => {
//   const x = (realTimeStatus.value.position.x / 1000) * 100
//   const y = (realTimeStatus.value.position.y / 800) * 100
//   return {
//     left: `${x}%`,
//     top: `${y}%`,
//     transform: `rotate(${realTimeStatus.value.position.angle || 0}deg)`
//   }
// }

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
    const response = await agvApi.getRealTimeStatus(props.agv.id)
    realTimeStatus.value = response.data
  } catch (error) {
    console.error('加载实时状态失败:', error)
  }
}

const loadPathData = async () => {
  try {
    const response = await agvApi.getPath(props.agv.id)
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
    await agvApi.emergencyStop(props.agv.id)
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
    await agvApi.control(props.agv.id, command)
    ElMessage.success(`${command}指令发送成功`)
    loadRealTimeStatus()
  } catch (error) {
    console.error('控制失败:', error)
    ElMessage.error('控制指令发送失败')
  }
}

// const handleGoto = async () => {
//   try {
//     await agvApi.sendCommand({
//       agvId: props.agv.id,
//       command: 'goto',
//       params: {
//         x: gotoForm.x,
//         y: gotoForm.y,
//         floor: gotoForm.floor
//       }
//     })
//     ElMessage.success('前往指令发送成功')
//     loadRealTimeStatus()
//   } catch (error) {
//     console.error('前往指令失败:', error)
//     ElMessage.error('前往指令发送失败')
//   }
// }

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