<template>
  <div class="location-tracking">
    <!-- 工具栏 -->
    <div class="toolbar">
      <div class="toolbar-left">
        <el-input
          v-model="searchKeyword"
          placeholder="搜索料箱ID"
          style="width: 200px;"
          clearable
          @change="handleSearch"
        >
          <template #prefix>
            <el-icon><Search /></el-icon>
          </template>
        </el-input>
        <el-select
          v-model="selectedFloor"
          placeholder="选择楼层"
          style="width: 120px;"
          @change="handleFloorChange"
        >
          <el-option label="全部楼层" value="" />
          <el-option label="1楼" value="1" />
          <el-option label="2楼" value="2" />
          <el-option label="3楼" value="3" />
        </el-select>
        <el-select
          v-model="selectedZone"
          placeholder="选择区域"
          style="width: 120px;"
          @change="handleZoneChange"
        >
          <el-option label="全部区域" value="" />
          <el-option label="A区" value="A" />
          <el-option label="B区" value="B" />
          <el-option label="C区" value="C" />
          <el-option label="装卸区" value="DOCK" />
        </el-select>
        <el-button type="primary" @click="handleSearch">
          <el-icon><Search /></el-icon>
          搜索
        </el-button>
        <el-button @click="handleReset">
          <el-icon><Refresh /></el-icon>
          重置
        </el-button>
      </div>
      <div class="toolbar-right">
        <el-button @click="handleAutoRefresh">
          <el-icon><Timer /></el-icon>
          {{ autoRefresh ? '停止自动刷新' : '开启自动刷新' }}
        </el-button>
        <el-button @click="handleRefresh">
          <el-icon><Refresh /></el-icon>
          刷新
        </el-button>
      </div>
    </div>

    <!-- 主要内容区域 -->
    <el-row :gutter="20">
      <!-- 地图区域 -->
      <el-col :span="16">
        <el-card>
          <template #header>
            <span>仓库地图 - {{ selectedFloor ? selectedFloor + '楼' : '全部楼层' }}</span>
            <div style="float: right;">
              <el-button-group>
                <el-button :type="viewMode === 'map' ? 'primary' : ''" @click="setViewMode('map')">
                  <el-icon><MapLocation /></el-icon>
                  地图视图
                </el-button>
                <el-button :type="viewMode === 'list' ? 'primary' : ''" @click="setViewMode('list')">
                  <el-icon><List /></el-icon>
                  列表视图
                </el-button>
              </el-button-group>
            </div>
          </template>

          <!-- 地图视图 -->
          <div v-if="viewMode === 'map'" class="map-container">
            <div ref="mapCanvas" class="map-canvas" @click="handleMapClick">
              <!-- 地图背景 -->
              <div class="map-background">
                <!-- 区域划分 -->
                <div class="zone zone-a">A区</div>
                <div class="zone zone-b">B区</div>
                <div class="zone zone-c">C区</div>
                <div class="zone zone-dock">装卸区</div>
                
                <!-- 料箱位置点 -->
                <div
                  v-for="container in filteredContainers"
                  :key="container.id"
                  class="container-marker"
                  :class="getMarkerClass(container)"
                  :style="getMarkerStyle(container)"
                  @click.stop="handleMarkerClick(container)"
                  @mouseenter="handleMarkerHover(container, $event)"
                  @mouseleave="handleMarkerLeave"
                >
                  <el-icon><Box /></el-icon>
                  <span class="marker-label">{{ container.id }}</span>
                </div>
                
                <!-- 移动轨迹 -->
                <svg class="trajectory-layer" v-if="selectedContainer && showTrajectory">
                  <path
                    v-for="(path, index) in trajectoryPaths"
                    :key="index"
                    :d="path.d"
                    :stroke="path.color"
                    stroke-width="2"
                    fill="none"
                    stroke-dasharray="5,5"
                  />
                </svg>
              </div>
            </div>
            
            <!-- 地图图例 -->
            <div class="map-legend">
              <div class="legend-item">
                <div class="legend-marker empty"></div>
                <span>空闲</span>
              </div>
              <div class="legend-item">
                <div class="legend-marker loaded"></div>
                <span>已装载</span>
              </div>
              <div class="legend-item">
                <div class="legend-marker in_transit"></div>
                <span>运输中</span>
              </div>
              <div class="legend-item">
                <div class="legend-marker stored"></div>
                <span>已存储</span>
              </div>
            </div>
          </div>

          <!-- 列表视图 -->
          <div v-else class="list-view">
            <el-table :data="filteredContainers" style="width: 100%" height="500">
              <el-table-column prop="id" label="料箱ID" width="120" />
              <el-table-column prop="status" label="状态" width="100">
                <template #default="{ row }">
                  <el-tag size="small" :type="getStatusType(row.status)">
                    {{ getStatusText(row.status) }}
                  </el-tag>
                </template>
              </el-table-column>
              <el-table-column prop="currentLocation" label="当前位置" width="120" />
              <el-table-column prop="zone" label="所在区域" width="100" />
              <el-table-column prop="floor" label="楼层" width="80" />
              <el-table-column prop="coordinates" label="坐标" width="120">
                <template #default="{ row }">
                  ({{ row.coordinates.x }}, {{ row.coordinates.y }})
                </template>
              </el-table-column>
              <el-table-column prop="lastUpdate" label="最后更新" width="150">
                <template #default="{ row }">
                  {{ formatTime(row.lastUpdate) }}
                </template>
              </el-table-column>
              <el-table-column label="操作" width="150">
                <template #default="{ row }">
                  <el-button type="text" size="small" @click="handleViewTrajectory(row)">轨迹</el-button>
                  <el-button type="text" size="small" @click="handleLocateOnMap(row)">定位</el-button>
                  <el-button type="text" size="small" @click="handleViewDetails(row)">详情</el-button>
                </template>
              </el-table-column>
            </el-table>
          </div>
        </el-card>
      </el-col>

      <!-- 信息面板 -->
      <el-col :span="8">
        <!-- 统计信息 -->
        <el-card style="margin-bottom: 20px;">
          <template #header>
            <span>位置统计</span>
          </template>
          <div class="location-stats">
            <div class="stat-item">
              <span class="label">总料箱数:</span>
              <span class="value">{{ locationStats.total }}</span>
            </div>
            <div class="stat-item">
              <span class="label">A区:</span>
              <span class="value">{{ locationStats.zoneA }}</span>
            </div>
            <div class="stat-item">
              <span class="label">B区:</span>
              <span class="value">{{ locationStats.zoneB }}</span>
            </div>
            <div class="stat-item">
              <span class="label">C区:</span>
              <span class="value">{{ locationStats.zoneC }}</span>
            </div>
            <div class="stat-item">
              <span class="label">装卸区:</span>
              <span class="value">{{ locationStats.zoneDock }}</span>
            </div>
            <div class="stat-item">
              <span class="label">运输中:</span>
              <span class="value">{{ locationStats.inTransit }}</span>
            </div>
          </div>
        </el-card>

        <!-- 选中料箱信息 -->
        <el-card v-if="selectedContainer">
          <template #header>
            <span>料箱信息</span>
            <el-button type="text" @click="clearSelection" style="float: right;">
              <el-icon><Close /></el-icon>
            </el-button>
          </template>
          <div class="container-info">
            <el-descriptions :column="1" size="small">
              <el-descriptions-item label="料箱ID">{{ selectedContainer.id }}</el-descriptions-item>
              <el-descriptions-item label="状态">
                <el-tag size="small" :type="getStatusType(selectedContainer.status)">
                  {{ getStatusText(selectedContainer.status) }}
                </el-tag>
              </el-descriptions-item>
              <el-descriptions-item label="当前位置">{{ selectedContainer.currentLocation }}</el-descriptions-item>
              <el-descriptions-item label="所在区域">{{ selectedContainer.zone }}</el-descriptions-item>
              <el-descriptions-item label="楼层">{{ selectedContainer.floor }}楼</el-descriptions-item>
              <el-descriptions-item label="坐标">
                ({{ selectedContainer.coordinates.x }}, {{ selectedContainer.coordinates.y }})
              </el-descriptions-item>
              <el-descriptions-item label="最后更新">{{ formatTime(selectedContainer.lastUpdate) }}</el-descriptions-item>
            </el-descriptions>
            
            <div class="action-buttons">
              <el-button type="primary" size="small" @click="handleViewTrajectory(selectedContainer)">
                <el-icon><Route /></el-icon>
                查看轨迹
              </el-button>
              <el-button size="small" @click="handleMoveContainer">
                <el-icon><Position /></el-icon>
                移动料箱
              </el-button>
            </div>
          </div>
        </el-card>

        <!-- 实时动态 -->
        <el-card>
          <template #header>
            <span>实时动态</span>
          </template>
          <div class="real-time-updates">
            <div
              v-for="update in realtimeUpdates"
              :key="update.id"
              class="update-item"
              :class="update.type"
            >
              <div class="update-time">{{ formatTime(update.timestamp) }}</div>
              <div class="update-content">{{ update.message }}</div>
            </div>
          </div>
        </el-card>
      </el-col>
    </el-row>

    <!-- 轨迹查看对话框 -->
    <el-dialog v-model="trajectoryVisible" title="移动轨迹" width="900px">
      <div v-if="selectedContainer">
        <div class="trajectory-info">
          <el-descriptions :column="3" border size="small">
            <el-descriptions-item label="料箱ID">{{ selectedContainer.id }}</el-descriptions-item>
            <el-descriptions-item label="总移动距离">{{ trajectoryData.totalDistance }}米</el-descriptions-item>
            <el-descriptions-item label="移动次数">{{ trajectoryData.moveCount }}次</el-descriptions-item>
          </el-descriptions>
        </div>
        
        <!-- 轨迹图表 -->
        <div class="trajectory-chart">
          <div ref="trajectoryChart" style="height: 300px; margin-top: 20px;"></div>
        </div>
        
        <!-- 轨迹点列表 -->
        <el-card style="margin-top: 20px;">
          <template #header>
            <span>轨迹点详情</span>
          </template>
          <el-table :data="trajectoryData.points" style="width: 100%" max-height="250">
            <el-table-column type="index" label="序号" width="60" />
            <el-table-column prop="location" label="位置" width="120" />
            <el-table-column prop="zone" label="区域" width="80" />
            <el-table-column prop="coordinates" label="坐标" width="100">
              <template #default="{ row }">
                ({{ row.coordinates.x }}, {{ row.coordinates.y }})
              </template>
            </el-table-column>
            <el-table-column prop="timestamp" label="时间" width="150">
              <template #default="{ row }">
                {{ formatTime(row.timestamp) }}
              </template>
            </el-table-column>
            <el-table-column prop="duration" label="停留时长" width="100">
              <template #default="{ row }">
                {{ row.duration }}分钟
              </template>
            </el-table-column>
            <el-table-column prop="action" label="动作" width="100" />
            <el-table-column prop="remark" label="备注" />
          </el-table>
        </el-card>
      </div>
    </el-dialog>

    <!-- 移动料箱对话框 -->
    <el-dialog v-model="moveVisible" title="移动料箱" width="500px">
      <el-form :model="moveForm" label-width="100px">
        <el-form-item label="料箱ID">
          <el-input v-model="moveForm.containerId" disabled />
        </el-form-item>
        <el-form-item label="当前位置">
          <el-input v-model="moveForm.currentLocation" disabled />
        </el-form-item>
        <el-form-item label="目标位置" required>
          <el-select v-model="moveForm.targetLocation" placeholder="请选择目标位置" style="width: 100%;">
            <el-option
              v-for="location in availableLocations"
              :key="location.id"
              :label="location.name"
              :value="location.id"
            />
          </el-select>
        </el-form-item>
        <el-form-item label="移动方式">
          <el-radio-group v-model="moveForm.moveType">
            <el-radio label="manual">手动移动</el-radio>
            <el-radio label="agv">AGV运输</el-radio>
          </el-radio-group>
        </el-form-item>
        <el-form-item label="优先级" v-if="moveForm.moveType === 'agv'">
          <el-select v-model="moveForm.priority" style="width: 100%;">
            <el-option label="低" value="low" />
            <el-option label="中" value="medium" />
            <el-option label="高" value="high" />
            <el-option label="紧急" value="urgent" />
          </el-select>
        </el-form-item>
        <el-form-item label="移动原因">
          <el-input v-model="moveForm.reason" type="textarea" :rows="3" placeholder="请输入移动原因（可选）" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="moveVisible = false">取消</el-button>
        <el-button type="primary" @click="handleConfirmMove">确定移动</el-button>
      </template>
    </el-dialog>

    <!-- 悬浮提示 -->
    <div
      v-if="hoverInfo.visible"
      class="hover-tooltip"
      :style="{ left: hoverInfo.x + 'px', top: hoverInfo.y + 'px' }"
    >
      <div class="tooltip-content">
        <div><strong>{{ hoverInfo.container.id }}</strong></div>
        <div>状态: {{ getStatusText(hoverInfo.container.status) }}</div>
        <div>位置: {{ hoverInfo.container.currentLocation }}</div>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted, onUnmounted, computed, reactive, nextTick } from 'vue'
