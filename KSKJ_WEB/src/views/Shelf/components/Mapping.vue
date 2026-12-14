<template>
  <div class="free-layout-system">
    <!-- 工具栏 -->
    <div class="toolbar">
      <div class="toolbar-left">
        <el-button type="primary" @click="addShelf" :disabled="layoutLocked">
          <el-icon><Plus /></el-icon>
          添加库位
        </el-button>
        <el-button @click="showBatchAddDialog" :disabled="layoutLocked">
          <el-icon><Plus /></el-icon>
          批量添加
        </el-button>
        <!-- 添加巷道按钮 -->
        <el-button type="success" @click="addAisle" :disabled="layoutLocked">
          <el-icon><Menu /></el-icon>
          添加巷道
        </el-button>
        <el-button @click="resetLayout" :disabled="layoutLocked">
          <el-icon><Refresh /></el-icon>
          重置布局
        </el-button>
        <el-button @click="saveLayout">
          <el-icon><Download /></el-icon>
          {{ layoutLocked ? '布局已锁定' : '保存并锁定布局' }}
        </el-button>
        <el-button @click="unlockLayout" v-if="layoutLocked">
          <el-icon><Unlock /></el-icon>
          解锁布局
        </el-button>
        <el-button @click="exportLayout">
          <el-icon><Document /></el-icon>
          导出布局
        </el-button>
        <el-button @click="importLayout">
          <el-icon><Upload /></el-icon>
          导入布局
        </el-button>
      </div>
      <div class="toolbar-right">
        <el-button @click="toggleGrid" :type="showGrid ? 'primary' : ''">
          <el-icon><Grid /></el-icon>
          {{ showGrid ? '隐藏网格' : '显示网格' }}
        </el-button>
        <span class="layout-status" :class="{ locked: layoutLocked }">
          {{ layoutLocked ? '布局已锁定' : '布局可编辑' }}
        </span>
      </div>
    </div>

    <!-- 操作区域 -->
    <div class="content-area">
      <!-- 左侧属性面板 -->
      <div class="property-panel">
        <el-card shadow="never">
          <template #header>
            <span>属性设置</span>
            <span class="panel-status" :class="{ locked: layoutLocked }">
              {{ layoutLocked ? '只读模式' : '编辑模式' }}
            </span>
          </template>
          <div class="property-form">
            <!-- 库位属性表单 -->
            <el-form label-width="80px" :model="currentShelf" v-if="currentShelf && !currentAisle" :disabled="layoutLocked">
              <el-form-item label="库位ID">
                <el-input v-model="currentShelf.id" />
              </el-form-item>
              <el-form-item label="库位名称">
                <el-input v-model="currentShelf.name" />
              </el-form-item>
              <el-form-item label="状态">
                <!-- nan_T 2026-09-23: 移除 offline，对齐 types/index.ts Shelf.status 三种状态 -->
                <el-select v-model="currentShelf.status">
                  <el-option label="可用" value="available" />
                  <el-option label="占用" value="occupied" />
                  <el-option label="维护" value="maintenance" />
                </el-select>
              </el-form-item>
              <el-form-item label="容量">
                <el-input-number v-model="currentShelf.capacity" :min="1" :max="1000" />
              </el-form-item>
              <el-form-item label="当前负载">
                <el-input-number v-model="currentShelf.currentLoad" :min="0" :max="currentShelf.capacity" />
              </el-form-item>
              <el-form-item label="位置">
                <div>X: {{ Math.round(currentShelf.x) }} Y: {{ Math.round(currentShelf.y) }}</div>
              </el-form-item>
              <el-form-item>
                <el-button type="danger" @click="removeShelf(currentShelf)" style="width: 100%;" :disabled="layoutLocked">
                  <el-icon><Delete /></el-icon>
                  删除此库位
                </el-button>
              </el-form-item>
            </el-form>
            
            <!-- 巷道属性表单 -->
            <el-form label-width="80px" :model="currentAisle" v-else-if="currentAisle" :disabled="layoutLocked">
              <el-form-item label="巷道ID">
                <el-input v-model="currentAisle.id" />
              </el-form-item>
              <el-form-item label="巷道名称">
                <el-input v-model="currentAisle.name" />
              </el-form-item>
              <el-form-item label="方向">
                <el-select v-model="currentAisle.direction" @change="updateAisleLayout">
                  <el-option label="横向" value="horizontal" />
                  <el-option label="纵向" value="vertical" />
                </el-select>
              </el-form-item>
              <el-form-item label="库位数量">
                <el-input-number v-model="currentAisle.shelfCount" :min="1" :max="20" @change="updateAisleLayout" />
              </el-form-item>
              <el-form-item label="间距">
                <el-input-number v-model="currentAisle.spacing" :min="10" :max="100" @change="updateAisleLayout" />
              </el-form-item>
              <el-form-item label="位置">
                <div>X: {{ Math.round(currentAisle.x) }} Y: {{ Math.round(currentAisle.y) }}</div>
              </el-form-item>
              <el-form-item label="尺寸">
                <div>{{ Math.round(currentAisle.width) }} × {{ Math.round(currentAisle.height) }} px</div>
              </el-form-item>
              <el-form-item>
                <el-button type="danger" @click="removeAisle(currentAisle)" style="width: 100%;" :disabled="layoutLocked">
                  <el-icon><Delete /></el-icon>
                  删除此巷道
                </el-button>
              </el-form-item>
            </el-form>
            
            <div v-else class="no-selection">
              <el-empty :description="layoutLocked ? '选择库位或巷道查看详情' : '未选择库位或巷道'" :image-size="80" />
            </div>
          </div>
        </el-card>

        <!-- 画布控制 -->
        <el-card shadow="never" style="margin-top: 20px;">
          <template #header>
            <span>画布控制</span>
          </template>
          <div class="canvas-controls">
            <el-button @click="zoomIn" :disabled="layoutLocked">
              <el-icon><ZoomIn /></el-icon>
              放大
            </el-button>
            <el-button @click="zoomOut" :disabled="layoutLocked">
              <el-icon><ZoomOut /></el-icon>
              缩小
            </el-button>
            <el-button @click="resetZoom">
              <el-icon><FullScreen /></el-icon>
              重置缩放
            </el-button>
            <div class="zoom-level">缩放: {{ (zoom * 100).toFixed(0) }}%</div>
          </div>
        </el-card>
      </div>

      <!-- 中间画布区域 -->
      <div class="canvas-container">
        <div 
          class="canvas-scroll"
          ref="scrollContainer"
          @scroll="handleScroll"
        >
          <div 
            class="layout-canvas" 
            ref="canvas"
            :class="{ 'show-grid': showGrid, 'locked': layoutLocked }"
            :style="{
              width: canvasWidth + 'px',
              height: canvasHeight + 'px',
              transform: `scale(${zoom})`,
              transformOrigin: '0 0'
            }"
            @click="clearSelection"
          >
            <!-- 网格线 -->
            <div class="grid-lines" v-if="showGrid">
              <div 
                v-for="x in gridLinesX" 
                :key="'x'+x" 
                class="grid-line vertical" 
                :style="{ left: x + 'px' }"
              ></div>
              <div 
                v-for="y in gridLinesY" 
                :key="'y'+y" 
                class="grid-line horizontal" 
                :style="{ top: y + 'px' }"
              ></div>
            </div>

            <!-- 巷道元素 -->
            <div
              v-for="aisle in aisles"
              :key="'aisle-'+aisle.id"
              class="aisle-container"
              :class="{ 'locked': layoutLocked, 'selected': currentAisle && currentAisle.id === aisle.id }"
              :style="getAisleStyle(aisle)"
              @click.stop="selectAisle(aisle)"
              @mousedown="startAisleDrag(aisle, $event)"
            >
              <div class="aisle-outline"></div>
              <div class="aisle-label">{{ aisle.id }}</div>
            </div>

            <!-- 库位元素 -->
            <div
              v-for="shelf in shelves"
              :key="shelf.id"
              class="shelf-marker"
              :class="getShelfMarkerClass(shelf)"
              :style="getShelfMarkerStyle(shelf)"
              @click.stop="selectShelf(shelf)"
              @mousedown="startDrag(shelf, $event)"
            >
              <el-icon><Grid /></el-icon>
              <span class="marker-label">{{ shelf.id }}</span>
            </div>

            <!-- 画布尺寸指示器 -->
            <div class="canvas-size-indicator">
              画布尺寸: {{ canvasWidth }} × {{ canvasHeight }} px
            </div>
          </div>
        </div>

        <!-- 滚动条位置指示 -->
        <div class="scroll-position">
          滚动位置: X {{ scrollLeft }} / Y {{ scrollTop }}
        </div>
      </div>
    </div>

    <!-- 批量添加对话框 -->
    <el-dialog v-model="batchAddDialogVisible" title="批量添加" width="600px">
      <el-tabs v-model="batchAddActiveTab">
        <el-tab-pane label="库位" name="shelves">
          <el-form :model="batchAddForm" label-width="80px">
            <el-form-item label="行数">
              <el-input-number v-model="batchAddForm.rows" :min="1" :max="20" />
            </el-form-item>
            <el-form-item label="列数">
              <el-input-number v-model="batchAddForm.cols" :min="1" :max="20" />
            </el-form-item>
            <el-form-item label="起始位置">
              <div style="display: flex; gap: 10px;">
                <el-input-number v-model="batchAddForm.startX" :min="0" :max="canvasWidth" placeholder="X坐标" />
                <el-input-number v-model="batchAddForm.startY" :min="0" :max="canvasHeight" placeholder="Y坐标" />
              </div>
            </el-form-item>
            <el-form-item label="间距">
              <div style="display: flex; gap: 10px;">
                <el-input-number v-model="batchAddForm.spacingX" :min="20" :max="200" placeholder="水平间距" />
                <el-input-number v-model="batchAddForm.spacingY" :min="20" :max="200" placeholder="垂直间距" />
              </div>
            </el-form-item>
            <el-form-item label="前缀">
              <el-input v-model="batchAddForm.prefix" placeholder="库位ID前缀" />
            </el-form-item>
          </el-form>
        </el-tab-pane>
        <el-tab-pane label="巷道" name="aisles">
          <el-form :model="batchAddAisleForm" label-width="80px">
            <el-form-item label="巷道数量">
              <el-input-number v-model="batchAddAisleForm.count" :min="1" :max="10" />
            </el-form-item>
            <el-form-item label="方向">
              <el-select v-model="batchAddAisleForm.direction">
                <el-option label="横向" value="horizontal" />
                <el-option label="纵向" value="vertical" />
              </el-select>
            </el-form-item>
            <el-form-item label="库位数量">
              <el-input-number v-model="batchAddAisleForm.shelfCount" :min="1" :max="20" />
            </el-form-item>
            <el-form-item label="间距">
              <el-input-number v-model="batchAddAisleForm.spacing" :min="10" :max="100" />
            </el-form-item>
            <el-form-item label="起始位置">
              <div style="display: flex; gap: 10px;">
                <el-input-number v-model="batchAddAisleForm.startX" :min="0" :max="canvasWidth" placeholder="X坐标" />
                <el-input-number v-model="batchAddAisleForm.startY" :min="0" :max="canvasHeight" placeholder="Y坐标" />
              </div>
            </el-form-item>
            <el-form-item label="巷道间距">
              <el-input-number v-model="batchAddAisleForm.aisleSpacing" :min="50" :max="200" />
            </el-form-item>
            <el-form-item label="前缀">
              <el-input v-model="batchAddAisleForm.prefix" placeholder="巷道ID前缀" />
            </el-form-item>
          </el-form>
        </el-tab-pane>
      </el-tabs>
      <template #footer>
        <el-button @click="batchAddDialogVisible = false">取消</el-button>
        <el-button type="primary" @click="batchAddActiveTab === 'shelves' ? batchAddShelves() : batchAddAisles()">
          确认添加
        </el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup>
