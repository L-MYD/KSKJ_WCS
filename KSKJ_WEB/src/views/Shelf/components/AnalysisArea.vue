<template>
  <div class="sterilization-system">
    <!-- 顶部标题和操作区 -->
    <div class="header">
      <h1>解析/强解区库位可视化</h1>
      <div class="controls">
        <el-button @click="refreshData" type="primary">
          <el-icon><Refresh /></el-icon>
          刷新数据
        </el-button>
        <el-button @click="toggleGrid">
          <el-icon><Grid /></el-icon>
          {{ showGrid ? '隐藏网格' : '显示网格' }}
        </el-button>
        <el-select v-model="selectedLayout" placeholder="选择布局文件" @change="loadLayoutFile" style="width: 200px;">
          <el-option
            v-for="file in layoutFiles"
            :key="file.value"
            :label="file.label"
            :value="file.value"
          />
        </el-select>
        <el-button @click="importLayout">
          <el-icon><Upload /></el-icon>
          导入布局
        </el-button>
      </div>
    </div>

    <!-- 主要内容区 -->
    <div class="main-content">
      <!-- 左侧信息面板 -->
      <div class="info-panel">
        <el-card shadow="never">
          <template #header>
            <div class="card-header">
              <span>库位信息</span>
              <el-tag v-if="lastUpdated" type="info" size="small">
                更新: {{ lastUpdated }}
              </el-tag>
            </div>
          </template>
          <div v-if="selectedShelf" class="shelf-info">
            <div class="info-item">
              <label>库位ID:</label>
              <span>{{ selectedShelf.id }}</span>
            </div>
            <div class="info-item">
              <label>库位名称:</label>
              <span>{{ selectedShelf.name }}</span>
            </div>
            <div class="info-item">
              <label>当前状态:</label>
              <el-tag :type="getStatusTagType(selectedShelf.status)">
                {{ getStatusText(selectedShelf.status) }}
              </el-tag>
            </div>
            <div class="info-item">
              <label>容量:</label>
              <span>{{ selectedShelf.capacity }}</span>
            </div>
            <div class="info-item">
              <label>当前负载:</label>
              <span>{{ selectedShelf.currentLoad }}</span>
            </div>
            <div class="info-item">
              <label>位置:</label>
              <span>X:{{ selectedShelf.x }} Y:{{ selectedShelf.y }}</span>
            </div>
          </div>
          <div v-else class="no-selection">
            <el-empty description="点击库位查看详情" :image-size="100" />
          </div>
        </el-card>

        <el-card shadow="never" style="margin-top: 20px;">
          <template #header>
            <div class="card-header">
              <span>状态说明</span>
            </div>
          </template>
          <div class="status-legend">
            <div class="legend-item">
              <div class="color-box available"></div>
              <span>可用</span>
            </div>
            <div class="legend-item">
              <div class="color-box occupied"></div>
              <span>占用</span>
            </div>
            <div class="legend-item">
              <div class="color-box maintenance"></div>
              <span>维护中</span>
            </div>
            <div class="legend-item">
              <div class="color-box offline"></div>
              <span>离线</span>
            </div>
          </div>
        </el-card>
      </div>

      <!-- 中间可视化区域 -->
      <div class="visualization-area">
        <el-card shadow="never" class="visualization-card">
          <template #header>
            <div class="card-header">
              <span>待灭菌区布局 - {{ currentLayoutName }}</span>
              <span class="shelf-count">库位数量: {{ shelves.length }}</span>
            </div>
          </template>
          <div class="canvas-container">
            <div 
              class="layout-canvas" 
              :class="{ 'show-grid': showGrid }"
              ref="canvas"
              :style="{ width: canvasSize.width + 'px', height: canvasSize.height + 'px' }"
            >
              <!-- 网格背景 -->
              <div class="grid-background" v-if="showGrid"></div>
              
              <!-- 库位标记 -->
              <div
                v-for="shelf in shelves"
                :key="shelf.id"
                class="shelf-marker"
                :class="[`status-${shelf.status}`, { selected: selectedShelf && selectedShelf.id === shelf.id }]"
                :style="getShelfStyle(shelf)"
                @click="selectShelf(shelf)"
              >
                <!-- <div class="marker-content">
                  <span class="shelf-id">{{ shelf.id }}</span>
                  <span class="shelf-status">{{ getStatusText(shelf.status) }}</span>
                </div> -->
              </div>
            </div>
          </div>
          <div class="canvas-info">
            画布尺寸: {{ canvasSize.width }} × {{ canvasSize.height }} px
          </div>
        </el-card>
      </div>

      <!-- 右侧统计面板 -->
      <div class="stats-panel">
        <el-card shadow="never">
          <template #header>
            <div class="card-header">
              <span>区域统计</span>
            </div>
          </template>
          <div class="stats-content">
            <div class="stat-item">
              <div class="stat-value">{{ shelves.length }}</div>
              <div class="stat-label">总库位数</div>
            </div>
            <div class="stat-item">
              <div class="stat-value">{{ availableCount }}</div>
              <div class="stat-label">可用库位</div>
            </div>
            <div class="stat-item">
              <div class="stat-value">{{ occupiedCount }}</div>
              <div class="stat-label">占用库位</div>
            </div>
            <div class="stat-item">
              <div class="stat-value">{{ maintenanceCount }}</div>
              <div class="stat-label">维护中</div>
            </div>
            <div class="stat-item">
              <div class="stat-value">{{ offlineCount }}</div>
              <div class="stat-label">离线</div>
            </div>
            <div class="stat-item">
              <div class="stat-value">{{ utilizationRate }}%</div>
              <div class="stat-label">利用率</div>
            </div>
          </div>
        </el-card>

        <el-card shadow="never" style="margin-top: 20px;">
          <template #header>
            <div class="card-header">
              <span>系统信息</span>
            </div>
          </template>
          <div class="system-info">
            <div class="info-item">
              <label>布局文件:</label>
              <span>{{ currentLayoutName }}</span>
            </div>
            <div class="info-item">
              <label>数据更新时间:</label>
              <span>{{ lastUpdated || '暂无数据' }}</span>
            </div>
            <div class="info-item">
              <label>后端API:</label>
              <span>{{ apiStatus }}</span>
            </div>
          </div>
        </el-card>
      </div>
    </div>

    <!-- 加载状态 -->
    <div v-if="loading" class="loading-overlay">
      <el-icon class="loading-icon"><Loading /></el-icon>
      <span>正在加载布局数据...</span>
    </div>
  </div>