import { ElMessage } from 'element-plus'
import { use } from 'echarts/core'
import { CanvasRenderer } from 'echarts/renderers'
import { LineChart, ScatterChart } from 'echarts/charts'
import { TitleComponent, TooltipComponent, LegendComponent, GridComponent } from 'echarts/components'
import * as echarts from 'echarts'
import { containerApi } from '@/api'
import type { Container } from '@/types'

use([
  CanvasRenderer,
  LineChart,
  ScatterChart,
  TitleComponent,
  TooltipComponent,
  LegendComponent,
  GridComponent
])

// 响应式数据
const viewMode = ref('map')
const searchKeyword = ref('')
const selectedFloor = ref('')
const selectedZone = ref('')
const autoRefresh = ref(false)
const trajectoryVisible = ref(false)
const moveVisible = ref(false)
const showTrajectory = ref(false)
const selectedContainer = ref<any>(null)

// 图表引用
const mapCanvas = ref()
const trajectoryChart = ref()

// 数据
const containerList = ref<any[]>([])
const availableLocations = ref<any[]>([])
const realtimeUpdates = ref<any[]>([])

// 定时器
let refreshTimer: NodeJS.Timeout | null = null

// 移动表单
const moveForm = reactive({
  containerId: '',
  currentLocation: '',
  targetLocation: '',
  moveType: 'manual',
  priority: 'medium',
  reason: ''
})