import { ref, reactive, computed, onMounted, watch } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import { Menu } from '@element-plus/icons-vue'

// 响应式数据
const showGrid = ref(true)
const layoutLocked = ref(false)
const currentShelf = ref(null)
const currentAisle = ref(null)
const canvas = ref(null)
const scrollContainer = ref(null)
const isDragging = ref(false)
const dragOffset = reactive({ x: 0, y: 0 })
const zoom = ref(1)
const scrollLeft = ref(0)
const scrollTop = ref(0)
const batchAddDialogVisible = ref(false)
const batchAddActiveTab = ref('shelves')
const batchAddForm = reactive({
  rows: 3,
  cols: 4,
  startX: 100,
  startY: 100,
  spacingX: 60,
  spacingY: 60,
  prefix: 'S'
})

const batchAddAisleForm = reactive({
  count: 2,
  direction: 'horizontal',
  shelfCount: 3,
  spacing: 40,
  startX: 200,
  startY: 200,
  aisleSpacing: 100,
  prefix: 'A'
})

// 画布尺寸
const canvasWidth = ref(2000)
const canvasHeight = ref(2000)

// 库位数据
const shelves = reactive([])
// 巷道数据
const aisles = reactive([])

// 网格线计算
const gridSize = 20
const gridLinesX = computed(() => {
  const lines = []
  for (let x = 0; x <= canvasWidth.value; x += gridSize) {
    lines.push(x)
  }
  return lines
})

