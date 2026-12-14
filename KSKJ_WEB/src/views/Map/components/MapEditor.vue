<template>
  <div class="map-editor">
    <!-- 工具栏 -->
    <div class="toolbar">
      <div class="toolbar-left">
        <el-button-group>
          <el-button :type="editMode === 'select' ? 'primary' : ''" @click="setEditMode('select')">
            <el-icon><Pointer /></el-icon>
            选择
          </el-button>
          <el-button :type="editMode === 'agv' ? 'primary' : ''" @click="setEditMode('agv')">
            <el-icon><Van /></el-icon>
            AGV点
          </el-button>
          <el-button :type="editMode === 'charging' ? 'primary' : ''" @click="setEditMode('charging')">
            <el-icon><Lightning /></el-icon>
            充电桩
          </el-button>
          <el-button :type="editMode === 'shelf' ? 'primary' : ''" @click="setEditMode('shelf')">
            <el-icon><Grid /></el-icon>
            货架
          </el-button>
          <el-button :type="editMode === 'path' ? 'primary' : ''" @click="setEditMode('path')">
            <el-icon><Guide /></el-icon>
            路径
          </el-button>
          <el-button :type="editMode === 'area' ? 'primary' : ''" @click="setEditMode('area')">
            <el-icon><Crop /></el-icon>
            区域
          </el-button>
        </el-button-group>
        <el-divider direction="vertical" />
        <el-select v-model="selectedFloor" placeholder="选择楼层" style="width: 120px;" @change="handleFloorChange">
          <el-option label="1楼" value="1" />
          <el-option label="2楼" value="2" />
          <el-option label="3楼" value="3" />
        </el-select>
      </div>
      <div class="toolbar-right">
        <el-button @click="handleUndo" :disabled="!canUndo">
          <el-icon><RefreshLeft /></el-icon>
          撤销
        </el-button>
        <el-button @click="handleRedo" :disabled="!canRedo">
          <el-icon><RefreshRight /></el-icon>
          重做
        </el-button>
        <el-button @click="handleClear">
          <el-icon><Delete /></el-icon>
          清空
        </el-button>
        <el-button type="primary" @click="handleSave">
          <el-icon><Check /></el-icon>
          保存
        </el-button>
      </div>
    </div>

    <!-- 属性面板 -->
    <div class="property-panel" v-if="selectedElement">
      <el-card>
        <template #header>
          <span>属性编辑</span>
          <el-button type="text" @click="selectedElement = null" style="float: right;">
            <el-icon><Close /></el-icon>
          </el-button>
        </template>
        <el-form :model="selectedElement" label-width="80px" size="small">
          <el-form-item label="ID">
            <el-input v-model="selectedElement.id" disabled />
          </el-form-item>
          <el-form-item label="名称">
            <el-input v-model="selectedElement.name" />
          </el-form-item>
          <el-form-item label="类型">
            <el-input v-model="selectedElement.type" disabled />
          </el-form-item>
          <el-form-item label="X坐标">
            <el-input-number v-model="selectedElement.x" :step="10" />
          </el-form-item>
          <el-form-item label="Y坐标">
            <el-input-number v-model="selectedElement.y" :step="10" />
          </el-form-item>
          <el-form-item label="楼层">
            <el-input-number v-model="selectedElement.floor" :min="1" :max="10" />
          </el-form-item>
          <el-form-item v-if="selectedElement.type === 'agv'" label="角度">
            <el-input-number v-model="selectedElement.angle" :min="0" :max="360" />
          </el-form-item>
          <el-form-item>
            <el-button type="primary" @click="updateElement">更新</el-button>
            <el-button type="danger" @click="deleteElement">删除</el-button>
          </el-form-item>
        </el-form>
      </el-card>
    </div>

    <!-- 地图编辑区域 -->
    <div class="editor-container">
      <div class="editor-canvas" ref="editorCanvas" @click="handleCanvasClick" @mousemove="handleMouseMove">
        <!-- 网格背景 -->
        <div class="grid-background"></div>
        
        <!-- 地图元素 -->
        <div
          v-for="element in mapElements"
          :key="element.id"
          class="map-element"
          :class="[element.type, { selected: selectedElement?.id === element.id }]"
          :style="getElementStyle(element)"
          @click.stop="selectElement(element)"
          @mousedown="startDrag(element, $event)"
        >
          <el-icon v-if="element.type === 'agv'"><Van /></el-icon>
          <el-icon v-else-if="element.type === 'charging'"><Lightning /></el-icon>
          <el-icon v-else-if="element.type === 'shelf'"><Grid /></el-icon>
          <el-icon v-else-if="element.type === 'area'"><Crop /></el-icon>
          <div class="element-label">{{ element.name }}</div>
        </div>

        <!-- 路径线条 -->
        <svg class="path-svg" :width="canvasWidth" :height="canvasHeight">
          <path
            v-for="path in pathElements"
            :key="path.id"
            :d="path.d"
            class="path-line"
            :class="{ selected: selectedElement?.id === path.id }"
            @click.stop="selectElement(path)"
          />
        </svg>

        <!-- 绘制中的路径 -->
        <svg v-if="drawingPath" class="drawing-svg" :width="canvasWidth" :height="canvasHeight">
          <path :d="drawingPath.d" class="drawing-path" />
        </svg>

        <!-- 坐标显示 -->
        <div class="coordinate-display" v-if="mousePosition">
          坐标: ({{ mousePosition.x }}, {{ mousePosition.y }})
        </div>
      </div>
    </div>

    <!-- 元素列表 -->
    <div class="element-list">
      <el-card>
        <template #header>
          <span>地图元素</span>
          <el-button type="text" @click="refreshElements" style="float: right;">
            <el-icon><Refresh /></el-icon>
          </el-button>
        </template>
        <el-table :data="mapElements" size="small" height="300">
          <el-table-column prop="id" label="ID" width="80" />
          <el-table-column prop="name" label="名称" width="100" />
          <el-table-column prop="type" label="类型" width="80">
            <template #default="{ row }">
              <el-tag size="small">{{ getTypeText(row.type) }}</el-tag>
            </template>
          </el-table-column>
          <el-table-column prop="x" label="X" width="60" />
          <el-table-column prop="y" label="Y" width="60" />
          <el-table-column label="操作" width="100">
            <template #default="{ row }">
              <el-button type="text" size="small" @click="selectElement(row)">选择</el-button>
              <el-button type="text" size="small" @click="deleteElementById(row.id)">删除</el-button>
            </template>
          </el-table-column>
        </el-table>
      </el-card>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted, computed } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'