</template>

<script setup>
import { ref, reactive, computed, onMounted } from 'vue'
import { ElMessage } from 'element-plus'
import { Refresh, Grid, Loading, Upload } from '@element-plus/icons-vue'

// 响应式数据
const showGrid = ref(true)
const selectedShelf = ref(null)
const loading = ref(false)
const lastUpdated = ref('')
const apiStatus = ref('未连接')
const currentLayoutName = ref('默认布局')
const selectedLayout = ref('default-layout.json')
const canvasSize = reactive({ width: 1200, height: 800 })

// 可选的布局文件
const layoutFiles = ref([
  { label: '默认布局', value: 'default-layout.json' },
  { label: '待灭菌灭菌区布局1', value: 'sterilization-layout-1.json' },
  { label: '待灭菌灭菌区布局2', value: 'sterilization-layout-2.json' },
  { label: '大型仓库布局', value: 'large-warehouse-layout.json' }
])

// 布局数据
const layoutData = reactive({
  timestamp: "",
  canvasWidth: 1200,
  canvasHeight: 800,
  shelves: []
})

// 计算属性
const shelves = computed(() => layoutData.shelves)
const availableCount = computed(() => shelves.value.filter(s => s.status === 'available').length)
const occupiedCount = computed(() => shelves.value.filter(s => s.status === 'occupied').length)
const maintenanceCount = computed(() => shelves.value.filter(s => s.status === 'maintenance').length)
const offlineCount = computed(() => shelves.value.filter(s => s.status === 'offline').length)
const utilizationRate = computed(() => {
  const totalCapacity = shelves.value.reduce((sum, shelf) => sum + shelf.capacity, 0)
  const totalLoad = shelves.value.reduce((sum, shelf) => sum + shelf.currentLoad, 0)
  return totalCapacity > 0 ? Math.round((totalLoad / totalCapacity) * 100) : 0
})

// 方法
const getStatusText = (status) => {
  const statusMap = {
    available: '可用',
    occupied: '占用',
    maintenance: '维护',
    offline: '离线'
  }
  return statusMap[status] || status
}

const getStatusTagType = (status) => {
  const typeMap = {
    available: 'success',
    occupied: 'warning',
    maintenance: 'danger',
    offline: 'info'
  }
  return typeMap[status] || 'info'
}

const getShelfStyle = (shelf) => {
  return {
    left: `${shelf.x}px`,
    top: `${shelf.y}px`
  }
}

const selectShelf = (shelf) => {
  selectedShelf.value = shelf
}

const toggleGrid = () => {
  showGrid.value = !showGrid.value
}