const gridLinesY = computed(() => {
  const lines = []
  for (let y = 0; y <= canvasHeight.value; y += gridSize) {
    lines.push(y)
  }
  return lines
})

// 工具函数
const getStatusText = (status) => {
  // nan_T 2026-09-23: 移除 offline，对齐 types/index.ts Shelf.status 三种状态
  const map = {
    available: '可用',
    occupied: '占用',
    maintenance: '维护'
  }
  return map[status] || status
}

const getShelfMarkerClass = (shelf) => {
  return `marker-${shelf.status}`
}

const getShelfMarkerStyle = (shelf) => {
  return {
    left: shelf.x + 'px',
    top: shelf.y + 'px'
  }
}

// 生成随机ID
const generateId = () => {
  return 'S' + Math.random().toString(36).substr(2, 6).toUpperCase()
}

const generateAisleId = () => {
  return 'A' + Math.random().toString(36).substr(2, 6).toUpperCase()
}

// 添加库位
const addShelf = () => {
  if (layoutLocked.value) return
  
  const newShelf = {
    id: generateId(),
    name: '新库位',
    status: 'available',
    capacity: 100,
    currentLoad: 0,
    x: 100,
    y: 100
  }
  shelves.push(newShelf)
  selectShelf(newShelf)
  ElMessage.success(`已添加库位 ${newShelf.id}`)
}

// 添加巷道
const addAisle = () => {
  if (layoutLocked.value) return
  
  const newAisle = {
    id: generateAisleId(),
    name: '新巷道',
    direction: 'horizontal',
    shelfCount: 3,
    spacing: 40,
    x: 200,
    y: 200,
    width: 200,
    height: 60,
    shelves: []
  }
  
  // 生成巷道内的库位
  updateAisleShelves(newAisle)
  aisles.push(newAisle)
  selectAisle(newAisle)
  ElMessage.success(`已添加巷道 ${newAisle.id}`)
}