// 悬浮信息
const hoverInfo = reactive({
  visible: false,
  x: 0,
  y: 0,
  container: null
})

// 轨迹数据
const trajectoryData = reactive({
  totalDistance: 0,
  moveCount: 0,
  points: []
})

// 轨迹路径
const trajectoryPaths = ref<any[]>([])

// 计算属性
const filteredContainers = computed(() => {
  let containers = containerList.value
  
  if (searchKeyword.value) {
    containers = containers.filter(c => 
      c.id.toLowerCase().includes(searchKeyword.value.toLowerCase())
    )
  }
  
  if (selectedFloor.value) {
    containers = containers.filter(c => c.floor === parseInt(selectedFloor.value))
  }
  
  if (selectedZone.value) {
    containers = containers.filter(c => c.zone === selectedZone.value)
  }
  
  return containers
})

const locationStats = computed(() => {
  const total = containerList.value.length
  const zoneA = containerList.value.filter(c => c.zone === 'A').length
  const zoneB = containerList.value.filter(c => c.zone === 'B').length
  const zoneC = containerList.value.filter(c => c.zone === 'C').length
  const zoneDock = containerList.value.filter(c => c.zone === 'DOCK').length
  const inTransit = containerList.value.filter(c => c.status === 'in_transit').length
  
  return {
    total,
    zoneA,
    zoneB,
    zoneC,
    zoneDock,
    inTransit
  }
})