// 导入布局功能
const importLayout = () => {
  const input = document.createElement('input')
  input.type = 'file'
  input.accept = '.json'
  
  input.onchange = e => {
    const file = e.target.files[0]
    if (!file) return
    
    const reader = new FileReader()
    reader.onload = event => {
      try {
        const layoutData = JSON.parse(event.target.result)
        
        // 验证数据格式
        if (!layoutData.shelves || !Array.isArray(layoutData.shelves)) {
          throw new Error('无效的布局文件格式')
        }
        
        // 更新布局数据
        layoutData.timestamp = layoutData.timestamp || new Date().toISOString()
        layoutData.canvasWidth = layoutData.canvasWidth || 1200
        layoutData.canvasHeight = layoutData.canvasHeight || 800
        layoutData.shelves = layoutData.shelves
        
        // 更新画布尺寸
        canvasSize.width = layoutData.canvasWidth
        canvasSize.height = layoutData.canvasHeight
        
        // 更新当前布局名称
        currentLayoutName.value = file.name.replace('.json', '')
        
        ElMessage.success('布局导入成功')
      } catch (error) {
        console.error('导入失败:', error)
        ElMessage.error('布局文件格式错误，导入失败')
      }
    }
    reader.readAsText(file)
  }
  
  input.click()
}

// 加载布局文件
const loadLayoutFile = async (filename = selectedLayout.value) => {
  try {
    loading.value = true
    currentLayoutName.value = layoutFiles.value.find(f => f.value === filename)?.label || filename
    
    // 从项目根目录加载JSON文件
    const response = await fetch(`/${filename}`)
    if (!response.ok) {
      throw new Error(`加载布局文件失败: ${response.status}`)
    }
    
    const data = await response.json()
    
    // 验证数据格式
    if (data.shelves && Array.isArray(data.shelves)) {
      layoutData.timestamp = data.timestamp || new Date().toISOString()
      layoutData.canvasWidth = data.canvasWidth || 1200
      layoutData.canvasHeight = data.canvasHeight || 800
      layoutData.shelves = data.shelves
      
      // 更新画布尺寸
      canvasSize.width = layoutData.canvasWidth
      canvasSize.height = layoutData.canvasHeight
      
      ElMessage.success(`布局文件加载成功: ${currentLayoutName.value}`)
      
      // 加载完成后获取后端数据更新状态
      await fetchBackendData()
    } else {
      throw new Error('无效的布局文件格式')
    }
  } catch (error) {
    console.error('加载布局文件失败:', error)
    ElMessage.error(`加载布局文件失败: ${error.message}`)
  } finally {
    loading.value = false
  }
}

// 从后端获取数据更新状态
// 从后端获取数据更新状态（无弹窗版本）
const fetchBackendData = async () => {
  try {
    // 这里替换为您的实际API端点
    const response = await fetch('/api/shelf-status')
    if (response.ok) {
      const backendData = await response.json()
      
      // 根据后端数据更新库位状态
      if (backendData && Array.isArray(backendData)) {
        backendData.forEach(item => {
          const shelf = layoutData.shelves.find(s => s.id === item.id)
          if (shelf) {
            shelf.status = item.status
            shelf.currentLoad = item.currentLoad || 0
          }
        })
        
        lastUpdated.value = new Date().toLocaleTimeString()
        apiStatus.value = '已连接'
      }
    } else {
      // 静默失败，只更新状态，不弹窗
      apiStatus.value = '连接失败'
    }
  } catch (error) {
    console.error('获取后端数据失败:', error)
    // 静默失败，只更新状态，不弹窗
    apiStatus.value = '连接失败'
  }
}

// 刷新数据
const refreshData = async () => {
  // 在手动刷新时显示加载提示
  const loadingMessage = ElMessage.loading('正在刷新数据...', 0)
  
  try {
    await fetchBackendData()
    // 手动刷新时显示成功提示
    if (apiStatus.value === '已连接') {
      ElMessage.success('数据刷新成功')
    } else {
      ElMessage.warning('后端连接失败，使用缓存数据')
    }
  } finally {
    // 关闭加载提示
    loadingMessage.close()
  }
}

// 组件挂载时自动加载默认布局
onMounted(async () => {
  await loadLayoutFile('warehouse-layout-2025-09-12.3.json')
  
  // 设置定时刷新数据（可选）
  setInterval(fetchBackendData, 30000) // 每30秒刷新一次
})
</script>

<style scoped>
.sterilization-system {
  padding: 20px;
  background-color: #f5f7fa;
  min-height: 100vh;
  position: relative;
}

.header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 20px;
  padding: 0 10px;
}

.header h1 {
  color: #409EFF;
  font-size: 24px;
}

.controls {
  display: flex;
  gap: 10px;
  align-items: center;
}

.main-content {
  display: flex;
  gap: 20px;
}