// 更新巷道布局
const updateAisleLayout = () => {
  if (!currentAisle.value) return
  
  const aisle = currentAisle.value
  // 根据方向和库位数量计算巷道尺寸
  if (aisle.direction === 'horizontal') {
    aisle.width = aisle.shelfCount * 40 + (aisle.shelfCount - 1) * aisle.spacing
    aisle.height = 60
  } else {
    aisle.width = 60
    aisle.height = aisle.shelfCount * 40 + (aisle.shelfCount - 1) * aisle.spacing
  }
  
  // 更新巷道内的库位
  updateAisleShelves(aisle)
}

// 更新巷道内的库位
const updateAisleShelves = (aisle) => {
  // 移除旧的库位
  aisle.shelves.forEach(shelf => {
    const index = shelves.findIndex(s => s.id === shelf.id)
    if (index !== -1) {
      shelves.splice(index, 1)
    }
  })
  
  // 生成新的库位
  aisle.shelves = []
  for (let i = 0; i < aisle.shelfCount; i++) {
    let shelfX, shelfY
    
    if (aisle.direction === 'horizontal') {
      shelfX = aisle.x + i * (40 + aisle.spacing)
      shelfY = aisle.y
    } else {
      shelfX = aisle.x
      shelfY = aisle.y + i * (40 + aisle.spacing)
    }
    
    const newShelf = {
      id: `${aisle.id}-${i + 1}`,
      name: `${aisle.id}-${i + 1}`,
      status: 'available',
      capacity: 100,
      currentLoad: 0,
      x: shelfX,
      y: shelfY,
      parentAisle: aisle.id
    }
    
    aisle.shelves.push(newShelf)
    shelves.push(newShelf)
  }
}

// 批量添加库位
const showBatchAddDialog = () => {
  if (layoutLocked.value) return
  batchAddDialogVisible.value = true
}

const batchAddShelves = () => {
  const { rows, cols, startX, startY, spacingX, spacingY, prefix } = batchAddForm
  
  for (let row = 0; row < rows; row++) {
    for (let col = 0; col < cols; col++) {
      const x = startX + col * spacingX
      const y = startY + row * spacingY
      
      // 确保位置在画布内
      if (x >= 0 && x <= canvasWidth.value && y >= 0 && y <= canvasHeight.value) {
        const newShelf = {
          id: `${prefix}${row * cols + col + 1}`,
          name: `${prefix}${row * cols + col + 1}`,
          status: 'available',
          capacity: 100,
          currentLoad: 0,
          x: x,
          y: y
        }
        shelves.push(newShelf)
      }
    }
  }
  
  batchAddDialogVisible.value = false
  ElMessage.success(`已批量添加 ${rows * cols} 个库位`)
}

// 批量添加巷道
const batchAddAisles = () => {
  const { count, direction, shelfCount, spacing, startX, startY, aisleSpacing, prefix } = batchAddAisleForm
  
  for (let i = 0; i < count; i++) {
    let aisleX, aisleY
    
    if (direction === 'horizontal') {
      aisleX = startX
      aisleY = startY + i * aisleSpacing
    } else {
      aisleX = startX + i * aisleSpacing
      aisleY = startY
    }
    
    // 计算巷道尺寸
    let aisleWidth, aisleHeight
    if (direction === 'horizontal') {
      aisleWidth = shelfCount * 40 + (shelfCount - 1) * spacing
      aisleHeight = 60
    } else {
      aisleWidth = 60
      aisleHeight = shelfCount * 40 + (shelfCount - 1) * spacing
    }
    
    // 确保位置在画布内
    if (aisleX >= 0 && aisleX <= canvasWidth.value - aisleWidth && 
        aisleY >= 0 && aisleY <= canvasHeight.value - aisleHeight) {
      
      const newAisle = {
        id: `${prefix}${i + 1}`,
        name: `${prefix}${i + 1}`,
        direction: direction,
        shelfCount: shelfCount,
        spacing: spacing,
        x: aisleX,
        y: aisleY,
        width: aisleWidth,
        height: aisleHeight,
        shelves: []
      }
      
      // 生成巷道内的库位
      updateAisleShelves(newAisle)
      aisles.push(newAisle)
    }
  }
  
  batchAddDialogVisible.value = false
  ElMessage.success(`已批量添加 ${count} 个巷道`)
}

// 选择库位
const selectShelf = (shelf) => {
  currentShelf.value = shelf
  currentAisle.value = null
}

// 选择巷道
const selectAisle = (aisle) => {
  currentAisle.value = aisle
  currentShelf.value = null
}

// 清除选择
const clearSelection = () => {
  currentShelf.value = null
  currentAisle.value = null
}

