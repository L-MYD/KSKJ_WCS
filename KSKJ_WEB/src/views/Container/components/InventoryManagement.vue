<template>
  <div class="inventory-management">
    <!-- 工具栏 -->
    <div class="toolbar">
      <div class="toolbar-left">
        <el-input
          v-model="searchForm.keyword"
          placeholder="搜索料箱ID或条码"
          style="width: 200px;"
          clearable
          @change="handleSearch"
        >
          <template #prefix>
            <el-icon><Search /></el-icon>
          </template>
        </el-input>
        <el-select
          v-model="searchForm.status"
          placeholder="状态筛选"
          style="width: 120px;"
          clearable
          @change="handleSearch"
        >
          <el-option label="空闲" value="empty" />
          <el-option label="已装载" value="loaded" />
          <el-option label="运输中" value="in_transit" />
          <el-option label="已存储" value="stored" />
        </el-select>
        <el-select
          v-model="searchForm.type"
          placeholder="类型筛选"
          style="width: 120px;"
          clearable
          @change="handleSearch"
        >
          <el-option label="标准箱" value="standard" />
          <el-option label="冷藏箱" value="refrigerated" />
          <el-option label="危险品箱" value="hazardous" />
          <el-option label="特殊箱" value="special" />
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
        <el-button type="primary" @click="handleAdd">
          <el-icon><Plus /></el-icon>
          添加料箱
        </el-button>
        <el-button @click="handleBatchImport">
          <el-icon><Upload /></el-icon>
          批量导入
        </el-button>
        <el-button @click="handleExport">
          <el-icon><Download /></el-icon>
          导出数据
        </el-button>
        <el-button @click="handleRefresh">
          <el-icon><Refresh /></el-icon>
          刷新
        </el-button>
      </div>
    </div>

    <!-- 统计卡片 -->
    <el-row :gutter="20" class="stats-cards">
      <el-col :span="6">
        <el-card>
          <div class="stat-item">
            <div class="stat-icon total">
              <el-icon><Box /></el-icon>
            </div>
            <div class="stat-content">
              <div class="stat-title">总料箱数</div>
              <div class="stat-value">{{ inventoryStats.total }}</div>
            </div>
          </div>
        </el-card>
      </el-col>
      <el-col :span="6">
        <el-card>
          <div class="stat-item">
            <div class="stat-icon empty">
              <el-icon><CircleCheck /></el-icon>
            </div>
            <div class="stat-content">
              <div class="stat-title">空闲料箱</div>
              <div class="stat-value">{{ inventoryStats.empty }}</div>
            </div>
          </div>
        </el-card>
      </el-col>
      <el-col :span="6">
        <el-card>
          <div class="stat-item">
            <div class="stat-icon loaded">
              <el-icon><Loading /></el-icon>
            </div>
            <div class="stat-content">
              <div class="stat-title">已装载</div>
              <div class="stat-value">{{ inventoryStats.loaded }}</div>
            </div>
          </div>
        </el-card>
      </el-col>
      <el-col :span="6">
        <el-card>
          <div class="stat-item">
            <div class="stat-icon utilization">
              <el-icon><TrendCharts /></el-icon>
            </div>
            <div class="stat-content">
              <div class="stat-title">利用率</div>
              <div class="stat-value">{{ inventoryStats.utilization }}%</div>
            </div>
          </div>
        </el-card>
      </el-col>
    </el-row>

    <!-- 料箱列表 -->
    <el-card>
      <template #header>
        <span>料箱库存列表</span>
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
          :data="containerList"
          v-loading="loading"
          stripe
          style="width: 100%"
          @selection-change="handleSelectionChange"
        >
          <el-table-column type="selection" width="55" />
          <el-table-column prop="id" label="料箱ID" width="150" sortable />
          <el-table-column prop="barcode" label="条码" width="150" />
          <el-table-column prop="type" label="类型" width="100">
            <template #default="{ row }">
              <el-tag size="small">{{ getTypeText(row.type) }}</el-tag>
            </template>
          </el-table-column>
          <el-table-column prop="status" label="状态" width="100">
            <template #default="{ row }">
              <el-tag size="small" :type="getStatusType(row.status)">
                {{ getStatusText(row.status) }}
              </el-tag>
            </template>
          </el-table-column>
          <el-table-column prop="weight" label="重量" width="100" sortable>
            <template #default="{ row }">
              {{ row.weight }}kg
            </template>
          </el-table-column>
          <el-table-column prop="dimensions" label="尺寸(长×宽×高)" width="150">
            <template #default="{ row }">
              {{ `${row.dimensions.length}×${row.dimensions.width}×${row.dimensions.height}cm` }}
            </template>
          </el-table-column>
          <el-table-column prop="currentLocation" label="当前位置" width="120">
            <template #default="{ row }">
              <span v-if="row.currentLocation">{{ row.currentLocation }}</span>
              <span v-else style="color: #999;">未知</span>
            </template>
          </el-table-column>
          <el-table-column prop="shelfId" label="所在货架" width="120">
            <template #default="{ row }">
              <span v-if="row.shelfId">{{ row.shelfId }}</span>
              <span v-else style="color: #999;">无</span>
            </template>
          </el-table-column>
          <el-table-column prop="contents" label="内容物" width="150">
            <template #default="{ row }">
              <span v-if="row.contents.length > 0">
                {{ row.contents.length }}种物品
              </span>
              <span v-else style="color: #999;">空</span>
            </template>
          </el-table-column>
          <el-table-column prop="lastUpdate" label="最后更新" width="150" sortable>
            <template #default="{ row }">
              {{ formatTime(row.lastUpdate) }}
            </template>
          </el-table-column>
          <el-table-column label="操作" width="200" fixed="right">
            <template #default="{ row }">
              <el-button type="text" size="small" @click="handleView(row)">详情</el-button>
              <el-button type="text" size="small" @click="handleEdit(row)">编辑</el-button>
              <el-button type="text" size="small" @click="handleMove(row)">移动</el-button>
              <el-button type="text" size="small" @click="handleContents(row)">内容</el-button>
              <el-button type="text" size="small" style="color: #f56c6c;" @click="handleDelete(row)">删除</el-button>
            </template>
          </el-table-column>
        </el-table>
      </div>

      <!-- 卡片视图 -->
      <div v-else class="card-view">
        <el-row :gutter="20">
          <el-col :span="6" v-for="container in containerList" :key="container.id">
            <el-card class="container-card" :class="getCardClass(container.status)" @click="handleView(container)">
              <div class="card-header">
                <span class="container-id">{{ container.id }}</span>
                <el-tag size="small" :type="getStatusType(container.status)">
                  {{ getStatusText(container.status) }}
                </el-tag>
              </div>
              <div class="card-content">
                <div class="info-item">
                  <span class="label">类型:</span>
                  <span class="value">{{ getTypeText(container.type) }}</span>
                </div>
                <div class="info-item">
                  <span class="label">重量:</span>
                  <span class="value">{{ container.weight }}kg</span>
                </div>
                <div class="info-item">
                  <span class="label">位置:</span>
                  <span class="value">{{ container.currentLocation || '未知' }}</span>
                </div>
                <div class="info-item">
                  <span class="label">内容:</span>
                  <span class="value">{{ container.contents.length }}种物品</span>
                </div>
              </div>
              <div class="card-actions">
                <el-button type="text" size="small" @click.stop="handleEdit(container)">编辑</el-button>
                <el-button type="text" size="small" @click.stop="handleMove(container)">移动</el-button>
                <el-button type="text" size="small" @click.stop="handleContents(container)">内容</el-button>
              </div>
            </el-card>
          </el-col>
        </el-row>
      </div>

      <!-- 分页 -->
      <div class="pagination-container">
        <el-pagination
          v-model:current-page="pagination.page"
          v-model:page-size="pagination.pageSize"
          :total="pagination.total"
          :page-sizes="[10, 20, 50, 100]"
          layout="total, sizes, prev, pager, next, jumper"
          @size-change="handleSizeChange"
          @current-change="handleCurrentChange"
        />
      </div>
    </el-card>

    <!-- 料箱详情对话框 -->
    <el-dialog v-model="detailVisible" title="料箱详情" width="800px">
      <div v-if="currentContainer">
        <el-descriptions :column="2" border>
          <el-descriptions-item label="料箱ID">{{ currentContainer.id }}</el-descriptions-item>
          <el-descriptions-item label="条码">{{ currentContainer.barcode }}</el-descriptions-item>
          <el-descriptions-item label="类型">
            <el-tag>{{ getTypeText(currentContainer.type) }}</el-tag>
          </el-descriptions-item>
          <el-descriptions-item label="状态">
            <el-tag :type="getStatusType(currentContainer.status)">
              {{ getStatusText(currentContainer.status) }}
            </el-tag>
          </el-descriptions-item>
          <el-descriptions-item label="重量">{{ currentContainer.weight }}kg</el-descriptions-item>
          <el-descriptions-item label="尺寸">
            {{ `${currentContainer.dimensions.length}×${currentContainer.dimensions.width}×${currentContainer.dimensions.height}cm` }}
          </el-descriptions-item>
          <el-descriptions-item label="当前位置">{{ currentContainer.currentLocation || '未知' }}</el-descriptions-item>
          <el-descriptions-item label="所在货架">{{ currentContainer.shelfId || '无' }}</el-descriptions-item>
          <el-descriptions-item label="最后更新">{{ formatTime(currentContainer.lastUpdate) }}</el-descriptions-item>
          <el-descriptions-item label="创建时间">{{ formatTime(currentContainer.createTime) }}</el-descriptions-item>
        </el-descriptions>

        <!-- 内容物列表 -->
        <el-card style="margin-top: 20px;">
          <template #header>
            <span>内容物清单</span>
          </template>
          <el-table :data="currentContainer.contents" style="width: 100%">
            <el-table-column prop="id" label="物品ID" width="120" />
            <el-table-column prop="name" label="物品名称" width="150" />
            <el-table-column prop="quantity" label="数量" width="100" />
            <el-table-column prop="unit" label="单位" width="80" />
            <el-table-column prop="batch" label="批次" width="120" />
            <el-table-column prop="expiryDate" label="有效期" width="120">
              <template #default="{ row }">
                {{ row.expiryDate ? formatTime(row.expiryDate) : '无' }}
              </template>
            </el-table-column>
          </el-table>
        </el-card>
      </div>
    </el-dialog>

    <!-- 添加/编辑料箱对话框 -->
    <el-dialog v-model="formVisible" :title="isEdit ? '编辑料箱' : '添加料箱'" width="600px">
      <el-form ref="formRef" :model="containerForm" :rules="formRules" label-width="100px">
        <el-form-item label="料箱ID" prop="id">
          <el-input v-model="containerForm.id" :disabled="isEdit" placeholder="请输入料箱ID" />
        </el-form-item>
        <el-form-item label="条码" prop="barcode">
          <el-input v-model="containerForm.barcode" placeholder="请输入条码">
            <template #append>
              <el-button @click="generateBarcode">生成</el-button>
            </template>
          </el-input>
        </el-form-item>
        <el-form-item label="类型" prop="type">
          <el-select v-model="containerForm.type" placeholder="请选择类型" style="width: 100%;">
            <el-option label="标准箱" value="standard" />
            <el-option label="冷藏箱" value="refrigerated" />
            <el-option label="危险品箱" value="hazardous" />
            <el-option label="特殊箱" value="special" />
          </el-select>
        </el-form-item>
        <el-form-item label="状态" prop="status">
          <el-select v-model="containerForm.status" placeholder="请选择状态" style="width: 100%;">
            <el-option label="空闲" value="empty" />
            <el-option label="已装载" value="loaded" />
            <el-option label="运输中" value="in_transit" />
            <el-option label="已存储" value="stored" />
          </el-select>
        </el-form-item>
        <el-form-item label="重量" prop="weight">
          <el-input-number v-model="containerForm.weight" :min="0" :max="1000" :precision="2" style="width: 100%;" />
          <span style="margin-left: 8px;">kg</span>
        </el-form-item>
        <el-form-item label="尺寸">
          <el-row :gutter="10">
            <el-col :span="8">
              <el-input-number v-model="containerForm.dimensions.length" :min="0" placeholder="长" />
            </el-col>
            <el-col :span="8">
              <el-input-number v-model="containerForm.dimensions.width" :min="0" placeholder="宽" />
            </el-col>
            <el-col :span="8">
              <el-input-number v-model="containerForm.dimensions.height" :min="0" placeholder="高" />
            </el-col>
          </el-row>
          <span style="color: #999; font-size: 12px;">单位: cm</span>
        </el-form-item>
        <el-form-item label="当前位置">
          <el-input v-model="containerForm.currentLocation" placeholder="请输入当前位置" />
        </el-form-item>
        <el-form-item label="所在货架">
          <el-select v-model="containerForm.shelfId" placeholder="请选择货架" style="width: 100%;" clearable>
            <el-option
              v-for="shelf in shelves"
              :key="shelf.id"
              :label="shelf.name"
              :value="shelf.id"
            />
          </el-select>
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="formVisible = false">取消</el-button>
        <el-button type="primary" @click="handleSubmit">确定</el-button>
      </template>
    </el-dialog>

    <!-- 移动料箱对话框 -->
    <el-dialog v-model="moveVisible" title="移动料箱" width="500px">
      <el-form :model="moveForm" label-width="100px">
        <el-form-item label="料箱ID">
          <el-input v-model="moveForm.containerId" disabled />
        </el-form-item>
        <el-form-item label="目标位置" required>
          <el-select v-model="moveForm.toLocation" placeholder="请选择目标位置" style="width: 100%;">
            <el-option
              v-for="location in locations"
              :key="location.id"
              :label="location.name"
              :value="location.id"
            />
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

    <!-- 内容物管理对话框 -->
    <el-dialog v-model="contentsVisible" title="内容物管理" width="800px">
      <div v-if="currentContainer">
        <div class="contents-header">
          <span>料箱: {{ currentContainer.id }}</span>
          <el-button type="primary" size="small" @click="handleAddContent">
            <el-icon><Plus /></el-icon>
            添加物品
          </el-button>
        </div>
        <el-table :data="currentContainer.contents" style="width: 100%">
          <el-table-column prop="id" label="物品ID" width="120" />
          <el-table-column prop="name" label="物品名称" width="150" />
          <el-table-column prop="quantity" label="数量" width="100" />
          <el-table-column prop="unit" label="单位" width="80" />
          <el-table-column prop="batch" label="批次" width="120" />
          <el-table-column label="操作" width="150">
            <template #default="{ row, $index }">
              <el-button type="text" size="small" @click="handleEditContent(row, $index)">编辑</el-button>
              <el-button type="text" size="small" style="color: #f56c6c;" @click="handleDeleteContent($index)">删除</el-button>
            </template>
          </el-table-column>
        </el-table>
      </div>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted, reactive, computed } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import { containerApi, shelfApi } from '@/api'
