<template>
  <div class="log-management">
    <h1>WCS-API日志管理</h1>
    
    <!-- 工具栏 -->
    <div class="toolbar">
      <div class="toolbar-left">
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
        <!-- 容器号模糊查询 -->
        <el-input
          v-model="searchForm.containerNo"
          placeholder="容器号模糊查询"
          style="width: 180px;"
          clearable
          @keyup.enter="handleSearch"
          @clear="handleSearch"
        >
          <template #prefix>
            <el-icon><Search /></el-icon>
          </template>
        </el-input>
        <!-- 操作人员ID搜索 -->
        <el-input
          v-model="searchForm.userId"
          placeholder="操作人员ID"
          style="width: 180px;"
          clearable
          @keyup.enter="handleSearch"
          @clear="handleSearch"
        >
          <template #prefix>
            <el-icon><User /></el-icon>
          </template>
        </el-input>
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
        <el-button @click="handleRefresh">
          <el-icon><Refresh /></el-icon>
          刷新
        </el-button>
      </div>
    </div>

    <!-- 日志列表 -->
    <el-card>
      <el-table
        :data="logList"
        v-loading="loading"
        stripe
        style="width: 100%"
      >
        <el-table-column prop="id" label="日志ID" width="150" />
        <el-table-column prop="logType" label="日志类型" width="150" />
        <el-table-column prop="userType" label="使用者类型" width="100">
          <template #default="{ row }">
            <el-tag>{{ getUserTypeText(row.userType) }}</el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="level" label="级别" width="100">
          <template #default="{ row }">
            <el-tag :type="getLevelType(row.level)">
              {{ getLevelText(row.level) }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="message" label="日志内容" min-width="200" show-overflow-tooltip />
        <el-table-column prop="module" label="模块名称" min-width="200" show-overflow-tooltip />
        <el-table-column prop="operation" label="操作描述" min-width="200" show-overflow-tooltip />
        <el-table-column prop="details" label="详细内容" min-width="200" show-overflow-tooltip>
          <template #default="{ row }">
            <div class="details-cell">
              <div class="details-text">{{ formatDetails(row.details) }}</div>
              <div v-if="hasContainerNo(row.details)" class="container-indicator">
                <el-tag size="small" type="info">含容器号</el-tag>
              </div>
            </div>
          </template>
        </el-table-column>
        <el-table-column prop="userId" label="操作人员ID" min-width="200" show-overflow-tooltip />
        <el-table-column prop="ipAddress" label="IP地址" min-width="200" show-overflow-tooltip />
        <el-table-column prop="createTime" label="创建时间" min-width="200" show-overflow-tooltip />
        <el-table-column label="操作" width="100" fixed="right">
          <template #default="{ row }">
            <el-button 
              type="text" 
              size="small" 
              @click="handleView(row)"
            >
              查看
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

    <!-- 日志详情对话框 -->
    <el-dialog
      v-model="detailVisible"
      :title="detailDialogTitle"
      width="900px"
      class="log-detail-dialog"
    >
      <div v-if="currentLog" class="log-detail">
        <el-tabs v-model="activeTab" class="detail-tabs">
          <!-- 基本信息标签页 -->
          <el-tab-pane label="基本信息" name="basic">
            <div class="basic-info-grid">
              <div class="info-item">
                <label>日志ID：</label>
                <span>{{ currentLog.id }}</span>
              </div>
              <div class="info-item">
                <label>日志类型：</label>
                <span>{{ currentLog.logType }}</span>
              </div>
              <div class="info-item">
                <label>使用者类型：</label>
                <el-tag>{{ getUserTypeText(currentLog.userType) }}</el-tag>
              </div>
              <div class="info-item">
                <label>级别：</label>
                <el-tag :type="getLevelType(currentLog.level)">
                  {{ getLevelText(currentLog.level) }}
                </el-tag>
              </div>
              <div class="info-item full-width">
                <label>日志内容：</label>
                <div class="auto-wrap-content">{{ currentLog.message }}</div>
              </div>
              <div class="info-item full-width">
                <label>模块名称：</label>
                <span>{{ currentLog.module }}</span>
              </div>
              <div class="info-item full-width">
                <label>操作描述：</label>
                <span>{{ currentLog.operation }}</span>
              </div>
              <div class="info-item">
                <label>操作人员ID：</label>
                <div class="user-id-cell">
                  <span>{{ currentLog.userId }}</span>
                  <el-button 
                    type="text" 
                    size="small" 
                    @click="searchByUserId(currentLog.userId)"
                    class="search-user-btn"
                  >
                    <el-icon><Search /></el-icon>
                    搜索
                  </el-button>
                </div>
              </div>
              <div class="info-item">
                <label>IP地址：</label>
                <span>{{ currentLog.ipAddress }}</span>
              </div>
              <div class="info-item">
                <label>创建时间：</label>
                <span>{{ formatDateTime(currentLog.createTime) }}</span>
              </div>
            </div>
          </el-tab-pane>

          <!-- 详细内容标签页 -->
          <el-tab-pane label="详细内容" name="details">
            <div class="details-content">
              <div class="content-actions">
                <el-button 
                  type="primary" 
                  size="small" 
                  @click="copyDetails"
                >
                  复制内容
                </el-button>
                <el-button 
                  type="success" 
                  size="small" 
                  @click="formatDetailsContent"
                >
                  格式化
                </el-button>
              </div>
              <div class="details-editor">
                <el-input
                  v-model="detailsContent"
                  type="textarea"
                  :rows="20"
                  readonly
                  resize="none"
                  class="details-textarea"
                />
              </div>
            </div>
          </el-tab-pane>

          <!-- 容器号信息标签页 -->
          <el-tab-pane label="容器号信息" name="container" v-if="hasContainerInfo">
            <div class="container-info">
              <div class="content-actions">
                <el-button 
                  type="primary" 
                  size="small" 
                  @click="copyContainerInfo"
                >
                  复制容器号
                </el-button>
              </div>
              <div class="container-list">
                <el-table :data="containerList" border stripe size="small">
                  <el-table-column prop="containerNo" label="容器号" min-width="200" />
                  <el-table-column prop="field" label="所在字段" width="120" />
                  <el-table-column label="操作" width="100">
                    <template #default="{ row }">
                      <el-button 
                        type="text" 
                        size="small" 
                        @click="searchByContainerNo(row.containerNo)"
                      >
                        搜索同类
                      </el-button>
                    </template>
                  </el-table-column>
                </el-table>
              </div>
            </div>
          </el-tab-pane>
        </el-tabs>
      </div>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted, reactive, computed } from 'vue'