interface MapElement {
  id: string
  name: string
  type: 'agv' | 'charging' | 'shelf' | 'area' | 'path'
  x: number
  y: number
  floor: number
  angle?: number
  width?: number
  height?: number
}

interface PathElement extends MapElement {
  type: 'path'
  d: string
  points: { x: number, y: number }[]
}

// 响应式数据
const editorCanvas = ref()
const editMode = ref('select')
const selectedFloor = ref('1')
const selectedElement = ref<MapElement | null>(null)
const mapElements = ref<MapElement[]>([])
const pathElements = ref<PathElement[]>([])
const mousePosition = ref<{x: number, y: number} | null>(null)
const drawingPath = ref<PathElement | null>(null)
const isDragging = ref(false)
const dragOffset = ref({ x: 0, y: 0 })

// 历史记录
const history = ref<any[]>([])
const historyIndex = ref(-1)

// 画布配置
const canvasWidth = 1000
const canvasHeight = 600

// 计算属性
const canUndo = computed(() => historyIndex.value > 0)
const canRedo = computed(() => historyIndex.value < history.value.length - 1)

// 工具函数
const getTypeText = (type: string) => {
  const map: Record<string, string> = {
    agv: 'AGV点',
    charging: '充电桩',
    shelf: '货架',
    area: '区域',
    path: '路径'
  }
  return map[type] || type
}

const getElementStyle = (element: MapElement) => {
  const style: any = {
    left: `${element.x}px`,
    top: `${element.y}px`
  }
  
  if (element.angle !== undefined) {
    style.transform = `rotate(${element.angle}deg)`
  }
  
  if (element.width && element.height) {
    style.width = `${element.width}px`
    style.height = `${element.height}px`
  }
  
  return style
}

const generateId = (type: string) => {
  const timestamp = Date.now()
  const random = Math.floor(Math.random() * 1000)
  return `${type}_${timestamp}_${random}`
}

// 编辑模式
const setEditMode = (mode: string) => {
  editMode.value = mode
  selectedElement.value = null
  drawingPath.value = null
}

// 历史记录管理
const saveToHistory = () => {
  const state = {
    mapElements: JSON.parse(JSON.stringify(mapElements.value)),
    pathElements: JSON.parse(JSON.stringify(pathElements.value))
  }
  
  // 删除当前位置之后的历史记录
  history.value = history.value.slice(0, historyIndex.value + 1)
  history.value.push(state)
  historyIndex.value = history.value.length - 1
  
  // 限制历史记录数量
  if (history.value.length > 50) {
    history.value.shift()
    historyIndex.value--
  }
}