import type { Container, Shelf } from '@/types'

// 响应式数据
const loading = ref(false)
const viewMode = ref('table')
const detailVisible = ref(false)
const formVisible = ref(false)
const moveVisible = ref(false)
const contentsVisible = ref(false)
const isEdit = ref(false)
// nan_T 2026-09-23: 扩展类型加 createTime?/lastUpdate? 用于详情展示（后端 Container 无对应字段，前端展示用）
const currentContainer = ref<(Container & { createTime?: string; lastUpdate?: string }) | null>(null)
const selectedContainers = ref<Container[]>([])

// 数据
const containerList = ref<Container[]>([])
const shelves = ref<Shelf[]>([])
const locations = ref<any[]>([])

// 表单引用
const formRef = ref()

// 搜索表单
const searchForm = reactive({
  keyword: '',
  status: '',
  type: ''
})

// 分页
const pagination = reactive({
  page: 1,
  pageSize: 20,
  total: 0
})

// 料箱表单
// nan_T 2026-09-23: 加 Partial<Container> 类型注解，避免 status 被推断为 string 导致 containerApi.update/create 参数不匹配
const containerForm = reactive<Partial<Container>>({
  id: '',
  barcode: '',
  type: '',
  status: 'empty',
  weight: 0,
  dimensions: {
    length: 0,
    width: 0,
    height: 0
  },
  currentLocation: '',
  shelfId: '',
  contents: []
})

