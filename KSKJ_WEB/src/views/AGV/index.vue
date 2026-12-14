<template>
  <div class="agv-management">
    <!-- 页面头部 -->
    <div class="page-header">
      <h1>AGV管理中心</h1>
      <div class="header-actions">
        <!-- <el-button type="primary" @click="handleAdd">
          <el-icon><Plus /></el-icon>
          添加AGV
        </el-button> -->
        <el-button @click="handleRefresh">
          <el-icon><Refresh /></el-icon>
          刷新
        </el-button>
      </div>
    </div>

    <!-- 统计卡片 -->
    <!-- nan_T 2026-09-23: 卡片对齐后端 TesAgv.status 状态码 0-5（0-离线/1-在线空闲/2-工作中/3-充电中/4-故障/5-维护中） -->
    <el-row :gutter="20" class="stats-row">
      <el-col :span="4">
        <el-card class="stats-card">
          <div class="stats-content">
            <div class="stats-icon offline">
              <el-icon size="24"><Truck /></el-icon>
            </div>
            <div class="stats-info">
              <div class="stats-number">{{ agvStats['0'] }}</div>
              <div class="stats-label">离线</div>
            </div>
          </div>
        </el-card>
      </el-col>
      <el-col :span="4">
        <el-card class="stats-card">
          <div class="stats-content">
            <div class="stats-icon online">
              <el-icon size="24"><Clock /></el-icon>
            </div>
            <div class="stats-info">
              <div class="stats-number">{{ agvStats['1'] }}</div>
              <div class="stats-label">在线空闲</div>
            </div>
          </div>
        </el-card>
      </el-col>
      <el-col :span="4">
        <el-card class="stats-card">
          <div class="stats-content">
            <div class="stats-icon working">
              <el-icon size="24"><Loading /></el-icon>
            </div>
            <div class="stats-info">
              <div class="stats-number">{{ agvStats['2'] }}</div>
              <div class="stats-label">工作中</div>
            </div>
          </div>
        </el-card>
      </el-col>
      <el-col :span="4">
        <el-card class="stats-card">
          <div class="stats-content">
            <div class="stats-icon charging">
              <el-icon size="24"><Lightning /></el-icon>
            </div>
            <div class="stats-info">
              <div class="stats-number">{{ agvStats['3'] }}</div>
              <div class="stats-label">充电中</div>
            </div>
          </div>
        </el-card>
      </el-col>
      <el-col :span="4">
        <el-card class="stats-card">
          <div class="stats-content">
            <div class="stats-icon error">
              <el-icon size="24"><Warning /></el-icon>
            </div>
            <div class="stats-info">
              <div class="stats-number">{{ agvStats['4'] }}</div>
              <div class="stats-label">故障</div>
            </div>
          </div>
        </el-card>
      </el-col>
      <el-col :span="4">
        <el-card class="stats-card">
          <div class="stats-content">
            <div class="stats-icon maintenance">
              <el-icon size="24"><Tools /></el-icon>
            </div>
            <div class="stats-info">
              <div class="stats-number">{{ agvStats['5'] }}</div>
              <div class="stats-label">维护中</div>
            </div>
          </div>
        </el-card>
      </el-col>
    </el-row>

    <!-- 工具栏 -->
    <el-card class="toolbar-card">
      <div class="toolbar">
        <div class="toolbar-left">
          <el-input
            v-model="searchForm.keyword"
            placeholder="搜索AGV名称或ID"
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
            <!-- nan_T 2026-09-23: 状态码对齐后端 TesAgv.status 0-5 -->
            <el-option label="离线" value="0" />
            <el-option label="在线空闲" value="1" />
            <el-option label="工作中" value="2" />
            <el-option label="充电中" value="3" />
            <el-option label="故障" value="4" />
            <el-option label="维护中" value="5" />
          </el-select>
          <!-- <el-select
            v-model="searchForm.model"
            placeholder="型号筛选"
            style="width: 150px;"
            clearable
            @change="handleSearch"
          >
            <el-option label="AGV-Pro-2000" value="AGV-Pro-2000" />
            <el-option label="AGV-Lite-1500" value="AGV-Lite-1500" />
            <el-option label="AGV-Heavy-3000" value="AGV-Heavy-3000" />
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
          <el-switch
            v-model="realTimeMode"
            active-text="实时监控"
            @change="handleRealTimeModeChange"
          />
          <PermissionButton 
            permission="agv:control"
            @click="handleBatchControl"
          >
            <el-icon><Operation /></el-icon>
            批量控制
          </PermissionButton>
        </div>
      </div>
    </el-card>

    <!-- AGV列表 -->
    <el-card>
      <el-table
        ref="tableRef"
        :data="agvList"
        v-loading="loading"
        stripe
        style="width: 100%"
        @selection-change="handleSelectionChange"
      >
        <el-table-column type="selection" width="55" />
        <el-table-column prop="pssncode" label="AGV Code" width="120" fixed="left" />
        <el-table-column prop="psname" label="设备名称" width="150" />
        <!-- <el-table-column prop="model" label="型号" width="120" /> -->
        <el-table-column prop="status" label="状态" width="100">
          <template #default="{ row }">
            <el-tag :type="getStatusType(row.status)" :effect="realTimeMode ? 'dark' : 'light'">
              {{ getStatusText(row.status) }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="batterylevel" label="电量" width="150">
          <template #default="{ row }">
            <el-progress 
              :percentage="row.batterylevel" 
              :color="getBatteryColor(row.batterylevel)"
              :show-text="false"
              style="width: 80px;"
            />
            <span style="margin-left: 8px;">{{ row.batterylevel }}%</span>
          </template>
        </el-table-column>
        <el-table-column prop="ipaddress" label="ip" width="150">
        </el-table-column>
        <el-table-column prop="currentposition" label="当前位置" width="150">
        </el-table-column>
        <!-- <el-table-column prop="speed" label="速度" width="100">
          <template #default="{ row }">
            {{ row.speed }} m/s
          </template>
        </el-table-column> -->
        <!-- <el-table-column prop="temperature" label="温度" width="100">
          <template #default="{ row }">
            <span :class="getTemperatureClass(row.temperature)">
              {{ row.temperature }}°C
            </span>
          </template>
        </el-table-column> -->
        <!-- <el-table-column prop="signal" label="信号" width="100">
          <template #default="{ row }">
            <el-progress 
              :percentage="row.signal" 
              :color="getSignalColor(row.signal)"
              :show-text="false"
              size="small"
              style="width: 60px;"
            />
            <span style="margin-left: 8px;">{{ row.signal }}%</span>
          </template>
        </el-table-column> -->
        <el-table-column prop="currenttaskId" label="当前任务" width="150">
          <template #default="{ row }">
            <span v-if="row.currenttaskId">{{ row.currenttaskId }}</span>
            <span v-else style="color: #999;">无</span>
          </template>
        </el-table-column>
        <el-table-column prop="lastUpdate" label="最后更新" width="150" />
        <el-table-column label="操作" width="280" fixed="right">
          <template #default="{ row }">
            <el-button 
              type="text" 
              size="small" 
              @click="handleMonitor(row)"
            >
              监控
            </el-button>
            <!-- <el-button 
              type="text" 
              size="small" 
              @click="handleView(row)"
            >
              详情
            </el-button> -->
            <el-dropdown 
              v-if="authStore.hasPermission('agv:control')"
              @command="(command) => handleControl(row, command)"
            >
              <el-button type="text" size="small">
                控制<el-icon><ArrowDown /></el-icon>
              </el-button>
              <template #dropdown>
                <el-dropdown-menu>
                  <!-- nan_T 2026-09-23: 状态码对齐后端 0-5 -->
                  <el-dropdown-item command="start" :disabled="row.status === '2'">
                    启动
                  </el-dropdown-item>
                  <el-dropdown-item command="stop" :disabled="row.status === '0'">
                    停止
                  </el-dropdown-item>
                  <el-dropdown-item command="pause" :disabled="row.status !== '2'">
                    暂停
                  </el-dropdown-item>
                  <el-dropdown-item command="charge" :disabled="row.status === '3'">
                    充电
                  </el-dropdown-item>
                  <el-dropdown-item command="emergency_stop" divided>
                    急停
                  </el-dropdown-item>
                  <el-dropdown-item command="reset">
                    重置
                  </el-dropdown-item>
                </el-dropdown-menu>
              </template>
            </el-dropdown>
            <PermissionButton 
              permission="agv:write"
              type="text" 
              size="small" 
              @click="handleEdit(row)"
            >
              编辑
            </PermissionButton>
            <PermissionButton 
              permission="agv:delete"
              type="text" 
              size="small" 
              style="color: #f56c6c;"
              @click="handleDelete(row)"
            >
              删除
            </PermissionButton>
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

    <!-- AGV监控对话框 -->
    <el-dialog
      v-model="monitorVisible"
      :title="`AGV监控 - ${currentAGV?.psname}`"
      width="1200px"
      :close-on-click-modal="false"
    >
      <AGVMonitor 
        v-if="monitorVisible && currentAGV" 
        :agv="currentAGV" 
        @close="monitorVisible = false"
      />
    </el-dialog>

    <!-- AGV详情对话框 -->
    <el-dialog
      v-model="detailVisible"
      title="AGV详情"
      width="800px"
    >
      <AGVDetail 
        v-if="detailVisible && currentAGV" 
        :agv="currentAGV" 
      />
    </el-dialog>

    <!-- AGV编辑对话框 -->
    <el-dialog
      v-model="editVisible"
      :title="isEdit ? '编辑AGV' : '添加AGV'"
      width="600px"
    >
      <AGVForm 
        v-if="editVisible"
        :agv="isEdit ? currentAGV : null"
        @save="handleSave"
        @cancel="editVisible = false"
      />
    </el-dialog>

    <!-- 批量控制对话框 -->
    <el-dialog
      v-model="batchControlVisible"
      title="批量控制"
      width="500px"
    >
      <div class="batch-control">
        <p>已选择 {{ selectedAGVs.length }} 台AGV设备</p>
        <el-form label-width="80px">
          <el-form-item label="控制指令">
            <el-select v-model="batchCommand" placeholder="请选择指令">
              <el-option label="启动" value="start" />
              <el-option label="停止" value="stop" />
              <el-option label="暂停" value="pause" />
              <el-option label="充电" value="charge" />
              <el-option label="重置" value="reset" />
            </el-select>
          </el-form-item>
        </el-form>
      </div>
      <template #footer>
        <el-button @click="batchControlVisible = false">取消</el-button>
        <el-button type="primary" @click="handleBatchExecute">执行</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted, reactive, computed, onUnmounted } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import { agvApi } from '@/api'