import { ElMessage } from 'element-plus'
import { User, Search } from '@element-plus/icons-vue'
import { faultApi } from '@/api'
import type { log } from '@/types'

const dateRange = ref<[Date, Date] | null>(null)
// 响应式数据
const loading = ref(false)
const logList = ref<log[]>([])
const detailVisible = ref(false)
const currentLog = ref<log | null>(null)
const activeTab = ref('basic')
const detailsContent = ref('')
const containerList = ref<{containerNo: string, field: string}[]>([])

// 搜索表单
const searchForm = reactive({
  level: '',
  containerNo: '',
  userId: ''
})

// 分页
const pagination = reactive({
  page: 1,
  pageSize: 10,
  total: 0
})

// 计算属性
const detailDialogTitle = computed(() => {
  return currentLog.value ? `日志详情 - ${currentLog.value.id}` : '日志详情'
})

const hasContainerInfo = computed(() => {
  return containerList.value.length > 0
})

// 工具函数：使用者类型映射
const getUserTypeText = (type: string) => {
  const map: Record<string, string> = {
    web: 'Web端',
  }
  return map[type] || type
}

// 工具函数：级别显示文本
// nan_T 2026-09-23: 级别键对齐后端 AddWebLog 实际写入大写值，兼容旧小写数据
const getLevelText = (level: string) => {
  const map: Record<string, string> = {
    DEBUG: '调试', INFO: '信息', WARN: '警告', ERROR: '错误', FATAL: '严重',
    Info: '信息', Warn: '警告', Error: '错误', Fatal: '严重',
    info: '信息', warning: '警告', error: '错误', critical: '严重'
  }
  return map[level] || level
}

// 工具函数：级别对应标签类型
const getLevelType = (level: string) => {
  const map: Record<string, string> = {
    DEBUG: 'info', INFO: 'info', WARN: 'warning', ERROR: 'danger', FATAL: 'danger',
    Info: 'info', Warn: 'warning', Error: 'danger', Fatal: 'danger',
    info: 'info', warning: 'warning', error: 'danger', critical: 'danger'
  }
  return map[level] || 'info'
}

// 格式化日期时间
const formatDateTime = (dateTime: string) => {
  if (!dateTime) return ''
  try {
    return new Date(dateTime).toLocaleString('zh-CN', {
      year: 'numeric',
      month: '2-digit',
      day: '2-digit',
      hour: '2-digit',
      minute: '2-digit',
      second: '2-digit'
    })
  } catch (e) {
    return dateTime
  }
}

// 格式化Details显示
const formatDetails = (details: string) => {
  if (!details) return ''
  return details.length > 100 ? details.substring(0, 100) + '...' : details
}

// 检查是否包含容器号
const hasContainerNo = (details: string) => {
  return extractContainerNos(details).length > 0
}

// 提取容器号
const extractContainerNos = (details: string) => {
  const containerNos: {containerNo: string, field: string}[] = []
  if (!details) return containerNos
  
  const patterns = [
    { regex: /"containerNo"\s*:\s*"([^"]+)"/g, field: 'containerNo' },
    { regex: /"containerNo"\s*:\s*'([^']+)'/g, field: 'containerNo' },
    { regex: /"container"\s*:\s*"([^"]+)"/g, field: 'container' },
    { regex: /"ContainerNo"\s*:\s*"([^"]+)"/g, field: 'ContainerNo' },
    { regex: /containerNo[=:]\s*([^\s,&]+)/g, field: 'containerNo' },
    { regex: /容器号[：:]\s*([^\s]+)/g, field: '容器号' },
  ]
  
  patterns.forEach(pattern => {
    const matches = details.matchAll(pattern.regex)
    for (const match of matches) {
      if (match[1] && match[1].length > 0) {
        containerNos.push({
          containerNo: match[1],
          field: pattern.field
        })
      }
    }
  })
  
  return containerNos
}