// 移动表单
const moveForm = reactive({
  containerId: '',
  toLocation: '',
  reason: ''
})

// 表单验证规则
const formRules = {
  id: [{ required: true, message: '请输入料箱ID', trigger: 'blur' }],
  barcode: [{ required: true, message: '请输入条码', trigger: 'blur' }],
  type: [{ required: true, message: '请选择类型', trigger: 'change' }],
  status: [{ required: true, message: '请选择状态', trigger: 'change' }],
  weight: [{ required: true, message: '请输入重量', trigger: 'blur' }]
}

// 计算属性
const inventoryStats = computed(() => {
  const total = containerList.value.length
  const empty = containerList.value.filter(c => c.status === 'empty').length
  const loaded = containerList.value.filter(c => c.status === 'loaded').length
  const utilization = total > 0 ? Math.round(((total - empty) / total) * 100) : 0
  
  return {
    total,
    empty,
    loaded,
    utilization
  }
})

// 工具函数
const getTypeText = (type: string) => {
  const map: Record<string, string> = {
    standard: '标准箱',
    refrigerated: '冷藏箱',
    hazardous: '危险品箱',
    special: '特殊箱'
  }
  return map[type] || type
}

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

const getCardClass = (status: string) => {
  return `status-${status}`
}

const formatTime = (time: string) => {
  if (!time) return ''
  return new Date(time).toLocaleString()
}

