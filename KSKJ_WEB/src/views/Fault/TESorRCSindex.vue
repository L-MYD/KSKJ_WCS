<template>
  <div class="fault-management">
    <h1>第三方接口日志管理</h1>
    
    <!-- 工具栏 -->
    <div class="toolbar">
      <div class="toolbar-left">
        <!-- <el-input
          v-model="searchForm.keyword"
          placeholder="搜索日志标题"
          style="width: 200px;"
          clearable
          @change="handleSearch"
        >
          <template #prefix>
            <el-icon><Search /></el-icon>
          </template>
        </el-input> -->
          <el-date-picker
          v-model="dateRange"
          type="daterange"
          range-separator="至"
          start-placeholder="开始日期"
          end-placeholder="结束日期"
          style="width: 240px;"
          @change="handleDateChange"
        />
        <el-select
          v-model="searchForm.level"
          placeholder="级别筛选"
          style="width: 120px;"
          clearable
          @change="handleSearch"
        >
          <!-- nan_T 2026-09-23: 级别对齐后端 AddWebLog 实际写入大写值 -->
          <el-option label="调试" value="DEBUG" />
          <el-option label="信息" value="INFO" />
          <el-option label="警告" value="WARN" />
          <el-option label="错误" value="ERROR" />
          <el-option label="严重" value="FATAL" />
        </el-select>
        <!-- <el-select
          v-model="searchForm.status"
          placeholder="状态筛选"
          style="width: 120px;"
          clearable
          @change="handleSearch"
        >
          <el-option label="未处理" value="open" />
          <el-option label="处理中" value="in_progress" />
          <el-option label="已解决" value="resolved" />
          <el-option label="已关闭" value="closed" />
        </el-select> -->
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
        <!-- <el-button type="primary" @click="handleAdd">
          <el-icon><Plus /></el-icon>
          新建故障
        </el-button> -->
        <el-button @click="handleRefresh">
          <el-icon><Refresh /></el-icon>
          刷新
        </el-button>
      </div>
    </div>

    <!-- 故障列表 -->
    <el-card>
      <el-table
        :data="faultList"
        v-loading="loading"
        stripe
        style="width: 100%"
      >
           <el-table-column prop="id" label="日志ID" width="150" />
        <!-- nan_T 2026-12-16：后端统一返回 camelCase，列属性由 logtype/usertype/... 改为 logType/userType/...，否则列全空 -->
        <el-table-column prop="logType" label="日志类型" width="150" />
        <el-table-column prop="userType" label="使用者类型:" width="100">
          <template #default="{ row }">
            <el-tag>{{ getTypeText(row.userType) }}</el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="level" label="级别" width="100">
          <template #default="{ row }">
            <el-tag :type="getLevelType(row.level)">
              {{ getLevelText(row.level) }}
            </el-tag>
          </template>
        </el-table-column>
        <!-- <el-table-column prop="status" label="状态" width="100">
          <template #default="{ row }">
            <el-tag :type="getStatusType(row.status)">
              {{ getStatusText(row.status) }}
            </el-tag>
          </template>
        </el-table-column> -->
        <el-table-column prop="message" label="日志内容" min-width="200" show-overflow-tooltip />
        <el-table-column prop="module" label="模块名称" min-width="200" show-overflow-tooltip />
        <el-table-column prop="operation" label="操作描述" min-width="200" show-overflow-tooltip />
        <el-table-column prop="details" label="详细内容" min-width="200" show-overflow-tooltip />
        <el-table-column prop="userId" label="操作人员ID" min-width="200" show-overflow-tooltip />
        <el-table-column prop="ipAddress" label="IP地址" min-width="200" show-overflow-tooltip />
        <el-table-column prop="createTime" label="创建时间" min-width="200" show-overflow-tooltip />
        <el-table-column label="操作" width="200" fixed="right">
          <template #default="{ row }">
            <el-button 
              type="text" 
              size="small" 
              @click="handleView(row)"
            >
              查看
            </el-button>
            <el-button 
              type="text" 
              size="small" 
              @click="handleEdit(row)"
              :disabled="row.status === 'closed'"
            >
              编辑
            </el-button>
            <el-button 
              type="text" 
              size="small" 
              @click="handleResolve(row)"
              v-if="row.status === 'open' || row.status === 'in_progress'"
            >
              解决
            </el-button>
            <el-button 
              type="text" 
              size="small" 
              @click="handleClose(row)"
              v-if="row.status === 'resolved'"
            >
              关闭
            </el-button>
            <el-button 
              type="text" 
              size="small" 
              style="color: #f56c6c;"
              @click="handleDelete(row)"
            >
              删除
            </el-button>
          </template>
        </el-table-column>
      </el-table>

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

    <!-- 故障详情对话框 -->
    <!-- <el-dialog
      v-model="detailVisible"
      title="故障详情"
      width="600px"
    >
      <div v-if="currentFault" class="fault-detail">
        <el-descriptions :column="2" border>
          <el-descriptions-item label="故障ID">{{ currentFault.id }}</el-descriptions-item>
          <el-descriptions-item label="类型">
            <el-tag>{{ getTypeText(currentFault.type) }}</el-tag>
          </el-descriptions-item>
          <el-descriptions-item label="级别">
            <el-tag :type="getLevelType(currentFault.level)">
              {{ getLevelText(currentFault.level) }}
            </el-tag>
          </el-descriptions-item>
          <el-descriptions-item label="状态">
            <el-tag :type="getStatusType(currentFault.status)">
              {{ getStatusText(currentFault.status) }}
            </el-tag>
          </el-descriptions-item>
          <el-descriptions-item label="相关AGV">{{ currentFault.agvId || '无' }}</el-descriptions-item>
          <el-descriptions-item label="相关充电桩">{{ currentFault.chargingStationId || '无' }}</el-descriptions-item>
          <el-descriptions-item label="处理人">{{ currentFault.assignee || '未分配' }}</el-descriptions-item>
          <el-descriptions-item label="创建时间">{{ currentFault.createTime }}</el-descriptions-item>
          <el-descriptions-item label="解决时间" :span="2">{{ currentFault.resolveTime || '未解决' }}</el-descriptions-item>
          <el-descriptions-item label="故障标题" :span="2">{{ currentFault.title }}</el-descriptions-item>
          <el-descriptions-item label="故障描述" :span="2">
            <div style="white-space: pre-wrap;">{{ currentFault.description }}</div>
          </el-descriptions-item>
        </el-descriptions>
      </div>
    </el-dialog> -->
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted, reactive } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import { faultApi } from '@/api'
import type { Fault,log } from '@/types'
const dateRange = ref<[Date, Date] | null>(null)
// 响应式数据
const loading = ref(false)
const faultList = ref<log[]>([])
const detailVisible = ref(false)
const currentFault = ref<log | null>(null)

