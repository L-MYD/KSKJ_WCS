<template>
  <div class="outbound-display" :class="{ 'fullscreen-mode': isFullscreen }">
    <!-- 全屏按钮 -->
    <div class="fullscreen-toggle">
      <el-button 
        type="primary" 
        :icon="fullscreenStore.isFullscreen ? Close : FullScreen" 
        @click="toggleFullscreen"
        circle
        size="large"
      ></el-button>
    </div>
    <!-- 数据卡片区域 -->
    <div class="dashboard-container"  :class="{ 'tv-optimized': fullscreenStore.isFullscreen }">
      <div class="dashboard-header">
        <h1 class="title">出库口实时监控</h1>
        <div class="header-actions">
          <el-button type="success" :icon="Refresh" @click="refreshData">刷新</el-button>
          <el-button type="info" :icon="Clock" @click="toggleAutoRefresh">
            {{ autoRefresh ? '停止刷新' : '自动刷新' }}
          </el-button>
          <span class="last-update">最后更新: {{ lastUpdateTime }}</span>
        </div>
      </div>

      <div class="cards-grid">
        <!-- 托盘信息卡片 -->
        <el-card class="data-card" shadow="hover">
          <template #header>
            <div class="card-header">
              <el-icon><Box /></el-icon>
              <span>托盘信息</span>
            </div>
          </template>
          <div class="card-content">
            <div class="data-item">
              <div class="data-label">托盘号</div>
              <div class="data-value pallet-id">{{ currentData.palletId || '--' }}</div>
            </div>
            <div class="data-item">
              <div class="data-label">操作类型</div>
              <div class="data-value">
                <el-tag 
                  :type="currentData.operationType === 'outbound' ? 'danger' : 'success'"
                  size="large"
                >
                  {{ currentData.operationType === 'outbound' ? '出库' : '入库' }}
                </el-tag>
              </div>
            </div>
            <div class="data-item">
              <div class="data-label">状态</div>
              <div class="data-value">
                <el-tag type="success" size="large">进行中</el-tag>
              </div>
            </div>
          </div>
        </el-card>

        <!-- 物料信息卡片 -->
        <el-card class="data-card" shadow="hover">
          <template #header>
            <div class="card-header">
              <el-icon><Goods /></el-icon>
              <span>物料信息</span>
            </div>
          </template>
          <div class="card-content">
            <div class="data-item">
              <div class="data-label">物料名称</div>
              <div class="data-value">{{ currentData.materialName || '--' }}</div>
            </div>
            <div class="data-item">
              <div class="data-label">物料编码</div>
              <div class="data-value">{{ currentData.materialCode || '--' }}</div>
            </div>
            <div class="data-item">
              <div class="data-label">规格型号</div>
              <div class="data-value">{{ currentData.specification || '--' }}</div>
            </div>
            <div class="data-item">
              <div class="data-label">批次号</div>
              <div class="data-value">{{ currentData.batch || '--' }}</div>
            </div>
          </div>
        </el-card>

        <!-- 数量信息卡片 -->
        <el-card class="data-card" shadow="hover">
          <template #header>
            <div class="card-header">
              <el-icon><Collection /></el-icon>
              <span>数量信息</span>
            </div>
          </template>
          <div class="card-content">
            <div class="data-item">
              <div class="data-label">数量</div>
              <div class="data-value quantity">{{ currentData.quantity || '--' }} {{ currentData.unit || '' }}</div>
            </div>
            <div class="data-item">
              <div class="data-label">已处理</div>
              <div class="data-value">
                <el-progress 
                  :percentage="processedPercentage" 
                  :color="processedPercentage > 80 ? '#67c23a' : processedPercentage > 50 ? '#e6a23c' : '#f56c6c'"
                />
                <span class="progress-text">{{ processedPercentage }}%</span>
              </div>
            </div>
            <div class="data-item">
              <div class="data-label">预计完成</div>
              <div class="data-value">{{ estimatedCompletion || '--' }}</div>
            </div>
          </div>
        </el-card>

        <!-- 时间信息卡片 -->
        <el-card class="data-card" shadow="hover">
          <template #header>
            <div class="card-header">
              <el-icon><Clock /></el-icon>
              <span>时间信息</span>
            </div>
          </template>
          <div class="card-content">
            <div class="data-item">
              <div class="data-label">开始时间</div>
              <div class="data-value">{{ currentData.startTime || '--' }}</div>
            </div>
            <div class="data-item">
              <div class="data-label">当前时间</div>
              <div class="data-value">{{ currentTime }}</div>
            </div>
            <div class="data-item">
              <div class="data-label">已用时间</div>
              <div class="data-value">{{ elapsedTime }}</div>
            </div>
            <div class="data-item">
              <div class="data-label">剩余时间</div>
              <div class="data-value">{{ remainingTime }}</div>
            </div>
          </div>
        </el-card>

        <!-- 位置信息卡片 -->
        <el-card class="data-card" shadow="hover">
          <template #header>
            <div class="card-header">
              <el-icon><Location /></el-icon>
              <span>位置信息</span>
            </div>
          </template>
          <div class="card-content">
            <div class="data-item">
              <div class="data-label">当前位置</div>
              <div class="data-value">{{ currentData.currentLocation || '--' }}</div>
            </div>
            <div class="data-item">
              <div class="data-label">目标位置</div>
              <div class="data-value">{{ currentData.targetLocation || '--' }}</div>
            </div>
            <div class="data-item">
              <div class="data-label">路径进度</div>
              <div class="data-value">
                <el-progress 
                  :percentage="pathProgress" 
                  color="#409eff"
                />
                <span class="progress-text">{{ pathProgress }}%</span>
              </div>
            </div>
          </div>
        </el-card>

        <!-- 状态信息卡片 -->
        <el-card class="data-card" shadow="hover">
          <template #header>
            <div class="card-header">
              <el-icon><Monitor /></el-icon>
              <span>状态监控</span>
            </div>
          </template>
          <div class="card-content">
            <div class="data-item">
              <div class="data-label">设备状态</div>
              <div class="data-value">
                <el-tag type="success" size="large">正常</el-tag>
              </div>
            </div>
            <div class="data-item">
              <div class="data-label">通信状态</div>
              <div class="data-value">
                <el-tag type="success" size="large">在线</el-tag>
              </div>
            </div>
            <div class="data-item">
              <div class="data-label">任务状态</div>
              <div class="data-value">
                <el-tag type="primary" size="large">执行中</el-tag>
              </div>
            </div>
            <div class="data-item">
              <div class="data-label">报警信息</div>
              <div class="data-value">
                <el-tag v-if="hasAlarm" type="danger" size="large">有报警</el-tag>
                <el-tag v-else type="info" size="large">无报警</el-tag>
              </div>
            </div>
          </div>
        </el-card>
      </div>

      <!-- 历史记录区域 -->
      <el-card class="history-card" shadow="hover">
        <template #header>
          <div class="card-header">
            <el-icon><List /></el-icon>
            <span>最近操作记录</span>
          </div>
        </template>
        <div class="history-content">
          <div 
            v-for="(record, index) in historyRecords" 
            :key="index" 
            class="history-item"
          >
            <div class="record-time">{{ record.time }}</div>
            <div class="record-pallet">{{ record.palletId }}</div>
            <div class="record-material">{{ record.materialName }}</div>
            <div class="record-type">
              <el-tag 
                :type="record.operationType === 'outbound' ? 'danger' : 'success'"
                size="small"
              >
                {{ record.operationType === 'outbound' ? '出库' : '入库' }}
              </el-tag>
            </div>
            <div class="record-status">
              <el-tag 
                :type="record.status === 'completed' ? 'success' : 'processing'"
                size="small"
              >
                {{ record.status === 'completed' ? '已完成' : '进行中' }}
              </el-tag>
            </div>
          </div>
        </div>
      </el-card>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted, onUnmounted, computed } from 'vue'