import type { TesAgv } from '@/types'
import AGVMonitor from './components/AGVMonitor.vue'
import AGVDetail from './components/AGVDetail.vue'
import AGVForm from './components/AGVForm.vue'
import PermissionButton from '@/components/PermissionButton.vue'
import { useAuthStore } from '@/stores/auth'

// 认证store
const authStore = useAuthStore()

// 响应式数据
const loading = ref(false)
const agvList = ref<TesAgv[]>([])
const detailVisible = ref(false)
const editVisible = ref(false)
const monitorVisible = ref(false)
const batchControlVisible = ref(false)
const isEdit = ref(false)
const currentAGV = ref<TesAgv | null>(null)
const realTimeMode = ref(false)
const selectedAGVs = ref<TesAgv[]>([])
const batchCommand = ref('')
const tableRef = ref()

// 定时器
let realTimeTimer: NodeJS.Timeout | null = null

// 搜索表单
const searchForm = reactive({
  keyword: '',
  status: '',
  model: ''
})

// 分页
const pagination = reactive({
  page: 1,
  pageSize: 10,
  total: 0
})

// AGV统计
// nan_T 2026-09-23: 状态键对齐后端 TesAgv.status 0-5
const agvStats = computed<Record<string, number>>(() => {
  const stats: Record<string, number> = {
    '0': 0, // 离线
    '1': 0, // 在线空闲
    '2': 0, // 工作中
    '3': 0, // 充电中
    '4': 0, // 故障
    '5': 0  // 维护中
  }

  agvList.value.forEach(agv => {
    if (agv.status in stats) {
      stats[agv.status]++
    }
  })

  return stats
})