// 搜索表单
const searchForm = reactive({
  keyword: '',
  level: '',
  status: ''
})

// 分页
const pagination = reactive({
  page: 1,
  pageSize: 10,
  total: 0
})

// 工具函数
const getTypeText = (type: string) => {
  const map: Record<string, string> = {
    agv: 'AGV故障',
    charging: '充电故障',
    system: '系统故障',
    network: '网络故障'
  }
  return map[type] || type
}

// nan_T 2026-09-23: 级别键对齐后端 AddWebLog 实际写入大写值，兼容旧小写数据
const getLevelText = (level: string) => {
  const map: Record<string, string> = {
    DEBUG: '调试', INFO: '信息', WARN: '警告', ERROR: '错误', FATAL: '严重',
    Info: '信息', Warn: '警告', Error: '错误', Fatal: '严重',
    info: '信息', warning: '警告', error: '错误', critical: '严重'
  }
  return map[level] || level
}

const getLevelType = (level: string) => {
  const map: Record<string, string> = {
    DEBUG: 'info', INFO: 'info', WARN: 'warning', ERROR: 'danger', FATAL: 'danger',
    Info: 'info', Warn: 'warning', Error: 'danger', Fatal: 'danger',
    info: 'info', warning: 'warning', error: 'danger', critical: 'danger'
  }
  return map[level] || 'info'
}