const generateBarcode = () => {
  containerForm.barcode = `BC${Date.now()}`
}

// 事件处理
const handleSearch = () => {
  pagination.page = 1
  loadData()
}

const handleReset = () => {
  searchForm.keyword = ''
  searchForm.status = ''
  searchForm.type = ''
  pagination.page = 1
  loadData()
}

const handleRefresh = () => {
  loadData()
}

const handleToggleView = () => {
  viewMode.value = viewMode.value === 'table' ? 'card' : 'table'
}

const handleSelectionChange = (selection: Container[]) => {
  selectedContainers.value = selection
}

const handleAdd = () => {
  isEdit.value = false
  resetForm()
  formVisible.value = true
}

const handleEdit = (container: Container) => {
  isEdit.value = true
  Object.assign(containerForm, container)
  formVisible.value = true
}

const handleView = (container: Container) => {
  currentContainer.value = {
    ...container,
    createTime: new Date(Date.now() - Math.random() * 30 * 24 * 60 * 60 * 1000).toISOString(),
    lastUpdate: new Date().toISOString()
  }
  detailVisible.value = true
}

const handleMove = (container: Container) => {
  moveForm.containerId = container.id
  moveForm.toLocation = ''
  moveForm.reason = ''
  moveVisible.value = true
}

const handleContents = (container: Container) => {
  currentContainer.value = container
  contentsVisible.value = true
}

