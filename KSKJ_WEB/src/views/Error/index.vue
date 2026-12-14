<template>
  <div class="retry-page">
    <h1>异常处理 - 失败消息重发</h1>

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
        <el-select v-model="sourceFilter" placeholder="消息来源" style="width: 130px;" clearable @change="handleSearch">
          <el-option label="全部来源" value="" />
          <el-option label="PLC指令" value="PLC" />
          <el-option label="API请求" value="API" />
        </el-select>
        <el-select v-model="statusFilter" placeholder="重发状态" style="width: 130px;" clearable @change="handleSearch">
          <el-option label="全部状态" value="" />
          <el-option label="待重发" :value="0" />
          <el-option label="已成功" :value="1" />
          <el-option label="已死信" :value="2" />
        </el-select>
        <el-input
          v-model="searchKeyword"
          placeholder="搜索业务键/消息类型/地址"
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
      <el-text type="info">共找到 {{ pagination.total }} 条失败消息记录</el-text>
    </div>

    <el-card>
      <template #header>
        <span>失败消息重发表（retry_messages）</span>
      </template>
      <el-table :data="messageList" v-loading="loading" style="width: 100%">
        <el-table-column prop="id" label="ID" width="80" />
        <el-table-column label="来源" width="100">
          <template #default="{ row }">
            <el-tag size="small" :type="row.source === 'PLC' ? 'warning' : 'primary'">
              {{ row.source === 'PLC' ? 'PLC指令' : 'API请求' }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="msgType" label="消息类型" width="160" show-overflow-tooltip />
        <el-table-column prop="bizKey" label="业务键" width="180" show-overflow-tooltip />
        <el-table-column prop="targetUrl" label="目标地址" min-width="220" show-overflow-tooltip />
        <el-table-column label="状态" width="100">
          <template #default="{ row }">
            <el-tag size="small" :type="getStatusType(row.status)">{{ getStatusText(row.status) }}</el-tag>
          </template>
        </el-table-column>
        <el-table-column label="重发次数" width="100">
          <template #default="{ row }">{{ row.retryCount }} / {{ row.maxRetry }}</template>
        </el-table-column>
        <el-table-column prop="lastError" label="最近错误" min-width="220" show-overflow-tooltip />
        <el-table-column prop="nextRetryTime" label="下次重发时间" width="170" />
        <el-table-column prop="createTime" label="创建时间" width="170" />
        <el-table-column label="操作" width="150" fixed="right">
          <template #default="{ row }">
            <el-button type="text" size="small" @click="handleView(row)">详情</el-button>
            <el-button
              type="text"
              size="small"
              :disabled="row.status === 1"
              @click="handleRetry(row)"
            >
              立即重发
            </el-button>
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
    <el-dialog v-model="detailVisible" title="失败消息详情" width="760px">
      <el-descriptions :column="2" border>
        <el-descriptions-item label="记录ID">{{ currentRow.id }}</el-descriptions-item>
        <el-descriptions-item label="来源">{{ currentRow.source }}</el-descriptions-item>
        <el-descriptions-item label="消息类型">{{ currentRow.msgType || '-' }}</el-descriptions-item>
        <el-descriptions-item label="业务键">{{ currentRow.bizKey || '-' }}</el-descriptions-item>
        <el-descriptions-item label="状态">{{ getStatusText(currentRow.status) }}</el-descriptions-item>
        <el-descriptions-item label="重发次数">{{ currentRow.retryCount }} / {{ currentRow.maxRetry }}</el-descriptions-item>
        <el-descriptions-item label="目标地址" :span="2">{{ currentRow.targetUrl || '-' }}</el-descriptions-item>
        <el-descriptions-item label="最近错误" :span="2">{{ currentRow.lastError || '-' }}</el-descriptions-item>
        <el-descriptions-item label="报文内容" :span="2">
          <pre class="json-block">{{ formatJson(currentRow.payload) }}</pre>
        </el-descriptions-item>
      </el-descriptions>
      <template #footer>
        <el-button @click="detailVisible = false">关闭</el-button>
        <el-button type="warning" :disabled="currentRow.status === 2" @click="handleDiscard">
          标记死信
        </el-button>
        <el-button type="primary" :disabled="currentRow.status === 1" @click="handleRetry(currentRow)">
          立即重发
        </el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import { Search, Refresh } from '@element-plus/icons-vue'
import { faultApi } from '@/api'

const loading = ref(false)
const messageList = ref<any[]>([])
const dateRange = ref<[Date, Date] | null>(null)
const sourceFilter = ref('')
const statusFilter = ref<number | ''>('')
const searchKeyword = ref('')

const pagination = reactive({
  page: 1,
  pageSize: 10,
  total: 0
})

const detailVisible = ref(false)
const currentRow = ref<any>({})

const getStatusText = (status: number) => {
  const map: Record<number, string> = { 0: '待重发', 1: '已成功', 2: '已死信' }
  return map[status] ?? String(status ?? '-')
}

const getStatusType = (status: number) => {
  const map: Record<number, string> = { 0: 'warning', 1: 'success', 2: 'danger' }
  return map[status] ?? 'info'
}

const formatJson = (payload: string) => {
  if (!payload) return '-'
  try {
    return JSON.stringify(JSON.parse(payload), null, 2)
  } catch {
    return payload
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
      source: sourceFilter.value,
      status: statusFilter.value,
      keyword: searchKeyword.value
    }
    Object.keys(params).forEach(key => {
      if (params[key] === '' || params[key] === null || params[key] === undefined) delete params[key]
    })
    const response = await faultApi.getRetryMessages(params)
    messageList.value = response.data.list || []
    pagination.total = response.data.total || 0
  } catch (error) {
    console.error('加载失败消息失败:', error)
    ElMessage.error('加载失败消息失败')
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
  sourceFilter.value = ''
  statusFilter.value = ''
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

const handleView = (row: any) => {
  currentRow.value = row
  detailVisible.value = true
}

const handleRetry = async (row: any) => {
  try {
    await ElMessageBox.confirm(
      `确定要立即重发该条${row.source === 'PLC' ? 'PLC指令' : 'API请求'}吗？`,
      '确认重发',
      { confirmButtonText: '确定', cancelButtonText: '取消', type: 'warning' }
    )
    await faultApi.retryMessage(row.id)
    ElMessage.success('已提交重发')
    detailVisible.value = false
    loadData()
  } catch (error: any) {
    if (error !== 'cancel') {
      ElMessage.error(error?.response?.data?.message || '重发失败')
    }
  }
}

const handleDiscard = async () => {
  try {
    await ElMessageBox.confirm('确定将该消息标记为死信、不再自动重发吗？', '确认', {
      confirmButtonText: '确定',
      cancelButtonText: '取消',
      type: 'warning'
    })
    await faultApi.discardMessage(currentRow.value.id)
    ElMessage.success('已标记为死信')
    detailVisible.value = false
    loadData()
  } catch (error: any) {
    if (error !== 'cancel') {
      ElMessage.error(error?.response?.data?.message || '操作失败')
    }
  }
}

onMounted(() => {
  loadData()
})
</script>

<style scoped>
.retry-page { padding: 0; }
h1 { margin: 0 0 20px 0; color: #333; font-size: 24px; font-weight: 500; }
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