// 工具函数
// nan_T 2026-09-23: 状态码 0-5 文案/样式映射对齐后端
const getStatusText = (status: string) => {
  const map: Record<string, string> = {
    '0': '离线',
    '1': '在线空闲',
    '2': '工作中',
    '3': '充电中',
    '4': '故障',
    '5': '维护中'
  }
  return map[status] ?? status
}

const getStatusType = (status: string) => {
  const map: Record<string, string> = {
    '0': 'info',
    '1': 'success',
    '2': 'primary',
    '3': 'warning',
    '4': 'danger',
    '5': 'warning'
  }
  return map[status] ?? 'info'
}

const getBatteryColor = (battery: number) => {
  if (battery > 60) return '#67c23a'
  if (battery > 30) return '#e6a23c'
  return '#f56c6c'
}

const getSignalColor = (signal: number) => {
  if (signal > 80) return '#67c23a'
  if (signal > 50) return '#e6a23c'
  return '#f56c6c'
}

const getTemperatureClass = (temperature: number) => {
  if (temperature > 40) return 'temperature-high'
  if (temperature > 35) return 'temperature-warning'
  return 'temperature-normal'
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
      model: searchForm.model
    }
    const response = await agvApi.getAll(params)
    console.log(response)
    agvList.value = response.data.list
    pagination.total = response.data.total
  } catch (error) {
    console.error('加载AGV列表失败:', error)
    ElMessage.error('加载数据失败')
  } finally {
    loading.value = false
  }
}