const handleDelete = async (container: Container) => {
  try {
    await ElMessageBox.confirm(
      `确定要删除料箱 "${container.id}" 吗？`,
      '确认删除',
      {
        confirmButtonText: '确定',
        cancelButtonText: '取消',
        type: 'warning'
      }
    )
    await containerApi.delete(container.id)
    ElMessage.success('删除成功')
    loadData()
  } catch (error) {
    if (error !== 'cancel') {
      console.error('删除料箱失败:', error)
      ElMessage.error('删除失败')
    }
  }
}

const handleSubmit = async () => {
  try {
    await formRef.value.validate()
    
    if (isEdit.value) {
      await containerApi.update(containerForm.id, containerForm)
      ElMessage.success('更新成功')
    } else {
      await containerApi.create(containerForm)
      ElMessage.success('添加成功')
    }
    
    formVisible.value = false
    loadData()
  } catch (error) {
    console.error('保存料箱失败:', error)
    ElMessage.error('保存失败')
  }
}

const handleConfirmMove = async () => {
  try {
    if (!moveForm.toLocation) {
      ElMessage.warning('请选择目标位置')
      return
    }
    
    await containerApi.move(moveForm.containerId, moveForm.toLocation)
    ElMessage.success('移动成功')
    moveVisible.value = false
    loadData()
  } catch (error) {
    console.error('移动料箱失败:', error)
    ElMessage.error('移动失败')
  }
}