// 工具函数
const getStatusText = (status: string) => {
  const map: Record<string, string> = {
    empty: '空闲',
    loaded: '已装载',
    in_transit: '运输中',
    stored: '已存储'
  }
  return map[status] || status
}

const getStatusType = (status: string) => {
  const map: Record<string, string> = {
    empty: 'info',
    loaded: 'warning',
    in_transit: 'primary',
    stored: 'success'
  }
  return map[status] || 'info'
}

const getMarkerClass = (container: any) => {
  return `marker-${container.status}`
}

const getMarkerStyle = (container: any) => {
  return {
    left: container.coordinates.x + 'px',
    top: container.coordinates.y + 'px'
  }
}

const formatTime = (time: string) => {
  if (!time) return ''
  return new Date(time).toLocaleString()
}

// 事件处理
const setViewMode = (mode: string) => {
  viewMode.value = mode
}

const handleSearch = () => {
  // 搜索逻辑已在计算属性中实现
}

const handleReset = () => {
  searchKeyword.value = ''
  selectedFloor.value = ''
  selectedZone.value = ''
}

const handleFloorChange = () => {
  // 楼层变化处理
}

const handleZoneChange = () => {
  // 区域变化处理
}

const handleAutoRefresh = () => {
  autoRefresh.value = !autoRefresh.value
  if (autoRefresh.value) {
    startAutoRefresh()
  } else {
    stopAutoRefresh()
  }
}