const handleUndo = () => {
  if (canUndo.value) {
    historyIndex.value--
    const state = history.value[historyIndex.value]
    mapElements.value = JSON.parse(JSON.stringify(state.mapElements))
    pathElements.value = JSON.parse(JSON.stringify(state.pathElements))
  }
}

const handleRedo = () => {
  if (canRedo.value) {
    historyIndex.value++
    const state = history.value[historyIndex.value]
    mapElements.value = JSON.parse(JSON.stringify(state.mapElements))
    pathElements.value = JSON.parse(JSON.stringify(state.pathElements))
  }
}

// 事件处理
const handleCanvasClick = (event: MouseEvent) => {
  const rect = editorCanvas.value.getBoundingClientRect()
  const x = Math.round(event.clientX - rect.left)
  const y = Math.round(event.clientY - rect.top)
  
  mousePosition.value = { x, y }
  
  if (editMode.value === 'select') {
    selectedElement.value = null
  } else if (editMode.value === 'path') {
    handlePathDrawing(x, y)
  } else if (editMode.value !== 'select') {
    createElement(x, y)
  }
}

const handleMouseMove = (event: MouseEvent) => {
  const rect = editorCanvas.value.getBoundingClientRect()
  const x = Math.round(event.clientX - rect.left)
  const y = Math.round(event.clientY - rect.top)
  
  mousePosition.value = { x, y }
  
  if (isDragging.value && selectedElement.value) {
    selectedElement.value.x = x - dragOffset.value.x
    selectedElement.value.y = y - dragOffset.value.y
  }
}

const createElement = (x: number, y: number) => {
  const element: MapElement = {
    id: generateId(editMode.value),
    name: `${getTypeText(editMode.value)}_${mapElements.value.length + 1}`,
    type: editMode.value as any,
    x,
    y,
    floor: parseInt(selectedFloor.value)
  }
  
  if (editMode.value === 'agv') {
    element.angle = 0
  } else if (editMode.value === 'area') {
    element.width = 100
    element.height = 80
  }
  
  saveToHistory()
  mapElements.value.push(element)
  selectedElement.value = element
  ElMessage.success(`已添加${getTypeText(editMode.value)}`)
}

const handlePathDrawing = (x: number, y: number) => {
  if (!drawingPath.value) {
    // 开始绘制路径
    drawingPath.value = {
      id: generateId('path'),
      name: `路径_${pathElements.value.length + 1}`,
      type: 'path',
      x: x,
      y: y,
      floor: parseInt(selectedFloor.value),
      d: `M ${x} ${y}`,
      points: [{ x, y }]
    }
  } else {
    // 继续绘制路径
    drawingPath.value.points.push({ x, y })
    drawingPath.value.d += ` L ${x} ${y}`
  }
}

const finishPathDrawing = () => {
  if (drawingPath.value && drawingPath.value.points.length > 1) {
    saveToHistory()
    pathElements.value.push(drawingPath.value)
    selectedElement.value = drawingPath.value
    ElMessage.success('路径绘制完成')
  }
  drawingPath.value = null
}

const selectElement = (element: MapElement) => {
  selectedElement.value = element
}

const startDrag = (element: MapElement, event: MouseEvent) => {
  if (editMode.value === 'select') {
    isDragging.value = true
    selectedElement.value = element
    
    const rect = editorCanvas.value.getBoundingClientRect()
    dragOffset.value = {
      x: event.clientX - rect.left - element.x,
      y: event.clientY - rect.top - element.y
    }
    
    document.addEventListener('mouseup', stopDrag)
  }
}

const stopDrag = () => {
  if (isDragging.value) {
    saveToHistory()
    isDragging.value = false
    document.removeEventListener('mouseup', stopDrag)
  }
}

const updateElement = () => {
  ElMessage.success('元素已更新')
}

const deleteElement = () => {
  if (selectedElement.value) {
    deleteElementById(selectedElement.value.id)
    selectedElement.value = null
  }
}

const deleteElementById = async (id: string) => {
  try {
    await ElMessageBox.confirm('确定要删除这个元素吗？', '确认删除', {
      confirmButtonText: '确定',
      cancelButtonText: '取消',
      type: 'warning'
    })
    
    saveToHistory()
    mapElements.value = mapElements.value.filter(el => el.id !== id)
    pathElements.value = pathElements.value.filter(el => el.id !== id)
    
    if (selectedElement.value?.id === id) {
      selectedElement.value = null
    }
    
    ElMessage.success('元素已删除')
  } catch (error) {
    // 用户取消删除
  }
}

const handleFloorChange = () => {
  selectedElement.value = null
  ElMessage.info(`切换到${selectedFloor.value}楼`)
}

