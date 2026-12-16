<template>
  <div class="log-management">
    <h1>WEB日志管理</h1>
    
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
          <!-- nan_T 2026-09-23: level 对齐后端 AddWebLog 实际写入的大写值 INFO/ERROR/WARN/DEBUG/FATAL；移除 Log/Task（这是 Module 字段值，不是 level） -->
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
const loading = ref(false)
const logList = ref<log[]>([])
const detailVisible = ref(false)
const currentLog = ref<log | null>(null)
const activeTab = ref('basic')
const detailsContent = ref('')
const containerList = ref<{containerNo: string, field: string}[]>([])

const searchForm = reactive({
  level: '',
  containerNo: '',
  userId: ''
})

const pagination = reactive({
  page: 1,
  pageSize: 10,
  total: 0
})

const detailDialogTitle = computed(() => {
  return currentLog.value ? `日志详情 - ${currentLog.value.id}` : '日志详情'
})

const hasContainerInfo = computed(() => {
  return containerList.value.length > 0
})

// 工具函数（与第一个组件完全相同，可复用）
const getUserTypeText = (type: string) => {
  const map: Record<string, string> = { web: 'Web端' }
  return map[type] || type
}

// nan_T 2026-09-23: level 文案/样式对齐后端 AddWebLog 大写值 INFO/ERROR/WARN/DEBUG/FATAL；
//                  同时兼容旧数据小写 info/warning/error 与 critical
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

const formatDateTime = (dateTime: string) => {
  if (!dateTime) return ''
  try {
    return new Date(dateTime).toLocaleString('zh-CN', {
      year: 'numeric', month: '2-digit', day: '2-digit',
      hour: '2-digit', minute: '2-digit', second: '2-digit'
    })
  } catch { return dateTime }
}

const formatDetails = (details: string) => {
  if (!details) return ''
  return details.length > 100 ? details.substring(0, 100) + '...' : details
}

const hasContainerNo = (details: string) => extractContainerNos(details).length > 0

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
        containerNos.push({ containerNo: match[1], field: pattern.field })
      }
    }
  })
  return containerNos
}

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
    const response = await faultApi.getweblogList(params) // WEB 日志 API
    logList.value = response.data.list
    pagination.total = response.data.total
  } catch (error) {
    console.error('加载日志列表失败:', error)
    ElMessage.error('加载数据失败')
  } finally {
    loading.value = false
  }
}

const handleSearch = () => { pagination.page = 1; loadData() }
const handleReset = () => {
  searchForm.level = ''; searchForm.containerNo = ''; searchForm.userId = ''
  pagination.page = 1; loadData()
}
const handleDateChange = () => handleSearch()
const handleRefresh = () => loadData()

const handleView = (row: log) => {
  currentLog.value = row
  detailsContent.value = row.details || ''
  containerList.value = extractContainerNos(row.details || '')
  activeTab.value = 'basic'
  detailVisible.value = true
}

const searchByContainerNo = (containerNo: string) => {
  searchForm.containerNo = containerNo; handleSearch(); detailVisible.value = false
}
const searchByUserId = (userId: string) => {
  searchForm.userId = userId; handleSearch(); detailVisible.value = false
}

const copyDetails = async () => {
  try { await navigator.clipboard.writeText(detailsContent.value); ElMessage.success('内容已复制') }
  catch { ElMessage.error('复制失败') }
}
const copyContainerInfo = async () => {
  const containerText = containerList.value.map(item => `${item.containerNo} (${item.field})`).join('\n')
  try { await navigator.clipboard.writeText(containerText); ElMessage.success('容器号信息已复制') }
  catch { ElMessage.error('复制失败') }
}
const formatDetailsContent = () => {
  try { detailsContent.value = JSON.stringify(JSON.parse(detailsContent.value), null, 2); ElMessage.success('已格式化') }
  catch { ElMessage.warning('不是有效的JSON格式') }
}

const handleSizeChange = (size: number) => { pagination.pageSize = size; pagination.page = 1; loadData() }
const handleCurrentChange = (page: number) => { pagination.page = page; loadData() }

onMounted(() => loadData())
</script>

<style scoped>
/* 样式与第一个组件完全相同，此处省略以节省篇幅，实际使用时请复制第一个组件的样式部分 */
</style>