const handleRefresh = () => {
  loadData()
  ElMessage.success('数据已刷新')
}

const handleMapClick = (event: MouseEvent) => {
  // 地图点击处理
}

const handleMarkerClick = (container: any) => {
  selectedContainer.value = container
  showTrajectory.value = false
}

const handleMarkerHover = (container: any, event: MouseEvent) => {
  hoverInfo.visible = true
  hoverInfo.x = event.clientX + 10
  hoverInfo.y = event.clientY - 10
  hoverInfo.container = container
}

const handleMarkerLeave = () => {
  hoverInfo.visible = false
}

const handleViewTrajectory = (container: any) => {
  selectedContainer.value = container
  loadTrajectoryData(container.id)
  trajectoryVisible.value = true
  showTrajectory.value = true
}

const handleLocateOnMap = (container: any) => {
  selectedContainer.value = container
  setViewMode('map')
  // 可以添加地图定位动画
}

const handleViewDetails = (container: any) => {
  selectedContainer.value = container
}

const handleMoveContainer = () => {
  if (selectedContainer.value) {
    moveForm.containerId = selectedContainer.value.id
    moveForm.currentLocation = selectedContainer.value.currentLocation
    moveForm.targetLocation = ''
    moveForm.moveType = 'manual'
    moveForm.priority = 'medium'
    moveForm.reason = ''
    moveVisible.value = true
  }
}

const handleConfirmMove = async () => {
  try {
    if (!moveForm.targetLocation) {
      ElMessage.warning('请选择目标位置')
      return
    }
    
    // 这里应该调用移动API
    ElMessage.success('移动指令已发送')
    moveVisible.value = false
    
    // 添加实时更新
    addRealtimeUpdate('move', `料箱 ${moveForm.containerId} 开始移动到 ${moveForm.targetLocation}`)
    
    // 模拟移动过程
    setTimeout(() => {
      addRealtimeUpdate('arrive', `料箱 ${moveForm.containerId} 已到达 ${moveForm.targetLocation}`)
      loadData()
    }, 3000)
  } catch (error) {
    console.error('移动料箱失败:', error)
    ElMessage.error('移动失败')
  }
}

const clearSelection = () => {
  selectedContainer.value = null
  showTrajectory.value = false
}

// 自动刷新
const startAutoRefresh = () => {
  if (refreshTimer) {
    clearInterval(refreshTimer)
  }
  
  refreshTimer = setInterval(() => {
    loadData()
    addRealtimeUpdate('update', '位置数据已更新')
  }, 10000) // 每10秒刷新一次
}

const stopAutoRefresh = () => {
  if (refreshTimer) {
    clearInterval(refreshTimer)
    refreshTimer = null
  }
}

// 轨迹图表
const drawTrajectoryChart = () => {
  if (!trajectoryChart.value) return
  
  const chart = echarts.init(trajectoryChart.value)
  
  const data = trajectoryData.points.map(point => [
    point.coordinates.x,
    point.coordinates.y
  ])
  
  const option = {
    title: {
      text: `料箱 ${selectedContainer.value?.id} 移动轨迹`,
      left: 'center'
    },
    tooltip: {
      trigger: 'item',
      formatter: (params: any) => {
        const point = trajectoryData.points[params.dataIndex]
        return `位置: ${point.location}<br/>时间: ${formatTime(point.timestamp)}<br/>停留: ${point.duration}分钟`
      }
    },
    grid: {
      left: '3%',
      right: '4%',
      bottom: '3%',
      containLabel: true
    },
    xAxis: {
      type: 'value',
      name: 'X坐标',
      min: 0,
      max: 800
    },
    yAxis: {
      type: 'value',
      name: 'Y坐标',
      min: 0,
      max: 600
    },
    series: [
      {
        name: '轨迹',
        type: 'line',
        data: data,
        lineStyle: { color: '#1890ff', width: 3 },
        symbol: 'circle',
        symbolSize: 8,
        itemStyle: { color: '#1890ff' }
      },
      {
        name: '起点',
        type: 'scatter',
        data: [data[0]],
        symbol: 'pin',
        symbolSize: 20,
        itemStyle: { color: '#52c41a' }
      },
      {
        name: '终点',
        type: 'scatter',
        data: [data[data.length - 1]],
        symbol: 'pin',
        symbolSize: 20,
        itemStyle: { color: '#ff4d4f' }
      }
    ]
  }
  
  chart.setOption(option)
}