const getStatusText = (status: string) => {
  const map: Record<string, string> = {
    open: '未处理',
    in_progress: '处理中',
    resolved: '已解决',
    closed: '已关闭'
  }
  return map[status] || status
}

const getStatusType = (status: string) => {
  const map: Record<string, string> = {
    open: 'danger',
    in_progress: 'warning',
    resolved: 'success',
    closed: 'info'
  }
  return map[status] || 'info'
}

// 数据加载
const loadData = async () => {
  loading.value = true
  try {
    const params = {
      startDate: dateRange.value?.[0]?.toISOString(),//这里有时间选择，根据某个时间段来,开始时间
      endDate: dateRange.value?.[1]?.toISOString(),//结束时间
      page: pagination.page,
      pageSize: pagination.pageSize,
      level: searchForm.level,
    }
    const response = await faultApi.getTESorRCSlogList(params)
    faultList.value = response.data.list
    pagination.total = response.data.total
  } catch (error) {
    console.error('加载故障列表失败:', error)
    ElMessage.error('加载数据失败')
  } finally {
    loading.value = false
  }
}

// 事件处理
const handleSearch = () => {
  pagination.page = 1
  loadData()
}
const handleDateChange = () => {
  handleSearch()
}
const handleReset = () => {
  searchForm.keyword = ''
  searchForm.level = ''
  searchForm.status = ''
  pagination.page = 1
  loadData()
}

const handleRefresh = () => {
  loadData()
}

const handleAdd = () => {
  ElMessage.info('新建故障功能开发中...')
}

const handleView = (row: log) => {
  currentFault.value = row
  detailVisible.value = true
}

const handleEdit = (row: Fault) => {
  ElMessage.info('编辑故障功能开发中...')
}

const handleResolve = async (row: Fault) => {
  try {
    await ElMessageBox.prompt('请输入解决方案', '解决故障', {
      confirmButtonText: '确定',
      cancelButtonText: '取消',
      inputPlaceholder: '请输入解决方案...'
    })
    await faultApi.resolve(row.id, '故障已解决')
    ElMessage.success('故障解决成功')
    loadData()
  } catch (error) {
    if (error !== 'cancel') {
      console.error('解决故障失败:', error)
      ElMessage.error('解决故障失败')
    }
  }
}

const handleClose = async (row: Fault) => {
  try {
    await ElMessageBox.confirm(
      `确定要关闭故障 "${row.title}" 吗？`,
      '确认关闭',
      {
        confirmButtonText: '确定',
        cancelButtonText: '取消',
        type: 'warning'
      }
    )
    await faultApi.close(row.id)
    ElMessage.success('故障关闭成功')
    loadData()
  } catch (error) {
    if (error !== 'cancel') {
      console.error('关闭故障失败:', error)
      ElMessage.error('关闭故障失败')
    }
  }
}

const handleDelete = async (row: Fault) => {
  try {
    await ElMessageBox.confirm(
      `确定要删除故障 "${row.title}" 吗？`,
      '确认删除',
      {
        confirmButtonText: '确定',
        cancelButtonText: '取消',
        type: 'warning'
      }
    )
    await faultApi.update(row.id, { status: 'closed' })
    ElMessage.success('删除成功')
    loadData()
  } catch (error) {
    if (error !== 'cancel') {
      console.error('删除故障失败:', error)
      ElMessage.error('删除失败')
    }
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

onMounted(() => {
  loadData()
})
</script>

<style scoped>
.fault-management {
  padding: 0;
}

.fault-management h1 {
  margin: 0 0 20px 0;
  color: #333;
  font-size: 24px;
  font-weight: 500;
}

.pagination-container {
  display: flex;
  justify-content: center;
  margin-top: 20px;
}

.fault-detail {
  padding: 20px 0;
}
</style> 