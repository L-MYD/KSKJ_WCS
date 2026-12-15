<template>
  <div class="sorting-pending">
    <!-- 工具栏 -->
    <div class="toolbar">
      <div class="toolbar-left">
        <el-input
          v-model="searchKeyword"
          placeholder="搜索WMS任务ID/托盘号/起始地/目的地"
          style="width: 280px;"
          clearable
          @keyup.enter="handleSearch"
          @clear="handleSearch"
        >
          <template #prefix>
            <el-icon><Search /></el-icon>
          </template>
        </el-input>
        <el-button type="primary" @click="handleSearch">
          <el-icon><Search /></el-icon>
          查询
        </el-button>
        <el-button @click="handleReset">
          <el-icon><Refresh /></el-icon>
          重置
        </el-button>
      </div>
      <div class="toolbar-right">
        <el-switch v-model="autoRefresh" active-text="自动刷新" style="margin-right: 12px;" />
        <el-button @click="loadData">
          <el-icon><Refresh /></el-icon>
          刷新
        </el-button>
      </div>
    </div>

    <div class="search-result-info">
      <el-text type="info">
        共 {{ pagination.total }} 个任务在排队（TES 4 个拣选口 + 2 个等待位占满时，后续拣选任务在此按入队时间顺序等待补发）
      </el-text>
    </div>

    <el-card v-loading="loading">
      <template #header>
        <span>拣选待下发任务</span>
      </template>
      <el-table :data="taskList" style="width: 100%">
        <el-table-column type="index" label="排队序号" width="90" :index="indexMethod" />
        <el-table-column prop="wmsId" label="WMS任务ID" width="200" show-overflow-tooltip />
        <el-table-column prop="palno" label="托盘号" width="160" show-overflow-tooltip />
        <el-table-column prop="fromLocation" label="起始位置" width="150" show-overflow-tooltip />
        <el-table-column prop="toLocation" label="目标位置" width="150" show-overflow-tooltip />
        <el-table-column label="拣选类型" width="110">
          <template #default="{ row }">
            <el-tag size="small" :type="row.ifPicking === '1' ? 'warning' : 'info'">
              {{ row.ifPicking === '1' ? '拣选' : '整盘' }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="num" label="优先级" width="90" />
        <el-table-column label="任务类型" width="110">
          <template #default="{ row }">{{ taskTypeText(row.taskType) }}</template>
        </el-table-column>
        <el-table-column label="入队时间" width="170">
          <template #default="{ row }">{{ formatTime(row.creationTime) }}</template>
        </el-table-column>
        <el-table-column label="等待时长" width="120">
          <template #default="{ row }">
            <el-tag size="small" :type="waitMinutes(row) >= 10 ? 'danger' : 'success'">
              {{ waitText(row) }}
            </el-tag>
          </template>
        </el-table-column>
      </el-table>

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
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted, onUnmounted, watch } from 'vue'
import { ElMessage } from 'element-plus'
import { Search, Refresh } from '@element-plus/icons-vue'
import { sortingPendingApi } from '@/api'

interface SortingPendingTask {
  id: number
  wmsId?: string
  palno?: string
  fromLocation?: string
  toLocation?: string
  ifPicking?: string
  num?: string
  taskType?: string
  creationTime?: string
}

const loading = ref(false)
const autoRefresh = ref(false)
const taskList = ref<SortingPendingTask[]>([])
const searchKeyword = ref('')
let timer: any = null

const pagination = reactive({
  page: 1,
  pageSize: 20,
  total: 0
})

const indexMethod = (index: number) => (pagination.page - 1) * pagination.pageSize + index + 1

const formatTime = (time?: string) => {
  if (!time) return '-'
  return time.replace('T', ' ').substring(0, 19)
}

const taskTypeText = (type?: string) => {
  switch (type) {
    case '01': return '入库'
    case '02': return '出库'
    case '03': return '回库'
    case '04': return '紧急出库'
    default: return type || '-'
  }
}

const waitMinutes = (row: SortingPendingTask) => {
  if (!row.creationTime) return 0
  const start = new Date(row.creationTime).getTime()
  if (Number.isNaN(start)) return 0
  return Math.floor((Date.now() - start) / 60000)
}

const waitText = (row: SortingPendingTask) => {
  const minutes = waitMinutes(row)
  if (minutes < 1) return '刚刚'
  if (minutes < 60) return `${minutes} 分钟`
  const hours = Math.floor(minutes / 60)
  return `${hours} 小时 ${minutes % 60} 分钟`
}

const loadData = async () => {
  loading.value = true
  try {
    const response = await sortingPendingApi.getList({
      page: pagination.page,
      pageSize: pagination.pageSize,
      keyword: searchKeyword.value || undefined
    })
    taskList.value = response.data.list || []
    pagination.total = response.data.total || 0
  } catch (error) {
    console.error('加载拣选待下发任务失败:', error)
    ElMessage.error('加载拣选待下发任务失败')
  } finally {
    loading.value = false
  }
}

const handleSearch = () => {
  pagination.page = 1
  loadData()
}

const handleReset = () => {
  searchKeyword.value = ''
  pagination.page = 1
  loadData()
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

// 等待时长列需要随时间刷新，自动刷新开启时每 5 秒拉取一次
const startTimer = () => {
  stopTimer()
  timer = setInterval(() => loadData(), 5000)
}

const stopTimer = () => {
  if (timer) {
    clearInterval(timer)
    timer = null
  }
}

watch(autoRefresh, (enabled) => {
  if (enabled) startTimer()
  else stopTimer()
})

onMounted(() => {
  loadData()
})

onUnmounted(() => {
  stopTimer()
})
</script>

<style scoped>
.sorting-pending { padding: 0; }
.toolbar {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 16px;
  padding: 16px;
  background: #f8f9fa;
  border-radius: 8px;
}
.toolbar-left { display: flex; align-items: center; gap: 12px; flex-wrap: wrap; }
.search-result-info { margin-bottom: 12px; }
.pagination-container { display: flex; justify-content: flex-end; margin-top: 20px; }
</style>