// 删除库位
const removeShelf = (shelf) => {
  if (layoutLocked.value) return
  
  ElMessageBox.confirm(
    `确定要删除库位 "${shelf.id}" 吗？此操作不可恢复。`,
    '确认删除',
    {
      confirmButtonText: '确定',
      cancelButtonText: '取消',
      type: 'warning'
    }
  ).then(() => {
    const index = shelves.findIndex(s => s.id === shelf.id)
    if (index !== -1) {
      // 如果库位属于某个巷道，也从巷道中移除
      if (shelf.parentAisle) {
        const parentAisle = aisles.find(a => a.id === shelf.parentAisle)
        if (parentAisle) {
          const shelfIndex = parentAisle.shelves.findIndex(s => s.id === shelf.id)
          if (shelfIndex !== -1) {
            parentAisle.shelves.splice(shelfIndex, 1)
          }
        }
      }
      
      shelves.splice(index, 1)
      ElMessage.success('库位已删除')
      if (currentShelf.value && currentShelf.value.id === shelf.id) {
        currentShelf.value = null
      }
    }
  }).catch(() => {
    // 取消删除
  })
}

// 删除巷道
const removeAisle = (aisle) => {
  if (layoutLocked.value) return
  
  ElMessageBox.confirm(
    `确定要删除巷道 "${aisle.id}" 及其所有库位吗？此操作不可恢复。`,
    '确认删除',
    {
      confirmButtonText: '确定',
      cancelButtonText: '取消',
      type: 'warning'
    }
  ).then(() => {
    // 删除巷道内的所有库位
    aisle.shelves.forEach(shelf => {
      const index = shelves.findIndex(s => s.id === shelf.id)
      if (index !== -1) {
        shelves.splice(index, 1)
      }
    })
    
    // 删除巷道
    const index = aisles.findIndex(a => a.id === aisle.id)
    if (index !== -1) {
      aisles.splice(index, 1)
    }
    
    ElMessage.success('巷道已删除')
    if (currentAisle.value && currentAisle.value.id === aisle.id) {
      currentAisle.value = null
    }
  }).catch(() => {
    // 取消删除
  })
}

// 开始拖拽
const startDrag = (shelf, event) => {
  if (layoutLocked.value) return
  
  isDragging.value = true
  selectShelf(shelf)
  
  const rect = event.target.getBoundingClientRect()
  dragOffset.x = event.clientX - rect.left
  dragOffset.y = event.clientY - rect.top
  
  document.addEventListener('mousemove', handleDrag)
  document.addEventListener('mouseup', stopDrag)
  event.preventDefault()
}

// 开始拖拽巷道
const startAisleDrag = (aisle, event) => {
  if (layoutLocked.value) return
  
  isDragging.value = true
  selectAisle(aisle)
  
  const rect = event.target.getBoundingClientRect()
  dragOffset.x = event.clientX - rect.left
  dragOffset.y = event.clientY - rect.top
  
  document.addEventListener('mousemove', handleAisleDrag)
  document.addEventListener('mouseup', stopAisleDrag)
  event.preventDefault()
}

// 处理拖拽
const handleDrag = (event) => {
  if (!isDragging.value || !currentShelf.value || layoutLocked.value) return
  
  const canvasRect = canvas.value.getBoundingClientRect()
  let newX = (event.clientX - canvasRect.left - dragOffset.x) / zoom.value
  let newY = (event.clientY - canvasRect.top - dragOffset.y) / zoom.value
  
  if (showGrid.value) {
    newX = Math.round(newX / gridSize) * gridSize
    newY = Math.round(newY / gridSize) * gridSize
  }
  
  newX = Math.max(0, Math.min(canvasWidth.value - 20, newX))
  newY = Math.max(0, Math.min(canvasHeight.value - 20, newY))
  
  currentShelf.value.x = newX
  currentShelf.value.y = newY
}

// 处理巷道拖拽
const handleAisleDrag = (event) => {
  if (!isDragging.value || !currentAisle.value || layoutLocked.value) return
  
  const canvasRect = canvas.value.getBoundingClientRect()
  let newX = (event.clientX - canvasRect.left - dragOffset.x) / zoom.value
  let newY = (event.clientY - canvasRect.top - dragOffset.y) / zoom.value
  
  if (showGrid.value) {
    newX = Math.round(newX / gridSize) * gridSize
    newY = Math.round(newY / gridSize) * gridSize
  }
  
  // 确保巷道在画布内
  newX = Math.max(0, Math.min(canvasWidth.value - currentAisle.value.width, newX))
  newY = Math.max(0, Math.min(canvasHeight.value - currentAisle.value.height, newY))
  
  // 更新巷道位置
  const deltaX = newX - currentAisle.value.x
  const deltaY = newY - currentAisle.value.y
  currentAisle.value.x = newX
  currentAisle.value.y = newY
  
  // 更新巷道内所有库位的位置
  currentAisle.value.shelves.forEach(shelf => {
    shelf.x += deltaX
    shelf.y += deltaY
  })
}

// 停止拖拽
const stopDrag = () => {
  isDragging.value = false
  document.removeEventListener('mousemove', handleDrag)
  document.removeEventListener('mouseup', stopDrag)
}

// 停止巷道拖拽
const stopAisleDrag = () => {
  isDragging.value = false
  document.removeEventListener('mousemove', handleAisleDrag)
  document.removeEventListener('mouseup', stopAisleDrag)
}