// 实时模式处理
const handleRealTimeModeChange = (value: boolean) => {
  if (value) {
    startRealTimeUpdate()
    ElMessage.success('已开启实时监控模式')
  } else {
    stopRealTimeUpdate()
    ElMessage.info('已关闭实时监控模式')
  }
}

const startRealTimeUpdate = () => {
  if (realTimeTimer) return
  realTimeTimer = setInterval(() => {
    loadData()
  }, 3000) // 每3秒更新一次
}

const stopRealTimeUpdate = () => {
  if (realTimeTimer) {
    clearInterval(realTimeTimer)
    realTimeTimer = null
  }
}

// 事件处理
const handleSearch = () => {
  pagination.page = 1
  loadData()
}

const handleReset = () => {
  searchForm.keyword = ''
  searchForm.status = ''
  searchForm.model = ''
  pagination.page = 1
  loadData()
}

const handleRefresh = () => {
  loadData()
}

const handleAdd = () => {
  isEdit.value = false
  currentAGV.value = null
  editVisible.value = true
}

const handleMonitor = (row: TesAgv) => {
  currentAGV.value = row
  monitorVisible.value = true
}

const handleView = (row: TesAgv) => {
  currentAGV.value = row
  detailVisible.value = true
}

const handleEdit = (row: TesAgv) => {
  isEdit.value = true
  currentAGV.value = row
  editVisible.value = true
}

const handleControl = async (row: TesAgv, command: string) => {
  try {
    if (command === 'emergency_stop') {
      await ElMessageBox.confirm(
        '确定要执行急停操作吗？这将立即停止AGV的所有动作。',
        '确认急停',
        {
          confirmButtonText: '确定',
          cancelButtonText: '取消',
          type: 'warning'
        }
      )
      await agvApi.emergencyStop(row.id)
    } else {
      await agvApi.control(row.id, command)
    }
    ElMessage.success(`${command}指令发送成功`)
    loadData()
  } catch (error) {
    if (error !== 'cancel') {
      console.error('控制AGV失败:', error)
      ElMessage.error('控制指令发送失败')
    }
  }
}