.info-panel, .stats-panel {
  width: 300px;
  flex-shrink: 0;
}

.visualization-area {
  flex: 1;
}

.visualization-card {
  height: 100%;
}

.card-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
}

.shelf-count {
  font-size: 14px;
  color: #909399;
}

.canvas-container {
  position: relative;
  overflow: auto;
  border: 1px solid #dcdfe6;
  border-radius: 4px;
  background-color: #fff;
  max-height: 600px;
}

.layout-canvas {
  position: relative;
  min-height: 500px;
}

.show-grid {
  background: linear-gradient(45deg, #f5f5f5 25%, transparent 25%), 
              linear-gradient(-45deg, #f5f5f5 25%, transparent 25%), 
              linear-gradient(45deg, transparent 75%, #f5f5f5 75%), 
              linear-gradient(-45deg, transparent 75%, #f5f5f5 75%);
  background-size: 20px 20px;
  background-position: 0 0, 0 10px, 10px -10px, -10px 0px;
}

.shelf-marker {
  position: absolute;
  width: 10px;
  height: 10px;
  border-radius: 4px;
  display: flex;
  align-items: center;
  justify-content: center;
  cursor: pointer;
  transition: all 0.3s;
  box-shadow: 0 2px 4px rgba(0, 0, 0, 0.1);
}

.shelf-marker:hover {
  transform: scale(1.05);
  box-shadow: 0 4px 8px rgba(0, 0, 0, 0.15);
}

.shelf-marker.selected {
  outline: 2px solid #409EFF;
  outline-offset: 2px;
}

.marker-content {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
}

.shelf-id {
  font-size: 12px;
  font-weight: bold;
  color: white;
}

.shelf-status {
  font-size: 10px;
  color: white;
}

.status-available {
  background-color: #67C23A;
}

.status-occupied {
  background-color: #E6A23C;
}

.status-maintenance {
  background-color: #F56C6C;
}

.status-offline {
  background-color: #909399;
}

.shelf-info {
  padding: 10px 0;
}

.info-item {
  display: flex;
  justify-content: space-between;
  margin-bottom: 10px;
  padding-bottom: 10px;
  border-bottom: 1px solid #ebeef5;
}

.info-item:last-child {
  border-bottom: none;
  margin-bottom: 0;
  padding-bottom: 0;
}

.info-item label {
  font-weight: bold;
  color: #606266;
}

.no-selection {
  padding: 30px 0;
  text-align: center;
  color: #909399;
}

.status-legend {
  display: flex;
  flex-direction: column;
  gap: 10px;
}

.legend-item {
  display: flex;
  align-items: center;
  gap: 10px;
}

.color-box {
  width: 20px;
  height: 20px;
  border-radius: 4px;
}

.color-box.available {
  background-color: #67C23A;
}

.color-box.occupied {
  background-color: #E6A23C;
}

.color-box.maintenance {
  background-color: #F56C6C;
}

.color-box.offline {
  background-color: #909399;
}

.stats-content {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 15px;
}

.stat-item {
  text-align: center;
  padding: 15px;
  background-color: #f5f7fa;
  border-radius: 4px;
}

.stat-value {
  font-size: 24px;
  font-weight: bold;
  color: #409EFF;
  margin-bottom: 5px;
}

.stat-label {
  font-size: 12px;
  color: #909399;
}

.system-info {
  padding: 10px 0;
}

.canvas-info {
  padding: 10px;
  font-size: 12px;
  color: #909399;
  text-align: center;
  border-top: 1px solid #ebeef5;
}

.loading-overlay {
  position: absolute;
  top: 0;
  left: 0;
  right: 0;
  bottom: 0;
  background-color: rgba(255, 255, 255, 0.8);
  display: flex;
  flex-direction: column;
  justify-content: center;
  align-items: center;
  z-index: 9999;
}

.loading-icon {
  font-size: 40px;
  color: #409EFF;
  margin-bottom: 10px;
  animation: rotating 2s linear infinite;
}

@keyframes rotating {
  from {
    transform: rotate(0deg);
  }
  to {
    transform: rotate(360deg);
  }
}

.grid-background {
  position: absolute;
  top: 0;
  left: 0;
  width: 100%;
  height: 100%;
  background: linear-gradient(45deg, #f5f5f5 25%, transparent 25%), 
              linear-gradient(-45deg, #f5f5f5 25%, transparent 25%), 
              linear-gradient(45deg, transparent 75%, #f5f5f5 75%), 
              linear-gradient(-45deg, transparent 75%, #f5f5f5 75%);
  background-size: 20px 20px;
  background-position: 0 0, 0 10px, 10px -10px, -10px 0px;
  pointer-events: none;
  z-index: 0;
}
</style>