import { ElMessage } from 'element-plus'
import { 
  FullScreen, 
  Refresh, 
  Clock, 
  Close,
  Box,
  Goods,
  Collection,
  Location,
  Monitor,
  List
} from '@element-plus/icons-vue'
import screenfull from 'screenfull'
import { useFullscreenStore } from '@/stores/fullscreen'

const fullscreenStore = useFullscreenStore()
// 响应式数据
const isFullscreen = ref(false)
const autoRefresh = ref(true)
const currentData = ref<OutboundData>({})
const historyRecords = ref<HistoryRecord[]>([])
const lastUpdateTime = ref('')
const currentTime = ref('')
const startTime = ref<Date | null>(null)
let refreshInterval: NodeJS.Timeout | null = null
let timeInterval: NodeJS.Timeout | null = null
// 监听全屏状态变化
const change = () => {
  isFullscreen.value = screenfull.isFullscreen
}

// 类型定义
interface OutboundData {
  palletId?: string
  operationType?: 'outbound' | 'inbound'
  materialName?: string
  materialCode?: string
  specification?: string
  quantity?: number
  unit?: string
  batch?: string
  startTime?: string
  currentLocation?: string
  targetLocation?: string
}

interface HistoryRecord {
  time: string
  palletId: string
  materialName: string
  operationType: 'outbound' | 'inbound'
  status: 'completed' | 'processing'
}