const handleClear = async () => {
  try {
    await ElMessageBox.confirm('确定要清空当前楼层的所有元素吗？', '确认清空', {
      confirmButtonText: '确定',
      cancelButtonText: '取消',
      type: 'warning'
    })
    
    saveToHistory()
    mapElements.value = []
    pathElements.value = []
    selectedElement.value = null
    
    ElMessage.success('已清空地图')
  } catch (error) {
    // 用户取消清空
  }
}

const handleSave = async () => {
  try {
    // 这里应该调用API保存地图数据
    ElMessage.success('地图已保存')
  } catch (error) {
    ElMessage.error('保存失败')
  }
}

const refreshElements = () => {
  ElMessage.success('元素列表已刷新')
}

// 键盘事件
const handleKeydown = (event: KeyboardEvent) => {
  if (event.ctrlKey || event.metaKey) {
    if (event.key === 'z' && !event.shiftKey) {
      event.preventDefault()
      handleUndo()
    } else if (event.key === 'z' && event.shiftKey || event.key === 'y') {
      event.preventDefault()
      handleRedo()
    } else if (event.key === 's') {
      event.preventDefault()
      handleSave()
    }
  } else if (event.key === 'Delete' && selectedElement.value) {
    deleteElement()
  } else if (event.key === 'Escape') {
    if (drawingPath.value) {
      finishPathDrawing()
    } else {
      selectedElement.value = null
      setEditMode('select')
    }
  }
}

onMounted(() => {
  // 初始化历史记录
  saveToHistory()
  
  // 添加键盘事件监听
  document.addEventListener('keydown', handleKeydown)
  
  // 清理事件监听
  return () => {
    document.removeEventListener('keydown', handleKeydown)
    document.removeEventListener('mouseup', stopDrag)
  }
})
</script>

<style scoped>
.map-editor {
  display: flex;
  flex-direction: column;
  height: 100%;
  position: relative;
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

.property-panel {
  position: absolute;
  top: 80px;
  right: 20px;
  width: 280px;
  z-index: 10;
}

.editor-container {
  flex: 1;
  display: flex;
  gap: 20px;
}

.editor-canvas {
  flex: 1;
  position: relative;
  height: 600px;
  border: 1px solid #e8e8e8;
  border-radius: 8px;
  overflow: hidden;
  background: #fff;
  cursor: crosshair;
}

.grid-background {
  position: absolute;
  top: 0;
  left: 0;
  width: 100%;
  height: 100%;
  background-image: 
    linear-gradient(to right, #e0e0e0 1px, transparent 1px),
    linear-gradient(to bottom, #e0e0e0 1px, transparent 1px);
  background-size: 20px 20px;
  pointer-events: none;
}

.map-element {
  position: absolute;
  width: 40px;
  height: 40px;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  border-radius: 8px;
  cursor: pointer;
  transition: all 0.3s ease;
  border: 2px solid transparent;
}

.map-element:hover {
  transform: scale(1.1);
  z-index: 5;
}

.map-element.selected {
  border-color: #1890ff;
  box-shadow: 0 0 10px rgba(24, 144, 255, 0.5);
}

.map-element.agv {
  background: #1890ff;
  color: white;
}

.map-element.charging {
  background: #722ed1;
  color: white;
}

.map-element.shelf {
  background: #13c2c2;
  color: white;
}

.map-element.area {
  background: rgba(255, 193, 7, 0.3);
  border: 2px dashed #ffc107;
  color: #ffc107;
}

.element-label {
  position: absolute;
  top: -20px;
  font-size: 10px;
  white-space: nowrap;
  background: rgba(0, 0, 0, 0.7);
  color: white;
  padding: 2px 4px;
  border-radius: 2px;
}

.path-svg,
.drawing-svg {
  position: absolute;
  top: 0;
  left: 0;
  width: 100%;
  height: 100%;
  pointer-events: none;
}

.path-line {
  fill: none;
  stroke: #1890ff;
  stroke-width: 3;
  cursor: pointer;
  pointer-events: auto;
}

.path-line:hover {
  stroke: #40a9ff;
  stroke-width: 4;
}

.path-line.selected {
  stroke: #ff4d4f;
  stroke-width: 4;
}

.drawing-path {
  fill: none;
  stroke: #52c41a;
  stroke-width: 2;
  stroke-dasharray: 5,5;
}

.coordinate-display {
  position: absolute;
  bottom: 10px;
  left: 10px;
  background: rgba(0, 0, 0, 0.7);
  color: white;
  padding: 4px 8px;
  border-radius: 4px;
  font-size: 12px;
}

.element-list {
  width: 300px;
  flex-shrink: 0;
}
</style> 