// 实时更新
const addRealtimeUpdate = (type: string, message: string) => {
  realtimeUpdates.value.unshift({
    id: Date.now(),
    type,
    message,
    timestamp: new Date().toISOString()
  })
  
  // 限制更新数量
  if (realtimeUpdates.value.length > 20) {
    realtimeUpdates.value = realtimeUpdates.value.slice(0, 20)
  }
}

// 数据加载
const loadData = async () => {
  try {
    const response = await containerApi.getList()
    
    // 模拟位置数据
    containerList.value = response.data.list.map(container => ({
      ...container,
      zone: ['A', 'B', 'C', 'DOCK'][Math.floor(Math.random() * 4)],
      floor: Math.floor(Math.random() * 3) + 1,
      coordinates: {
        x: Math.floor(Math.random() * 700) + 50,
        y: Math.floor(Math.random() * 500) + 50
      },
      lastUpdate: new Date().toISOString()
    }))
  } catch (error) {
    console.error('加载位置数据失败:', error)
    ElMessage.error('加载数据失败')
  }
}

const loadTrajectoryData = (containerId: string) => {
  // 模拟轨迹数据
  const points = []
  const startTime = Date.now() - 24 * 60 * 60 * 1000 // 24小时前
  
  for (let i = 0; i < 8; i++) {
    points.push({
      location: `位置点${i + 1}`,
      zone: ['A', 'B', 'C', 'DOCK'][Math.floor(Math.random() * 4)],
      coordinates: {
        x: Math.floor(Math.random() * 700) + 50,
        y: Math.floor(Math.random() * 500) + 50
      },
      timestamp: new Date(startTime + i * 3 * 60 * 60 * 1000).toISOString(),
      duration: Math.floor(Math.random() * 120) + 30,
      action: i === 0 ? '开始' : i === 7 ? '结束' : '移动',
      remark: i === 4 ? '中转点' : ''
    })
  }
  
  trajectoryData.points = points
  trajectoryData.totalDistance = Math.floor(Math.random() * 500) + 200
  trajectoryData.moveCount = points.length - 1
  
  nextTick(() => {
    drawTrajectoryChart()
  })
}

const loadLocations = () => {
  // 模拟可用位置
  availableLocations.value = [
    { id: 'A001', name: 'A区-001' },
    { id: 'A002', name: 'A区-002' },
    { id: 'B001', name: 'B区-001' },
    { id: 'B002', name: 'B区-002' },
    { id: 'C001', name: 'C区-001' },
    { id: 'DOCK01', name: '装卸台-01' },
    { id: 'DOCK02', name: '装卸台-02' }
  ]
}

onMounted(() => {
  loadData()
  loadLocations()
  
  // 初始化实时更新
  addRealtimeUpdate('info', '位置追踪系统启动')
})

onUnmounted(() => {
  stopAutoRefresh()
})
</script>