// 计算属性
const processedPercentage = computed(() => {
  return Math.min(100, Math.floor(Math.random() * 100))
})

const pathProgress = computed(() => {
  return Math.min(100, Math.floor(Math.random() * 100))
})

const estimatedCompletion = computed(() => {
  if (!startTime.value) return '--'
  
  const now = new Date()
  const elapsed = now.getTime() - startTime.value.getTime()
  const totalTime = elapsed / (processedPercentage.value / 100)
  const remaining = totalTime - elapsed
  
  if (remaining <= 0) return '已完成'
  
  const minutes = Math.floor(remaining / 60000)
  return `${minutes} 分钟`
})

const elapsedTime = computed(() => {
  if (!startTime.value) return '--'
  
  const now = new Date()
  const elapsed = now.getTime() - startTime.value.getTime()
  const minutes = Math.floor(elapsed / 60000)
  
  return `${minutes} 分钟`
})

const remainingTime = computed(() => {
  if (!startTime.value) return '--'
  
  const now = new Date()
  const elapsed = now.getTime() - startTime.value.getTime()
  const totalTime = elapsed / (processedPercentage.value / 100)
  const remaining = totalTime - elapsed
  
  if (remaining <= 0) return '0 分钟'
  
  const minutes = Math.floor(remaining / 60000)
  return `${minutes} 分钟`
})

const hasAlarm = computed(() => {
  return Math.random() > 0.8 // 20% 概率有报警
})

// 模拟数据生成
const generateMockData = (): OutboundData => {
  const operations = ['outbound', 'inbound']
  const materials = [
    { name: '电子元件A', code: 'ELEC-A001', spec: '10x10x5mm', unit: '个' },
    { name: '电路板B', code: 'PCB-B002', spec: '15x20cm', unit: '块' },
    { name: '电阻器C', code: 'RES-C003', spec: '1KΩ', unit: '个' },
    { name: '电容器D', code: 'CAP-D004', spec: '100μF', unit: '个' },
    { name: '芯片E', code: 'CHIP-E005', spec: 'IC-1234', unit: '片' }
  ]
  
  const material = materials[Math.floor(Math.random() * materials.length)]
  const operation = operations[Math.floor(Math.random() * operations.length)] as 'outbound' | 'inbound'
  
  return {
    palletId: `PLT${String(Math.floor(Math.random() * 10000)).padStart(4, '0')}`,
    operationType: operation,
    materialName: material.name,
    materialCode: material.code,
    specification: material.spec,
    quantity: Math.floor(Math.random() * 100) + 1,
    unit: material.unit,
    batch: `B${new Date().getFullYear()}${String(Math.floor(Math.random() * 1000)).padStart(3, '0')}`,
    startTime: new Date().toLocaleTimeString('zh-CN'),
    currentLocation: `A${Math.floor(Math.random() * 10) + 1}区`,
    targetLocation: `B${Math.floor(Math.random() * 10) + 1}区`
  }
}

const generateHistoryRecords = (): HistoryRecord[] => {
  const records: HistoryRecord[] = []
  const operations = ['outbound', 'inbound']
  const materials = [
    '电子元件A', '电路板B', '电阻器C', '电容器D', '芯片E'
  ]
  
  for (let i = 0; i < 5; i++) {
    const now = new Date()
    now.setMinutes(now.getMinutes() - i * 15)
    
    records.push({
      time: now.toLocaleTimeString('zh-CN'),
      palletId: `PLT${String(Math.floor(Math.random() * 10000)).padStart(4, '0')}`,
      materialName: materials[Math.floor(Math.random() * materials.length)],
      operationType: operations[Math.floor(Math.random() * operations.length)] as 'outbound' | 'inbound',
      status: i === 0 ? 'processing' : 'completed'
    })
  }
  
  return records
}

