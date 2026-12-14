<template>
  <div class="wms-report">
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
          @change="handleSearch"
        />
        <el-select v-model="resultFilter" placeholder="上报结果" style="width: 130px;" clearable @change="handleSearch">
          <el-option label="全部结果" value="" />
          <el-option label="成功" value="succe" />
          <el-option label="失败" value="fail" />
        </el-select>
        <el-select v-model="categoryFilter" placeholder="记录类别" style="width: 130px;" clearable @change="handleSearch">
          <el-option label="全部类别" value="" />
          <el-option label="上报成功" value="上报" />
          <el-option label="失败补发" value="补发" />
        </el-select>
        <el-input
          v-model="searchKeyword"
          placeholder="搜索任务ID/消息类型/容器号"
          style="width: 240px;"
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
        <el-button @click="loadData">
          <el-icon><Refresh /></el-icon>
          刷新
        </el-button>
      </div>
    </div>

    <div class="search-result-info">
      <el-text type="info">共找到 {{ pagination.total }} 条记录（来源：retry_messages 中 WMS/TES 接口调用记录）</el-text>
    </div>

    <el-card>
      <template #header>
        <span>WMS上报记录</span>
      </template>
      <el-table :data="reportList" v-loading="loading" style="width: 100%">
        <el-table-column prop="wmsTaskID" label="WMS任务ID/业务键" width="180" show-overflow-tooltip />
        <el-table-column prop="messType" label="消息类型" width="180" show-overflow-tooltip />
        <el-table-column label="类别" width="100">
          <template #default="{ row }">
            <el-tag size="small" :type="row.category === '上报' ? 'success' : 'warning'">{{ row.category || '-' }}</el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="loadUnitId" label="容器号" width="140" show-overflow-tooltip />
        <el-table-column prop="operationName" label="调用方法" width="180" show-overflow-tooltip />
        <el-table-column label="结果" width="90">
          <template #default="{ row }">
            <el-tag size="small" :type="row.reportResult === 'succe' ? 'success' : 'danger'">
              {{ row.reportResult === 'succe' ? '成功' : '失败' }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column label="重发次数" width="100">
          <template #default="{ row }">{{ row.retryCount }} / {{ row.maxRetry }}</template>
        </el-table-column>
        <el-table-column prop="resultDesc" label="结果描述" min-width="200" show-overflow-tooltip />
        <el-table-column label="上报时间" width="170">
          <template #default="{ row }">{{ formatTime(row.createTime) }}</template>
        </el-table-column>
        <el-table-column label="操作" width="130" fixed="right">
          <template #default="{ row }">
            <el-button type="text" size="small" @click="handleViewDetail(row)">详情</el-button>
            <el-button type="text" size="small" :disabled="row.status === 1" @click="handleRetry(row)">重发</el-button>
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

    <!-- 详情弹窗 -->
    <el-dialog v-model="detailVisible" title="上报记录详情" width="760px">
      <el-descriptions :column="2" border>
        <el-descriptions-item label="WMS任务ID/业务键">{{ detailRow.wmsTaskID || '-' }}</el-descriptions-item>
        <el-descriptions-item label="消息类型">{{ detailRow.messType || '-' }}</el-descriptions-item>
        <el-descriptions-item label="类别">{{ detailRow.category || '-' }}</el-descriptions-item>
        <el-descriptions-item label="容器号">{{ detailRow.loadUnitId || '-' }}</el-descriptions-item>
        <el-descriptions-item label="上报结果">
          <el-tag size="small" :type="detailRow.reportResult === 'succe' ? 'success' : 'danger'">
            {{ detailRow.reportResult === 'succe' ? '成功' : '失败' }}
          </el-tag>
        </el-descriptions-item>
        <el-descriptions-item label="重发次数">{{ detailRow.retryCount }} / {{ detailRow.maxRetry }}</el-descriptions-item>
        <el-descriptions-item label="上报时间" :span="2">{{ formatTime(detailRow.createTime) }}</el-descriptions-item>
        <el-descriptions-item label="结果描述" :span="2">{{ detailRow.resultDesc || '-' }}</el-descriptions-item>
        <el-descriptions-item label="请求报文" :span="2">
          <pre v-if="!editMode" class="json-block">{{ formatJson(detailRow.requestJson) }}</pre>
          <el-input
            v-else
            v-model="editedJson"
            type="textarea"
            :rows="14"
            placeholder="请输入修改后的请求报文（JSON）"
            style="font-family: monospace;"
          />
        </el-descriptions-item>
      </el-descriptions>
      <template #footer>
        <el-button @click="detailVisible = false">关闭</el-button>
        <el-button v-if="!editMode" @click="startEdit">编辑报文</el-button>
        <el-button v-if="editMode" @click="editMode = false">取消编辑</el-button>
        <el-button type="primary" :loading="retrying" @click="handleRetryModified">
          {{ editMode ? '保存并重发' : '重发' }}
        </el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import { Search, Refresh } from '@element-plus/icons-vue'
import { wmsReportApi } from '@/api'

interface WmsReportRecord {
  id: number
  wmsTaskID?: string
  messType?: string
  category?: string
  loadUnitId?: string
  operationName?: string
  reportResult?: string
  resultDesc?: string
  requestJson?: string
  createTime?: string
  retryCount?: number
  maxRetry?: number
  status?: number
}

const loading = ref(false)
const retrying = ref(false)
const reportList = ref<WmsReportRecord[]>([])
const dateRange = ref<[Date, Date] | null>(null)
const resultFilter = ref('')
const categoryFilter = ref('')
const searchKeyword = ref('')

const pagination = reactive({
  page: 1,
  pageSize: 10,
  total: 0
})

const detailVisible = ref(false)
const detailRow = ref<Partial<WmsReportRecord>>({})
const editMode = ref(false)
const editedJson = ref('')

const formatTime = (time?: string) => {
  if (!time) return '-'
  return time.replace('T', ' ').substring(0, 19)
}

const formatJson = (json?: string) => {
  if (!json) return '-'
  try {
    return JSON.stringify(JSON.parse(json), null, 2)
  } catch {
    return json
  }
}

const loadData = async () => {
  loading.value = true
  try {
    const params: any = {
      page: pagination.page,
      pageSize: pagination.pageSize,
      startDate: dateRange.value?.[0]?.toISOString(),
      endDate: dateRange.value?.[1]?.toISOString(),
      category: categoryFilter.value,
      reportResult: resultFilter.value,
      keyword: searchKeyword.value
    }
    Object.keys(params).forEach(key => {
      if (params[key] === '' || params[key] === null || params[key] === undefined) delete params[key]
    })

    const response = await wmsReportApi.getList(params)
    reportList.value = response.data.list || []
    pagination.total = response.data.total || 0
  } catch (error) {
    console.error('加载WMS上报记录失败:', error)
    ElMessage.error('加载WMS上报记录失败')
  } finally {
    loading.value = false
  }
}

const handleSearch = () => {
  pagination.page = 1
  loadData()
}

const handleReset = () => {
  dateRange.value = null
  resultFilter.value = ''
  categoryFilter.value = ''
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

const handleViewDetail = (row: WmsReportRecord) => {
  detailRow.value = row
  editMode.value = false
  editedJson.value = row.requestJson || ''
  detailVisible.value = true
}

const startEdit = () => {
  editedJson.value = formatJson(detailRow.value.requestJson)
  editMode.value = true
}

const handleRetry = async (row: WmsReportRecord) => {
  try {
    await ElMessageBox.confirm('确定要重新发送该条上报记录吗？', '确认重发', {
      confirmButtonText: '确定',
      cancelButtonText: '取消',
      type: 'warning'
    })
    await wmsReportApi.retry(row.id)
    ElMessage.success('已提交重发')
    loadData()
  } catch (error: any) {
    if (error !== 'cancel') {
      ElMessage.error(error?.response?.data?.message || '重发失败')
    }
  }
}

const handleRetryModified = async () => {
  if (!editMode.value) {
    if (detailRow.value.id) {
      await handleRetry(detailRow.value as WmsReportRecord)
    }
    return
  }

  try {
    JSON.parse(editedJson.value)
  } catch {
    ElMessage.error('请求报文不是有效的 JSON')
    return
  }

  try {
    retrying.value = true
    await wmsReportApi.retryModified(detailRow.value.id as number, editedJson.value)
    ElMessage.success('已修改报文并重发')
    detailVisible.value = false
    loadData()
  } catch (error: any) {
    ElMessage.error(error?.response?.data?.message || '重发失败')
  } finally {
    retrying.value = false
  }
}

onMounted(() => {
  loadData()
})
</script>

<style scoped>
.wms-report { padding: 0; }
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
.json-block {
  max-height: 320px;
  overflow: auto;
  margin: 0;
  padding: 12px;
  background: #f5f7fa;
  border-radius: 4px;
  font-size: 12px;
  white-space: pre-wrap;
  word-break: break-all;
}
</style>