// 数据加载
const loadData = async () => {
  loading.value = true
  try {
    const params = {
      startDate: dateRange.value?.[0]?.toISOString(),
      endDate: dateRange.value?.[1]?.toISOString(),
      page: pagination.page,
      pageSize: pagination.pageSize,
      level: searchForm.level,
      containerNo: searchForm.containerNo,
      userId: searchForm.userId
    }
    const response = await faultApi.getwcsapilogList(params) // 注意 API 方法名
    logList.value = response.data.list
    pagination.total = response.data.total
  } catch (error) {
    console.error('加载日志列表失败:', error)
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

const handleReset = () => {
  searchForm.level = ''
  searchForm.containerNo = ''
  searchForm.userId = ''
  pagination.page = 1
  loadData()
}

const handleDateChange = () => {
  handleSearch()
}

const handleRefresh = () => {
  loadData()
}

const handleView = (row: log) => {
  currentLog.value = row
  detailsContent.value = row.details || ''
  containerList.value = extractContainerNos(row.details || '')
  activeTab.value = 'basic'
  detailVisible.value = true
}

// 根据容器号搜索
const searchByContainerNo = (containerNo: string) => {
  searchForm.containerNo = containerNo
  handleSearch()
  detailVisible.value = false
}

// 根据操作人员ID搜索
const searchByUserId = (userId: string) => {
  searchForm.userId = userId
  handleSearch()
  detailVisible.value = false
}

// 复制功能
const copyDetails = async () => {
  try {
    await navigator.clipboard.writeText(detailsContent.value)
    ElMessage.success('内容已复制到剪贴板')
  } catch (err) {
    console.error('复制失败:', err)
    ElMessage.error('复制失败')
  }
}

const copyContainerInfo = async () => {
  const containerText = containerList.value.map(item => 
    `${item.containerNo} (${item.field})`
  ).join('\n')
  
  try {
    await navigator.clipboard.writeText(containerText)
    ElMessage.success('容器号信息已复制到剪贴板')
  } catch (err) {
    console.error('复制失败:', err)
    ElMessage.error('复制失败')
  }
}

// 格式化详情内容
const formatDetailsContent = () => {
  try {
    const parsed = JSON.parse(detailsContent.value)
    detailsContent.value = JSON.stringify(parsed, null, 2)
    ElMessage.success('内容已格式化')
  } catch (e) {
    ElMessage.warning('内容不是有效的JSON格式')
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
.log-management {
  padding: 0;
}

.log-management h1 {
  margin: 0 0 20px 0;
  color: #333;
  font-size: 24px;
  font-weight: 500;
}

.toolbar {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 20px;
}

.toolbar-left {
  display: flex;
  gap: 12px;
  align-items: center;
  flex-wrap: wrap;
}

.toolbar-right {
  display: flex;
  gap: 12px;
}

.pagination-container {
  display: flex;
  justify-content: center;
  margin-top: 20px;
}

.log-detail-dialog {
  max-height: 90vh;
}

.log-detail {
  padding: 0;
}

.detail-tabs {
  min-height: 500px;
}

.basic-info-grid {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 16px;
  padding: 16px 0;
}

.info-item {
  display: flex;
  align-items: flex-start;
  gap: 8px;
}

.info-item label {
  font-weight: 500;
  color: #606266;
  min-width: 100px;
  text-align: right;
  line-height: 32px;
}

.info-item span {
  line-height: 32px;
  word-break: break-all;
}

.info-item.full-width {
  grid-column: 1 / -1;
}

.user-id-cell {
  display: flex;
  align-items: center;
  gap: 8px;
}

.search-user-btn {
  margin-left: 8px;
  padding: 2px 8px;
}

.content-actions {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 16px;
  padding: 0 8px;
}

.details-editor {
  padding: 0 8px;
}

.details-textarea {
  font-family: 'Monaco', 'Menlo', 'Ubuntu Mono', monospace;
  font-size: 13px;
  line-height: 1.5;
}

.container-list {
  padding: 0 8px;
}

.auto-wrap-content {
  white-space: pre-wrap;
  word-break: break-word;
  word-wrap: break-word;
  line-height: 1.5;
  padding: 8px 12px;
  background: #f8f9fa;
  border-radius: 4px;
  border: 1px solid #e9ecef;
  margin-top: 4px;
}

.details-cell {
  display: flex;
  flex-direction: column;
  gap: 4px;
}

.details-text {
  word-break: break-all;
}

.container-indicator {
  display: flex;
  justify-content: flex-start;
}

@media (max-width: 1200px) {
  .toolbar-left {
    flex-direction: column;
    align-items: flex-start;
  }
  
  .toolbar-left > * {
    width: 100%;
  }
  
  .basic-info-grid {
    grid-template-columns: 1fr;
  }
}
</style>