const handleDelete = async (row: TesAgv) => {
  try {
    await ElMessageBox.confirm(
      `确定要删除AGV "${row.psname}" 吗？`,
      '确认删除',
      {
        confirmButtonText: '确定',
        cancelButtonText: '取消',
        type: 'warning'
      }
    )
    await agvApi.delete(row.id)
    ElMessage.success('删除成功')
    loadData()
  } catch (error) {
    if (error !== 'cancel') {
      console.error('删除AGV失败:', error)
      ElMessage.error('删除失败')
    }
  }
}

const handleSave = () => {
  editVisible.value = false
  loadData()
}

const handleSelectionChange = (selection: TesAgv[]) => {
  selectedAGVs.value = selection
}

const handleBatchControl = () => {
  if (selectedAGVs.value.length === 0) {
    ElMessage.warning('请先选择要控制的AGV设备')
    return
  }
  batchControlVisible.value = true
}

const handleBatchExecute = async () => {
  if (!batchCommand.value) {
    ElMessage.warning('请选择控制指令')
    return
  }
  
  try {
    const promises = selectedAGVs.value.map(agv => 
      agvApi.control(agv.id, batchCommand.value)
    )
    await Promise.all(promises)
    ElMessage.success(`批量${batchCommand.value}指令发送成功`)
    batchControlVisible.value = false
    batchCommand.value = ''
    tableRef.value.clearSelection()
    loadData()
  } catch (error) {
    console.error('批量控制失败:', error)
    ElMessage.error('批量控制失败')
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
  // getStatus()
})

onUnmounted(() => {
  stopRealTimeUpdate()
})
</script>

<style scoped>
.agv-management {
  padding: 0;
}

.page-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 20px;
}

.page-header h1 {
  margin: 0;
  color: #333;
  font-size: 24px;
  font-weight: 500;
}

.header-actions {
  display: flex;
  gap: 12px;
}

.stats-row {
  margin-bottom: 20px;
}

.stats-card {
  height: 80px;
}

.stats-content {
  display: flex;
  align-items: center;
  height: 100%;
}

.stats-icon {
  margin-right: 16px;
  padding: 8px;
  border-radius: 8px;
}

.stats-icon.online {
  background: #f0f9ff;
  color: #1890ff;
}

/* nan_T 2026-09-23: 离线状态样式（对应 status=0） */
.stats-icon.offline {
  background: #f5f5f5;
  color: #8c8c8c;
}

.stats-icon.working {
  background: #f6ffed;
  color: #52c41a;
}

.stats-icon.charging {
  background: #fffbe6;
  color: #faad14;
}

.stats-icon.idle {
  background: #f5f5f5;
  color: #8c8c8c;
}

.stats-icon.error {
  background: #fff2f0;
  color: #ff4d4f;
}

.stats-icon.maintenance {
  background: #fff7e6;
  color: #fa8c16;
}

.stats-info {
  flex: 1;
}

.stats-number {
  font-size: 24px;
  font-weight: bold;
  color: #333;
  line-height: 1;
}

.stats-label {
  font-size: 12px;
  color: #666;
  margin-top: 4px;
}

.toolbar-card {
  margin-bottom: 20px;
}

.toolbar {
  display: flex;
  justify-content: space-between;
  align-items: center;
}

.toolbar-left {
  display: flex;
  align-items: center;
  gap: 12px;
}

.toolbar-right {
  display: flex;
  align-items: center;
  gap: 12px;
}

.pagination-container {
  display: flex;
  justify-content: center;
  margin-top: 20px;
}

.temperature-high {
  color: #ff4d4f;
  font-weight: bold;
}

.temperature-warning {
  color: #faad14;
}

.temperature-normal {
  color: #52c41a;
}

.batch-control {
  padding: 20px 0;
}

.batch-control p {
  margin-bottom: 20px;
  color: #666;
}
</style> 