// 刷新数据
const refreshData = () => {
  currentData.value = generateMockData()
  historyRecords.value = generateHistoryRecords()
  lastUpdateTime.value = new Date().toLocaleTimeString('zh-CN')
  
  if (!startTime.value) {
    startTime.value = new Date()
  }
  
  // ElMessage.success('数据已刷新')
}

// 更新当前时间
const updateCurrentTime = () => {
  currentTime.value = new Date().toLocaleTimeString('zh-CN')
}

// 切换自动刷新
const toggleAutoRefresh = () => {
  autoRefresh.value = !autoRefresh.value
  
  if (autoRefresh.value) {
    startAutoRefresh()
    ElMessage.success('已开启自动刷新')
  } else {
    stopAutoRefresh()
    ElMessage.info('已停止自动刷新')
  }
}

// 开始自动刷新
const startAutoRefresh = () => {
  if (refreshInterval) {
    clearInterval(refreshInterval)
  }
  
  refreshInterval = setInterval(() => {
    refreshData()
  }, 20000) // 每5秒刷新一次
}

// 停止自动刷新
const stopAutoRefresh = () => {
  if (refreshInterval) {
    clearInterval(refreshInterval)
    refreshInterval = null
  }
}


// 切换全屏
const toggleFullscreen = () => {
  if (!screenfull.isEnabled) {
    ElMessage.warning('您的浏览器不支持全屏操作')
    return
  }
  
  screenfull.toggle()
}
// 监听全屏变化
const handleFullscreenChange = () => {
  fullscreenStore.setFullscreen(screenfull.isFullscreen)
}

// 初始化数据
onMounted(() => {
  refreshData()
  startAutoRefresh()
    if (screenfull.isEnabled) {
    screenfull.on('change', handleFullscreenChange)
  }
  // 启动时间更新
  timeInterval = setInterval(updateCurrentTime, 1000)
  updateCurrentTime()
})

// 清理定时器
onUnmounted(() => {
  stopAutoRefresh()
    if (screenfull.isEnabled) {
    screenfull.off('change', handleFullscreenChange)
  }
  if (timeInterval) {
    clearInterval(timeInterval)
    timeInterval = null
  }
})
</script>

<style scoped>
.outbound-display {
  height: 100%;
  padding: 20px;
  position: relative;
  overflow: hidden;
}