// 获取巷道样式
const getAisleStyle = (aisle) => {
  return {
    left: aisle.x + 'px',
    top: aisle.y + 'px',
    width: aisle.width + 'px',
    height: aisle.height + 'px'
  }
}

// 切换网格显示
const toggleGrid = () => {
  showGrid.value = !showGrid.value
}

// 缩放控制
const zoomIn = () => {
  if (layoutLocked.value) return
  zoom.value = Math.min(2, zoom.value + 0.1)
}

const zoomOut = () => {
  if (layoutLocked.value) return
  zoom.value = Math.max(0.5, zoom.value - 0.1)
}

const resetZoom = () => {
  zoom.value = 1
  if (scrollContainer.value) {
    scrollContainer.value.scrollLeft = 0
    scrollContainer.value.scrollTop = 0
  }
}

// 滚动处理
const handleScroll = () => {
  if (scrollContainer.value) {
    scrollLeft.value = scrollContainer.value.scrollLeft
    scrollTop.value = scrollContainer.value.scrollTop
  }
}

// 保存并锁定布局
const saveLayout = () => {
  const layoutData = {
    timestamp: new Date().toISOString(),
    canvasWidth: canvasWidth.value,
    canvasHeight: canvasHeight.value,
    shelves: shelves.map(shelf => ({
      id: shelf.id,
      name: shelf.name,
      status: shelf.status,
      capacity: shelf.capacity,
      currentLoad: shelf.currentLoad,
      x: shelf.x,
      y: shelf.y,
      parentAisle: shelf.parentAisle
    })),
    aisles: aisles.map(aisle => ({
      id: aisle.id,
      name: aisle.name,
      direction: aisle.direction,
      shelfCount: aisle.shelfCount,
      spacing: aisle.spacing,
      x: aisle.x,
      y: aisle.y,
      width: aisle.width,
      height: aisle.height
    }))
  }
  
  // 保存到localStorage
  localStorage.setItem('warehouseLayout', JSON.stringify(layoutData))
  localStorage.setItem('layoutLocked', 'true')
  
  layoutLocked.value = true
  console.log('保存布局数据:', layoutData)
  ElMessage.success('布局已保存并锁定')
}

// 解锁布局
const unlockLayout = () => {
  ElMessageBox.confirm(
    '确定要解锁布局吗？解锁后可以继续编辑。',
    '确认解锁',
    {
      confirmButtonText: '确定',
      cancelButtonText: '取消',
      type: 'warning'
    }
  ).then(() => {
    localStorage.setItem('layoutLocked', 'false')
    layoutLocked.value = false
    ElMessage.success('布局已解锁')
  }).catch(() => {
    // 取消解锁
  })
}

// 重置布局
const resetLayout = () => {
  if (layoutLocked.value) return
  
  ElMessageBox.confirm(
    '确定要重置所有库位和巷道布局吗？此操作不可恢复。',
    '确认重置',
    {
      confirmButtonText: '确定',
      cancelButtonText: '取消',
      type: 'warning'
    }
  ).then(() => {
    shelves.splice(0, shelves.length)
    aisles.splice(0, aisles.length)
    currentShelf.value = null
    currentAisle.value = null
    zoom.value = 1
    if (scrollContainer.value) {
      scrollContainer.value.scrollLeft = 0
      scrollContainer.value.scrollTop = 0
    }
    // 清除本地存储
    localStorage.removeItem('warehouseLayout')
    localStorage.removeItem('layoutLocked')
    ElMessage.success('布局已重置')
  }).catch(() => {
    // 取消重置
  })
}

// 导出布局
const exportLayout = () => {
  const layoutData = {
    timestamp: new Date().toISOString(),
    canvasWidth: canvasWidth.value,
    canvasHeight: canvasHeight.value,
    shelves: shelves.map(shelf => ({
      id: shelf.id,
      name: shelf.name,
      status: shelf.status,
      capacity: shelf.capacity,
      currentLoad: shelf.currentLoad,
      x: shelf.x,
      y: shelf.y,
      parentAisle: shelf.parentAisle
    })),
    aisles: aisles.map(aisle => ({
      id: aisle.id,
      name: aisle.name,
      direction: aisle.direction,
      shelfCount: aisle.shelfCount,
      spacing: aisle.spacing,
      x: aisle.x,
      y: aisle.y,
      width: aisle.width,
      height: aisle.height
    }))
  }
  
  const dataStr = JSON.stringify(layoutData, null, 2)
  const dataUri = 'data:application/json;charset=utf-8,'+ encodeURIComponent(dataStr)
  
  const exportFileDefaultName = `warehouse-layout-${new Date().toISOString().slice(0,10)}.json`
  
  const linkElement = document.createElement('a')
  linkElement.setAttribute('href', dataUri)
  linkElement.setAttribute('download', exportFileDefaultName)
  linkElement.click()
  
  ElMessage.success('布局已导出')
}