<style scoped>
.location-tracking {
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

.map-container {
  position: relative;
  height: 500px;
  border: 1px solid #e8e8e8;
  border-radius: 8px;
  overflow: hidden;
}

.map-canvas {
  width: 100%;
  height: 100%;
  position: relative;
  cursor: crosshair;
}

.map-background {
  width: 100%;
  height: 100%;
  background: linear-gradient(45deg, #f5f5f5 25%, transparent 25%), 
              linear-gradient(-45deg, #f5f5f5 25%, transparent 25%), 
              linear-gradient(45deg, transparent 75%, #f5f5f5 75%), 
              linear-gradient(-45deg, transparent 75%, #f5f5f5 75%);
  background-size: 20px 20px;
  background-position: 0 0, 0 10px, 10px -10px, -10px 0px;
  position: relative;
}

.zone {
  position: absolute;
  border: 2px dashed #ccc;
  background: rgba(255, 255, 255, 0.8);
  display: flex;
  align-items: center;
  justify-content: center;
  font-weight: bold;
  color: #666;
}

.zone-a {
  top: 20px;
  left: 20px;
  width: 150px;
  height: 200px;
  border-color: #1890ff;
  color: #1890ff;
}

.zone-b {
  top: 20px;
  left: 200px;
  width: 150px;
  height: 200px;
  border-color: #52c41a;
  color: #52c41a;
}

.zone-c {
  top: 250px;
  left: 20px;
  width: 150px;
  height: 200px;
  border-color: #faad14;
  color: #faad14;
}

.zone-dock {
  top: 250px;
  left: 200px;
  width: 150px;
  height: 200px;
  border-color: #722ed1;
  color: #722ed1;
}

.container-marker {
  position: absolute;
  width: 24px;
  height: 24px;
  border-radius: 50%;
  display: flex;
  align-items: center;
  justify-content: center;
  color: white;
  font-size: 12px;
  cursor: pointer;
  transform: translate(-50%, -50%);
  transition: all 0.3s ease;
  z-index: 10;
}

.container-marker:hover {
  transform: translate(-50%, -50%) scale(1.2);
  z-index: 20;
}

.container-marker.marker-empty {
  background: #52c41a;
}

.container-marker.marker-loaded {
  background: #faad14;
}

.container-marker.marker-in_transit {
  background: #1890ff;
  animation: pulse 2s infinite;
}

.container-marker.marker-stored {
  background: #722ed1;
}

@keyframes pulse {
  0% { box-shadow: 0 0 0 0 rgba(24, 144, 255, 0.7); }
  70% { box-shadow: 0 0 0 10px rgba(24, 144, 255, 0); }
  100% { box-shadow: 0 0 0 0 rgba(24, 144, 255, 0); }
}

.marker-label {
  position: absolute;
  top: 26px;
  left: 50%;
  transform: translateX(-50%);
  background: rgba(0, 0, 0, 0.8);
  color: white;
  padding: 2px 6px;
  border-radius: 4px;
  font-size: 10px;
  white-space: nowrap;
  opacity: 0;
  transition: opacity 0.3s ease;
}

.container-marker:hover .marker-label {
  opacity: 1;
}

.trajectory-layer {
  position: absolute;
  top: 0;
  left: 0;
  width: 100%;
  height: 100%;
  pointer-events: none;
  z-index: 5;
}

.map-legend {
  position: absolute;
  bottom: 10px;
  right: 10px;
  background: rgba(255, 255, 255, 0.9);
  padding: 10px;
  border-radius: 8px;
  border: 1px solid #e8e8e8;
}

.legend-item {
  display: flex;
  align-items: center;
  margin-bottom: 5px;
  font-size: 12px;
}

.legend-marker {
  width: 12px;
  height: 12px;
  border-radius: 50%;
  margin-right: 8px;
}

.legend-marker.empty {
  background: #52c41a;
}

.legend-marker.loaded {
  background: #faad14;
}

.legend-marker.in_transit {
  background: #1890ff;
}

.legend-marker.stored {
  background: #722ed1;
}

.list-view {
  min-height: 500px;
}

.location-stats {
  padding: 0;
}

.stat-item {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 8px 0;
  border-bottom: 1px solid #f0f0f0;
}

.stat-item:last-child {
  border-bottom: none;
}

.stat-item .label {
  color: #666;
  font-size: 13px;
}

.stat-item .value {
  font-weight: 500;
  color: #333;
  font-size: 13px;
}

.container-info {
  padding: 0;
}

.action-buttons {
  margin-top: 16px;
  display: flex;
  gap: 8px;
}

.real-time-updates {
  max-height: 300px;
  overflow-y: auto;
}

.update-item {
  padding: 8px 12px;
  margin-bottom: 8px;
  border-radius: 4px;
  border-left: 4px solid #e8e8e8;
}

.update-item.move {
  background: #f0f9ff;
  border-left-color: #1890ff;
}

.update-item.arrive {
  background: #f6ffed;
  border-left-color: #52c41a;
}

.update-item.update {
  background: #fafafa;
  border-left-color: #d9d9d9;
}

.update-time {
  font-size: 12px;
  color: #999;
  margin-bottom: 4px;
}

.update-content {
  font-size: 13px;
  color: #333;
}

.trajectory-info {
  margin-bottom: 20px;
}

.trajectory-chart {
  border: 1px solid #e8e8e8;
  border-radius: 8px;
  overflow: hidden;
}

.hover-tooltip {
  position: fixed;
  background: rgba(0, 0, 0, 0.8);
  color: white;
  padding: 8px 12px;
  border-radius: 4px;
  font-size: 12px;
  z-index: 1000;
  pointer-events: none;
}

.tooltip-content div {
  margin-bottom: 2px;
}

.tooltip-content div:last-child {
  margin-bottom: 0;
}
</style> 