/* 添加渐变背景和网格效果 */
.outbound-display::before {
  content: '';
  position: absolute;
  top: 0;
  left: 0;
  right: 0;
  bottom: 0;
  background: 
    /* 主背景渐变 - 专业深蓝色调 */
    linear-gradient(135deg, #0f1c30 0%, #1a3658 50%, #0f1c30 100%),
    /* 网格效果 */
    linear-gradient(rgba(25, 130, 196, 0.1) 1px, transparent 1px),
    linear-gradient(90deg, rgba(25, 130, 196, 0.1) 1px, transparent 1px);
  background-size: 
    cover, 
    20px 20px, 
    20px 20px;
  z-index: -1;
}

/* 添加动态粒子效果背景 */
.outbound-display::after {
  content: '';
  position: absolute;
  top: 0;
  left: 0;
  right: 0;
  bottom: 0;
  background-image: 
    radial-gradient(circle at 10% 20%, rgba(66, 133, 244, 0.1) 0%, transparent 20%),
    radial-gradient(circle at 90% 60%, rgba(52, 168, 83, 0.08) 0%, transparent 20%),
    radial-gradient(circle at 40% 80%, rgba(251, 188, 5, 0.06) 0%, transparent 20%);
  background-size: 100% 100%;
  z-index: -1;
  animation: subtleShift 20s ease-in-out infinite;
}

@keyframes subtleShift {
  0%, 100% {
    transform: translate(0, 0) scale(1);
    opacity: 1;
  }
  50% {
    transform: translate(-5px, -5px) scale(1.02);
    opacity: 0.9;
  }
}

/* 全屏模式样式 */
.fullscreen-mode {
  padding: 0;
  height: 100vh;
  overflow: hidden;
}

/* 全屏模式下的背景优化 */
.fullscreen-mode .outbound-display::before {
  background: 
    linear-gradient(135deg, #0a1424 0%, #152642 50%, #0a1424 100%),
    linear-gradient(rgba(25, 130, 196, 0.15) 1px, transparent 1px),
    linear-gradient(90deg, rgba(25, 130, 196, 0.15) 1px, transparent 1px);
  background-size: 
    cover, 
    30px 30px, 
    30px 30px;
}

/* 全屏按钮 */
.fullscreen-toggle {
  position: absolute;
  top: 20px;
  right: 20px;
  z-index: 1000;
}

/* 仪表板容器 */
.dashboard-container {
  height: 100%;
  display: flex;
  flex-direction: column;
}

/* 头部区域 */
.dashboard-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 20px;
  padding: 0 10px;
}

.title {
  margin: 0;
  color: #ffffff;
  font-size: 24px;
  font-weight: 500;
  text-shadow: 0 2px 4px rgba(0, 0, 0, 0.5);
  position: relative;
  display: inline-block;
}

.title::after {
  content: '';
  position: absolute;
  bottom: -8px;
  left: 0;
  width: 100%;
  height: 3px;
  background: linear-gradient(90deg, transparent, #1890ff, transparent);
  border-radius: 2px;
}

.header-actions {
  display: flex;
  align-items: center;
  gap: 15px;
}

.last-update {
  color: #b0b0b0;
  font-size: 14px;
}

/* 卡片网格布局 */
.cards-grid {
  display: grid;
  grid-template-columns: repeat(3, 1fr);
  gap: 20px;
  margin-bottom: 20px;
  flex: 1;
}

/* 数据卡片 - 玻璃拟态效果 */
.data-card {
  height: 100%;
  display: flex;
  flex-direction: column;
  background: rgba(255, 255, 255, 0.08);
  backdrop-filter: blur(10px);
  border: 1px solid rgba(255, 255, 255, 0.1);
  box-shadow: 
    0 8px 32px rgba(0, 0, 0, 0.3),
    inset 0 1px 0 rgba(255, 255, 255, 0.1);
  color: #e0e0e0;
}

.card-header {
  display: flex;
  align-items: center;
  font-weight: 500;
  background: rgba(0, 0, 0, 0.2);
  border-bottom: 1px solid rgba(255, 255, 255, 0.1);
  color: #ffffff;
}

.card-header .el-icon {
  margin-right: 8px;
}

.card-content {
  flex: 1;
  display: flex;
  flex-direction: column;
  justify-content: space-around;
}

.data-item {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 15px;
}

.data-item:last-child {
  margin-bottom: 0;
}

.data-label {
  color: #b0b0b0;
  font-size: 14px;
}

.data-value {
  color: #ffffff;
  font-weight: 500;
}

.pallet-id {
  color: #36cfc9;
  font-size: 18px;
  font-weight: bold;
  text-shadow: 0 0 10px rgba(54, 207, 201, 0.5);
}

.quantity {
  color: #ffa940;
  font-size: 18px;
  font-weight: bold;
  text-shadow: 0 0 10px rgba(255, 169, 64, 0.3);
}

.progress-text {
  margin-left: 10px;
  font-size: 14px;
  color: #b0b0b0;
}

/* 历史记录卡片 */
.history-card {
  height: 200px;
  background: rgba(255, 255, 255, 0.08);
  backdrop-filter: blur(10px);
  border: 1px solid rgba(255, 255, 255, 0.1);
  box-shadow: 
    0 8px 32px rgba(0, 0, 0, 0.3),
    inset 0 1px 0 rgba(255, 255, 255, 0.1);
  color: #e0e0e0;
}

.history-card :deep(.el-card__header) {
  background: rgba(0, 0, 0, 0.2);
  border-bottom: 1px solid rgba(255, 255, 255, 0.1);
  color: #ffffff;
}

.history-content {
  height: 140px;
  overflow-y: auto;
}

.history-item {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 8px 0;
  border-bottom: 1px solid rgba(255, 255, 255, 0.1);
}

.history-item:last-child {
  border-bottom: none;
}

.record-time {
  width: 100px;
  color: #b0b0b0;
  font-size: 12px;
}

.record-pallet {
  width: 100px;
  font-weight: 500;
  color: #ffffff;
}

.record-material {
  flex: 1;
  color: #b0b0b0;
}

.record-type, .record-status {
  width: 80px;
  text-align: center;
}

/* 电视大屏优化样式 */
.tv-optimized .title {
  font-size: 36px;
}

.tv-optimized .data-card {
  font-size: 18px;
}

.tv-optimized .data-label {
  font-size: 18px;
}

.tv-optimized .data-value {
  font-size: 20px;
}

.tv-optimized .pallet-id {
  font-size: 24px;
}

.tv-optimized .quantity {
  font-size: 24px;
}

.tv-optimized .el-tag {
  font-size: 18px;
  padding: 10px 16px;
}

.tv-optimized .history-card {
  height: 250px;
}

.tv-optimized .history-content {
  height: 190px;
}

.tv-optimized .history-item {
  padding: 12px 0;
  font-size: 16px;
}

/* 电视大屏优化背景 */
.tv-optimized.outbound-display::before {
  background: 
    linear-gradient(135deg, #08111c 0%, #0f1c30 50%, #08111c 100%),
    linear-gradient(rgba(25, 130, 196, 0.2) 1px, transparent 1px),
    linear-gradient(90deg, rgba(25, 130, 196, 0.2) 1px, transparent 1px);
  background-size: 
    cover, 
    40px 40px, 
    40px 40px;
}

/* 按钮样式优化 */
:deep(.el-button) {
  border: 1px solid rgba(255, 255, 255, 0.2);
  background: rgba(255, 255, 255, 0.1);
  color: #e0e0e0;
  transition: all 0.3s ease;
}

:deep(.el-button:hover) {
  background: rgba(255, 255, 255, 0.2);
  border-color: rgba(255, 255, 255, 0.3);
  transform: translateY(-2px);
  box-shadow: 0 4px 12px rgba(0, 0, 0, 0.3);
}

:deep(.el-button--primary) {
  background: linear-gradient(135deg, #1890ff 0%, #096dd9 100%);
  border: none;
}

:deep(.el-button--primary:hover) {
  background: linear-gradient(135deg, #40a9ff 0%, #1890ff 100%);
  box-shadow: 0 4px 12px rgba(24, 144, 255, 0.4);
}

:deep(.el-button--success) {
  background: linear-gradient(135deg, #52c41a 0%, #389e0d 100%);
  border: none;
}

:deep(.el-button--info) {
  background: linear-gradient(135deg, #909399 0%, #6b6d70 100%);
  border: none;
}

/* 标签样式优化 */
:deep(.el-tag) {
  background: rgba(255, 255, 255, 0.1);
  border: 1px solid rgba(255, 255, 255, 0.2);
  color: #e0e0e0;
}

/* 进度条样式优化 */
:deep(.el-progress-bar__outer) {
  background: rgba(255, 255, 255, 0.1);
  border-radius: 100px;
}

:deep(.el-progress-bar__inner) {
  border-radius: 100px;
  background: linear-gradient(90deg, #1890ff, #36cfc9);
  box-shadow: 0 0 6px rgba(24, 144, 255, 0.6);
}

/* 全屏按钮样式优化 */
:deep(.fullscreen-toggle .el-button) {
  background: rgba(0, 0, 0, 0.3);
  backdrop-filter: blur(10px);
  border: 1px solid rgba(255, 255, 255, 0.2);
  box-shadow: 0 4px 12px rgba(0, 0, 0, 0.3);
}

:deep(.fullscreen-toggle .el-button:hover) {
  background: rgba(0, 0, 0, 0.5);
  transform: scale(1.05);
}

/* 响应式布局 */
@media (max-width: 1200px) {
  .cards-grid {
    grid-template-columns: repeat(2, 1fr);
  }
  
  .outbound-display::before {
    background-size: 
      cover, 
      15px 15px, 
      15px 15px;
  }
}

@media (max-width: 768px) {
  .cards-grid {
    grid-template-columns: 1fr;
  }
  
  .dashboard-header {
    flex-direction: column;
    align-items: flex-start;
    gap: 15px;
  }
}
</style>