// 导入布局
const importLayout = () => {
  if (layoutLocked.value) {
    ElMessage.warning('请先解锁布局再进行导入')
    return
  }
  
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
        
        // 清除现有数据
        shelves.splice(0, shelves.length)
        aisles.splice(0, aisles.length)
        
        // 先加载巷道
        if (layoutData.aisles && Array.isArray(layoutData.aisles)) {
          layoutData.aisles.forEach(aisleData => {
            const aisle = { ...aisleData, shelves: [] }
            aisles.push(aisle)
          })
        }
        
        // 加载库位
        layoutData.shelves.forEach(shelfData => {
          const shelf = { ...shelfData }
          shelves.push(shelf)
          
          // 如果库位属于某个巷道，将其添加到巷道的shelves数组中
          if (shelf.parentAisle) {
            const parentAisle = aisles.find(a => a.id === shelf.parentAisle)
            if (parentAisle) {
              parentAisle.shelves.push(shelf)
            }
          }
        })
        
        // 更新画布尺寸
        if (layoutData.canvasWidth) canvasWidth.value = layoutData.canvasWidth
        if (layoutData.canvasHeight) canvasHeight.value = layoutData.canvasHeight
        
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

// 加载保存的布局
const loadSavedLayout = () => {
  try {
    const savedLayoutLocked = localStorage.getItem('layoutLocked')
    if (savedLayoutLocked) {
      layoutLocked.value = savedLayoutLocked === 'true'
    }
    
    const savedLayout = localStorage.getItem('warehouseLayout')
    if (savedLayout) {
      const layoutData = JSON.parse(savedLayout)
      
      // 清除现有数据
      shelves.splice(0, shelves.length)
      aisles.splice(0, aisles.length)
      
      // 先加载巷道
      if (layoutData.aisles && Array.isArray(layoutData.aisles)) {
        layoutData.aisles.forEach(aisleData => {
          const aisle = { ...aisleData, shelves: [] }
          aisles.push(aisle)
        })
      }
      
      // 加载库位
      if (layoutData.shelves && Array.isArray(layoutData.shelves)) {
        layoutData.shelves.forEach(shelfData => {
          const shelf = { ...shelfData }
          shelves.push(shelf)
          
          // 如果库位属于某个巷道，将其添加到巷道的shelves数组中
          if (shelf.parentAisle) {
            const parentAisle = aisles.find(a => a.id === shelf.parentAisle)
            if (parentAisle) {
              parentAisle.shelves.push(shelf)
            }
          }
        })
      }
      
      // 更新画布尺寸
      if (layoutData.canvasWidth) canvasWidth.value = layoutData.canvasWidth
      if (layoutData.canvasHeight) canvasHeight.value = layoutData.canvasHeight
      
      ElMessage.success('已加载保存的布局')
    }
  } catch (error) {
    console.error('加载保存的布局失败:', error)
    ElMessage.error('加载保存的布局失败')
  }
}

// 初始化一些示例数据
onMounted(() => {
  // 尝试加载保存的布局
  loadSavedLayout()
  
  // 如果没有保存的布局，添加几个示例库位
  if (shelves.length === 0) {
    setTimeout(() => {
      for (let i = 0; i < 8; i++) {
        addShelf()
      }
    }, 100)
  }
})

// 监听布局变化并自动保存（在未锁定状态下）
watch(shelves, (newShelves) => {
  if (!layoutLocked.value) {
    const layoutData = {
      timestamp: new Date().toISOString(),
      canvasWidth: canvasWidth.value,
      canvasHeight: canvasHeight.value,
      shelves: newShelves.map(shelf => ({ ...shelf })),
      aisles: aisles.map(aisle => ({
        id: aisle.id,
        name: aisle.name,
        direction: aisle.direction,
        shelfCount: aisle.shelfCount,
        spacing: aisle.spacing,
        x: aisle.x,
        y: aisle.y,
        width: aisle.width,
        height: aisle.height
      }))
    }
    localStorage.setItem('warehouseLayout', JSON.stringify(layoutData))
  }
}, { deep: true })

// 监听巷道变化
watch(aisles, (newAisles) => {
  if (!layoutLocked.value) {
    const layoutData = {
      timestamp: new Date().toISOString(),
      canvasWidth: canvasWidth.value,
      canvasHeight: canvasHeight.value,
      shelves: shelves.map(shelf => ({ ...shelf })),
      aisles: newAisles.map(aisle => ({
        id: aisle.id,
        name: aisle.name,
        direction: aisle.direction,
        shelfCount: aisle.shelfCount,
        spacing: aisle.spacing,
        x: aisle.x,
        y: aisle.y,
        width: aisle.width,
        height: aisle.height
      }))
    }
    localStorage.setItem('warehouseLayout', JSON.stringify(layoutData))
  }
}, { deep: true })
</script>

<style scoped>
.free-layout-system {
  height: 100vh;
  display: flex;
  flex-direction: column;
  padding: 20px;
  background: #f5f7fa;
}

.toolbar {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 16px;
  background: #fff;
  border-radius: 8px;
  margin-bottom: 20px;
  box-shadow: 0 1px 4px rgba(0, 0, 0, 0.1);
}

.toolbar-left, .toolbar-right {
  display: flex;
  align-items: center;
  gap: 12px;
}

.layout-status {
  padding: 4px 8px;
  border-radius: 4px;
  font-size: 12px;
  font-weight: 500;
}

.layout-status.locked {
  background: #f56c6c;
  color: white;
}

.layout-status:not(.locked) {
  background: #67c23a;
  color: white;
}

.content-area {
  flex: 1;
  display: flex;
  gap: 20px;
  overflow: hidden;
}

.property-panel {
  width: 320px;
  flex-shrink: 0;
}

.panel-status {
  font-size: 12px;
  padding: 2px 6px;
  border-radius: 3px;
  margin-left: 8px;
}

.panel-status.locked {
  background: #fef0f0;
  color: #f56c6c;
}

.panel-status:not(.locked) {
  background: #f0f9eb;
  color: #67c23a;
}

.canvas-container {
  flex: 1;
  display: flex;
  flex-direction: column;
  background: #fff;
  border-radius: 8px;
  overflow: hidden;
  box-shadow: 0 1px 4px rgba(0, 0, 0, 0.1);
}

.canvas-scroll {
  flex: 1;
  overflow: auto;
  position: relative;
}

.layout-canvas {
  position: relative;
  background: #fafafa;
  min-width: 100%;
  min-height: 100%;
}

.layout-canvas.show-grid {
  background: linear-gradient(45deg, #f5f5f5 25%, transparent 25%), 
              linear-gradient(-45deg, #f5f5f5 25%, transparent 25%), 
              linear-gradient(45deg, transparent 75%, #f5f5f5 75%), 
              linear-gradient(-45deg, transparent 75%, #f5f5f5 75%);
  background-size: 20px 20px;
  background-position: 0 0, 0 10px, 10px -10px, -10px 0px;
}

.layout-canvas.locked {
  cursor: not-allowed;
}

.grid-lines {
  position: absolute;
  top: 0;
  left: 0;
  right: 0;
  bottom: 0;
  pointer-events: none;
}

.grid-line {
  position: absolute;
  background: rgba(0, 0, 0, 0.05);
}

.grid-line.vertical {
  width: 1px;
  height: 100%;
}

.grid-line.horizontal {
  height: 1px;
  width: 100%;
}

/* 巷道样式 */
.aisle-container {
  position: absolute;
  border: 2px dashed #409EFF;
  background-color: rgba(64, 158, 255, 0.1);
  border-radius: 6px;
  cursor: move;
  z-index: 5;
  transform: translate(0, 0);
}

.aisle-container.locked {
  cursor: default;
}

.aisle-container:hover {
  background-color: rgba(64, 158, 255, 0.2);
}

.aisle-container.selected {
  border: 2px solid #409EFF;
  background-color: rgba(64, 158, 255, 0.2);
}

.aisle-outline {
  position: absolute;
  top: 0;
  left: 0;
  right: 0;
  bottom: 0;
  pointer-events: none;
}

.aisle-label {
  position: absolute;
  top: -25px;
  left: 0;
  background: #409EFF;
  color: white;
  padding: 2px 6px;
  border-radius: 3px;
  font-size: 12px;
  white-space: nowrap;
}

/* 库位样式 */
.shelf-marker {
  position: absolute;
  width: 20px;
  height: 20px;
  border-radius: 4px;
  display: flex;
  align-items: center;
  justify-content: center;
  color: white;
  font-size: 10px;
  cursor: move;
  transform: translate(-50%, -50%);
  transition: all 0.3s ease;
  z-index: 10;
}

.layout-canvas.locked .shelf-marker {
  cursor: default;
}

.shelf-marker:hover {
  transform: translate(-50%, -50%) scale(1.2);
  z-index: 20;
}

.shelf-marker.marker-available {
  background: #52c41a;
}

.shelf-marker.marker-occupied {
  background: #faad14;
}

.shelf-marker.marker-maintenance {
  background: #f56c6c;
}

/* nan_T 2026-09-23: 移除 .marker-offline（对齐 Shelf.status 三种状态） */

.marker-label {
  position: absolute;
  top: 22px;
  left: 50%;
  transform: translateX(-50%);
  background: rgba(0, 0, 0, 0.8);
  color: white;
  padding: 2px 4px;
  border-radius: 2px;
  font-size: 8px;
  white-space: nowrap;
  opacity: 0;
  transition: opacity 0.3s ease;
}

.shelf-marker:hover .marker-label {
  opacity: 1;
}

.canvas-controls {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.zoom-level {
  width: 100%;
  text-align: center;
  font-size: 12px;
  color: #666;
  margin-top: 8px;
}

.canvas-size-indicator {
  position: absolute;
  bottom: 10px;
  right: 10px;
  background: rgba(0, 0, 0, 0.7);
  color: white;
  padding: 4px 8px;
  border-radius: 4px;
  font-size: 11px;
}

.scroll-position {
  padding: 8px;
  background: #f5f5f5;
  border-top: 1px solid #e8e8e8;
  font-size: 12px;
  color: #666;
  text-align: center;
}

.property-form {
  padding: 10px 0;
}

.no-selection {
  padding: 40px 0;
  text-align: center;
  color: #999;
}
</style>