const handleBatchImport = () => {
  ElMessage.info('批量导入功能开发中')
}

const handleExport = () => {
  ElMessage.info('导出功能开发中')
}

const handleAddContent = () => {
  ElMessage.info('添加物品功能开发中')
}

const handleEditContent = (content: any, index: number) => {
  ElMessage.info('编辑物品功能开发中')
}

const handleDeleteContent = (index: number) => {
  if (currentContainer.value) {
    currentContainer.value.contents.splice(index, 1)
    ElMessage.success('删除成功')
  }
}

const handleSizeChange = (size: number) => {
  pagination.pageSize = size
  pagination.page = 1
  loadData()
}

const handleCurrentChange = (page: number) => {
  pagination.page = page
  loadData()
}

const resetForm = () => {
  Object.assign(containerForm, {
    id: '',
    barcode: '',
    type: '',
    status: 'empty',
    weight: 0,
    dimensions: {
      length: 0,
      width: 0,
      height: 0
    },
    currentLocation: '',
    shelfId: '',
    contents: []
  })
}

// 数据加载
const loadData = async () => {
  loading.value = true
  try {
    const params = {
      page: pagination.page,
      pageSize: pagination.pageSize,
      keyword: searchForm.keyword,
      status: searchForm.status,
      type: searchForm.type
    }
    const response = await containerApi.getList(params)
    containerList.value = response.data.list
    pagination.total = response.data.total
  } catch (error) {
    console.error('加载料箱列表失败:', error)
    ElMessage.error('加载数据失败')
  } finally {
    loading.value = false
  }
}

const loadShelves = async () => {
  try {
    const response = await shelfApi.getList()
    shelves.value = response.data.list
  } catch (error) {
    console.error('加载货架列表失败:', error)
  }
}

const loadLocations = () => {
  // 模拟位置数据
  locations.value = [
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
  loadShelves()
  loadLocations()
})
</script>

<style scoped>
.inventory-management {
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

.stats-cards {
  margin-bottom: 20px;
}

.stat-item {
  display: flex;
  align-items: center;
  padding: 20px;
}

.stat-icon {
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

.stat-icon.total {
  background: #1890ff;
}

.stat-icon.empty {
  background: #52c41a;
}

.stat-icon.loaded {
  background: #faad14;
}

.stat-icon.utilization {
  background: #722ed1;
}

.stat-content {
  flex: 1;
}

.stat-title {
  font-size: 14px;
  color: #666;
  margin-bottom: 8px;
}

.stat-value {
  font-size: 24px;
  font-weight: bold;
  color: #333;
}

.card-view {
  min-height: 400px;
}

.container-card {
  margin-bottom: 20px;
  cursor: pointer;
  transition: all 0.3s ease;
}

.container-card:hover {
  box-shadow: 0 4px 12px rgba(0, 0, 0, 0.15);
}

.container-card.status-empty {
  border-left: 4px solid #52c41a;
}

.container-card.status-loaded {
  border-left: 4px solid #faad14;
}

.container-card.status-in_transit {
  border-left: 4px solid #1890ff;
}

.container-card.status-stored {
  border-left: 4px solid #722ed1;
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

.card-content {
  margin-bottom: 12px;
}

.info-item {
  display: flex;
  justify-content: space-between;
  margin-bottom: 8px;
  font-size: 13px;
}

.info-item .label {
  color: #666;
}

.info-item .value {
  color: #333;
  font-weight: 500;
}

.card-actions {
  display: flex;
  gap: 8px;
}

.pagination-container {
  display: flex;
  justify-content: center;
  margin-top: 20px;
}

.contents-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 16px;
  font-weight: 500;
}
</style> 