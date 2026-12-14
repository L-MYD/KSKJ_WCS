<template>
  <div class="charging-management">
    <!-- 页面头部 -->
    <div class="page-header">
      <h1>充电管理中心</h1>
      <div class="header-actions">
        <el-button type="primary" @click="handleAdd">
          <el-icon><Plus /></el-icon>
          添加充电桩
        </el-button>
        <el-button @click="handleAutoSchedule">
          <el-icon><Magic /></el-icon>
          自动调度
        </el-button>
        <el-button @click="handleRefresh">
          <el-icon><Refresh /></el-icon>
          刷新
        </el-button>
      </div>
    </div>

    <!-- 统计卡片 -->
    <el-row :gutter="20" class="stats-row">
      <el-col :span="4">
        <el-card class="stats-card">
          <div class="stats-content">
            <div class="stats-icon available">
              <el-icon size="24"><Lightning /></el-icon>
            </div>
            <div class="stats-info">
              <div class="stats-number">{{ chargingStats.available }}</div>
              <div class="stats-label">可用充电桩</div>
            </div>
          </div>
        </el-card>
      </el-col>
      <el-col :span="4">
        <el-card class="stats-card">
          <div class="stats-content">
            <div class="stats-icon occupied">
              <el-icon size="24"><Loading /></el-icon>
            </div>
            <div class="stats-info">
              <div class="stats-number">{{ chargingStats.occupied }}</div>
              <div class="stats-label">充电中</div>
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
              <div class="stats-number">{{ chargingStats.maintenance }}</div>
              <div class="stats-label">维护中</div>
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
              <div class="stats-number">{{ chargingStats.error }}</div>
              <div class="stats-label">故障</div>
            </div>
          </div>
        </el-card>
      </el-col>
      <el-col :span="4">
        <el-card class="stats-card">
          <div class="stats-content">
            <div class="stats-icon schedule">
              <el-icon size="24"><Clock /></el-icon>
            </div>
            <div class="stats-info">
              <div class="stats-number">{{ scheduleStats.pending }}</div>
              <div class="stats-label">待调度</div>
            </div>
          </div>
        </el-card>
      </el-col>
      <el-col :span="4">
        <el-card class="stats-card">
          <div class="stats-content">
            <div class="stats-icon energy">
              <el-icon size="24"><Sunny /></el-icon>
            </div>
            <div class="stats-info">
              <div class="stats-number">{{ totalEnergyToday }}</div>
              <div class="stats-label">今日电量(kWh)</div>
            </div>
          </div>
        </el-card>
      </el-col>
    </el-row>

    <!-- 功能标签页 -->
    <el-card>
      <el-tabs v-model="activeTab" @tab-change="handleTabChange">
        <!-- 充电桩监控 -->
        <el-tab-pane label="充电桩监控" name="monitor">
          <div class="monitor-content">
            <!-- 工具栏 -->
            <div class="toolbar">
              <div class="toolbar-left">
                <el-input
                  v-model="searchForm.keyword"
                  placeholder="搜索充电桩名称或ID"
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
                  <el-option label="可用" value="available" />
                  <el-option label="占用" value="occupied" />
                  <el-option label="维护" value="maintenance" />
                  <el-option label="故障" value="error" />
                  <el-option label="离线" value="offline" />
                </el-select>
                <el-select
                  v-model="searchForm.model"
                  placeholder="型号筛选"
                  style="width: 150px;"
                  clearable
                  @change="handleSearch"
                >
                  <el-option label="CS-Pro-5000" value="CS-Pro-5000" />
                  <el-option label="CS-Fast-3000" value="CS-Fast-3000" />
                  <el-option label="CS-Standard-2000" value="CS-Standard-2000" />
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
                <el-switch
                  v-model="realTimeMode"
                  active-text="实时监控"
                  @change="handleRealTimeModeChange"
                />
                <el-button @click="handleBatchControl">
                  <el-icon><Operation /></el-icon>
                  批量控制
                </el-button>
              </div>
            </div>

            <!-- 充电桩列表 -->
            <el-table
              ref="tableRef"
              :data="chargingList"
              v-loading="loading"
              stripe
              style="width: 100%"
              @selection-change="handleSelectionChange"
            >
              <el-table-column type="selection" width="55" />
              <el-table-column prop="id" label="充电桩ID" width="120" fixed="left" />
              <el-table-column prop="name" label="设备名称" width="150" />
              <el-table-column prop="model" label="型号" width="140" />
              <el-table-column prop="status" label="状态" width="100">
                <template #default="{ row }">
                  <el-tag :type="getStatusType(row.status)" :effect="realTimeMode ? 'dark' : 'light'">
                    {{ getStatusText(row.status) }}
                  </el-tag>
                </template>
              </el-table-column>
              <el-table-column prop="agvId" label="充电AGV" width="120">
                <template #default="{ row }">
                  <span v-if="row.agvId">{{ row.agvId }}</span>
                  <span v-else style="color: #999;">无</span>
                </template>
              </el-table-column>
              <el-table-column prop="realTimeData.outputPower" label="输出功率" width="120">
                <template #default="{ row }">
                  <el-progress 
                    :percentage="(row.realTimeData.outputPower / row.maxPower) * 100" 
                    :color="getPowerColor(row.realTimeData.outputPower, row.maxPower)"
                    :show-text="false"
                    size="small"
                    style="width: 60px;"
                  />
                  <span style="margin-left: 8px;">{{ row.realTimeData.outputPower }}W</span>
                </template>
              </el-table-column>
              <el-table-column prop="realTimeData.chargingProgress" label="充电进度" width="120">
                <template #default="{ row }">
                  <el-progress 
                    v-if="row.status === 'occupied'"
                    :percentage="row.realTimeData.chargingProgress" 
                    :show-text="false"
                    size="small"
                    style="width: 60px;"
                  />
                  <span style="margin-left: 8px;">
                    {{ row.status === 'occupied' ? row.realTimeData.chargingProgress + '%' : '-' }}
                  </span>
                </template>
              </el-table-column>
              <el-table-column prop="efficiency" label="效率" width="100">
                <template #default="{ row }">
                  <span :class="getEfficiencyClass(row.efficiency)">
                    {{ row.efficiency }}%
                  </span>
                </template>
              </el-table-column>
              <el-table-column prop="temperature" label="温度" width="100">
                <template #default="{ row }">
                  <span :class="getTemperatureClass(row.temperature)">
                    {{ row.temperature }}°C
                  </span>
                </template>
              </el-table-column>
              <el-table-column prop="position" label="位置" width="150">
                <template #default="{ row }">
                  {{ `(${row.position.x}, ${row.position.y}) F${row.position.floor}` }}
                </template>
              </el-table-column>
              <el-table-column label="操作" width="280" fixed="right">
                <template #default="{ row }">
                  <el-button 
                    type="text" 
                    size="small" 
                    @click="handleMonitor(row)"
                  >
                    监控
                  </el-button>
                  <el-button 
                    type="text" 
                    size="small" 
                    @click="handleView(row)"
                  >
                    详情
                  </el-button>
                  <el-dropdown @command="(command) => handleControl(row, command)">
                    <el-button type="text" size="small">
                      控制<el-icon><ArrowDown /></el-icon>
                    </el-button>
                    <template #dropdown>
                      <el-dropdown-menu>
                        <el-dropdown-item command="start" :disabled="row.status !== 'available'">
                          启动充电
                        </el-dropdown-item>
                        <el-dropdown-item command="stop" :disabled="row.status !== 'occupied'">
                          停止充电
                        </el-dropdown-item>
                        <el-dropdown-item command="emergency_stop" divided>
                          紧急停止
                        </el-dropdown-item>
                        <el-dropdown-item command="maintenance">
                          维护模式
                        </el-dropdown-item>
                      </el-dropdown-menu>
                    </template>
                  </el-dropdown>
                  <el-button 
                    type="text" 
                    size="small" 
                    @click="handleEdit(row)"
                  >
                    编辑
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
          </div>
        </el-tab-pane>

        <!-- 充电记录 -->
        <el-tab-pane label="充电记录" name="records">
          <ChargingRecords />
        </el-tab-pane>

        <!-- 充电调度 -->
        <el-tab-pane label="充电调度" name="schedule">
          <ChargingSchedule />
        </el-tab-pane>

        <!-- 电量分析 -->
        <el-tab-pane label="电量分析" name="analysis">
          <ChargingAnalysis />
        </el-tab-pane>
      </el-tabs>
    </el-card>

    <!-- 充电桩监控对话框 -->
    <el-dialog
      v-model="monitorVisible"
      :title="`充电桩监控 - ${currentStation?.name}`"
      width="1200px"
      :close-on-click-modal="false"
    >
      <ChargingMonitor 
        v-if="monitorVisible && currentStation" 
        :station="currentStation" 
        @close="monitorVisible = false"
      />
    </el-dialog>

    <!-- 充电桩详情对话框 -->
    <el-dialog
      v-model="detailVisible"
      title="充电桩详情"
      width="800px"
    >
      <ChargingDetail 
        v-if="detailVisible && currentStation" 
        :station="currentStation" 
      />
    </el-dialog>

    <!-- 充电桩编辑对话框 -->
    <el-dialog
      v-model="editVisible"
      :title="isEdit ? '编辑充电桩' : '添加充电桩'"
      width="600px"
    >
      <ChargingForm 
        v-if="editVisible"
        :station="isEdit ? currentStation : null"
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
        <p>已选择 {{ selectedStations.length }} 台充电桩设备</p>
        <el-form label-width="80px">
          <el-form-item label="控制指令">
            <el-select v-model="batchCommand" placeholder="请选择指令">
              <el-option label="启动充电" value="start" />
              <el-option label="停止充电" value="stop" />
              <el-option label="维护模式" value="maintenance" />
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
import { chargingApi } from '@/api'
import type { ChargingStation, ChargingScheduleTask } from '@/types'
import ChargingMonitor from './components/ChargingMonitor.vue'
import ChargingDetail from './components/ChargingDetail.vue'
import ChargingForm from './components/ChargingForm.vue'
import ChargingRecords from './components/ChargingRecords.vue'
import ChargingSchedule from './components/ChargingSchedule.vue'
import ChargingAnalysis from './components/ChargingAnalysis.vue'

// 响应式数据
const loading = ref(false)
const chargingList = ref<ChargingStation[]>([])
const detailVisible = ref(false)
const editVisible = ref(false)
const monitorVisible = ref(false)
const batchControlVisible = ref(false)
const isEdit = ref(false)
const currentStation = ref<ChargingStation | null>(null)
const realTimeMode = ref(false)
const selectedStations = ref<ChargingStation[]>([])
const batchCommand = ref('')
const tableRef = ref()
const activeTab = ref('monitor')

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

// 统计数据
const chargingStats = computed(() => {
  const stats = {
    available: 0,
    occupied: 0,
    maintenance: 0,
    error: 0,
    offline: 0
  }
  
  chargingList.value.forEach(station => {
    if (station.status in stats) {
      stats[station.status as keyof typeof stats]++
    }
  })
  
  return stats
})

const scheduleStats = ref({
  pending: 0,
  scheduled: 0,
  charging: 0
})

const totalEnergyToday = computed(() => {
  return chargingList.value.reduce((total, station) => {
    return total + (station.realTimeData?.energyDelivered || 0)
  }, 0).toFixed(1)
})

// 工具函数
const getStatusText = (status: string) => {
  const map: Record<string, string> = {
    available: '可用',
    occupied: '占用',
    maintenance: '维护',
    error: '故障',
    offline: '离线'
  }
  return map[status] || status
}

const getStatusType = (status: string) => {
  const map: Record<string, string> = {
    available: 'success',
    occupied: 'warning',
    maintenance: 'info',
    error: 'danger',
    offline: 'info'
  }
  return map[status] || 'info'
}

const getPowerColor = (power: number, maxPower: number) => {
  const ratio = power / maxPower
  if (ratio > 0.8) return '#f56c6c'
  if (ratio > 0.6) return '#e6a23c'
  return '#67c23a'
}

const getEfficiencyClass = (efficiency: number) => {
  if (efficiency > 95) return 'efficiency-excellent'
  if (efficiency > 90) return 'efficiency-good'
  if (efficiency > 85) return 'efficiency-normal'
  return 'efficiency-poor'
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
    const response = await chargingApi.getList(params)
    chargingList.value = response.data.list
    pagination.total = response.data.total
  } catch (error) {
    console.error('加载充电桩列表失败:', error)
    ElMessage.error('加载数据失败')
  } finally {
    loading.value = false
  }
}

const loadScheduleStats = async () => {
  try {
    const response = await chargingApi.getScheduleTasks()
    const tasks = response.data.list
    scheduleStats.value = {
      pending: tasks.filter((t: ChargingScheduleTask) => t.status === 'pending').length,
      scheduled: tasks.filter((t: ChargingScheduleTask) => t.status === 'scheduled').length,
      charging: tasks.filter((t: ChargingScheduleTask) => t.status === 'charging').length
    }
  } catch (error) {
    console.error('加载调度统计失败:', error)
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
  }, 5000) // 每5秒更新一次
}

const stopRealTimeUpdate = () => {
  if (realTimeTimer) {
    clearInterval(realTimeTimer)
    realTimeTimer = null
  }
}

// 事件处理
const handleTabChange = (tabName: string) => {
  activeTab.value = tabName
  if (tabName === 'monitor') {
    loadData()
  }
}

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
  loadScheduleStats()
}

const handleAdd = () => {
  isEdit.value = false
  currentStation.value = null
  editVisible.value = true
}

const handleMonitor = (row: ChargingStation) => {
  currentStation.value = row
  monitorVisible.value = true
}

const handleView = (row: ChargingStation) => {
  currentStation.value = row
  detailVisible.value = true
}

const handleEdit = (row: ChargingStation) => {
  isEdit.value = true
  currentStation.value = row
  editVisible.value = true
}

const handleControl = async (row: ChargingStation, command: string) => {
  try {
    if (command === 'emergency_stop') {
      await ElMessageBox.confirm(
        '确定要执行紧急停止操作吗？这将立即停止充电桩的所有操作。',
        '确认紧急停止',
        {
          confirmButtonText: '确定',
          cancelButtonText: '取消',
          type: 'warning'
        }
      )
      await chargingApi.emergencyStop(row.id)
    } else if (command === 'start') {
      const { value: agvId } = await ElMessageBox.prompt(
        '请输入要充电的AGV ID',
        '启动充电',
        {
          confirmButtonText: '确定',
          cancelButtonText: '取消',
          inputPattern: /^AGV-\d+$/,
          inputErrorMessage: 'AGV ID格式不正确'
        }
      )
      await chargingApi.startCharging(row.id, agvId)
    } else if (command === 'stop') {
      await chargingApi.stopCharging(row.id)
    }
    
    ElMessage.success(`${command}指令发送成功`)
    loadData()
  } catch (error) {
    if (error !== 'cancel') {
      console.error('控制充电桩失败:', error)
      ElMessage.error('控制指令发送失败')
    }
  }
}

const handleDelete = async (row: ChargingStation) => {
  try {
    await ElMessageBox.confirm(
      `确定要删除充电桩 "${row.name}" 吗？`,
      '确认删除',
      {
        confirmButtonText: '确定',
        cancelButtonText: '取消',
        type: 'warning'
      }
    )
    await chargingApi.delete(row.id)
    ElMessage.success('删除成功')
    loadData()
  } catch (error) {
    if (error !== 'cancel') {
      console.error('删除充电桩失败:', error)
      ElMessage.error('删除失败')
    }
  }
}

const handleSave = () => {
  editVisible.value = false
  loadData()
}

const handleSelectionChange = (selection: ChargingStation[]) => {
  selectedStations.value = selection
}

const handleBatchControl = () => {
  if (selectedStations.value.length === 0) {
    ElMessage.warning('请先选择要控制的充电桩设备')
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
    // 这里应该调用批量控制API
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

const handleAutoSchedule = async () => {
  try {
    const response = await chargingApi.autoSchedule()
    ElMessage.success(response.data.message)
    loadScheduleStats()
  } catch (error) {
    console.error('自动调度失败:', error)
    ElMessage.error('自动调度失败')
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
  loadScheduleStats()
})

onUnmounted(() => {
  stopRealTimeUpdate()
})
</script>

<style scoped>
.charging-management {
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

.stats-icon.available {
  background: #f0f9ff;
  color: #1890ff;
}

.stats-icon.occupied {
  background: #fff7e6;
  color: #faad14;
}

.stats-icon.maintenance {
  background: #f6ffed;
  color: #52c41a;
}

.stats-icon.error {
  background: #fff2f0;
  color: #ff4d4f;
}

.stats-icon.schedule {
  background: #f9f0ff;
  color: #722ed1;
}

.stats-icon.energy {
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

.monitor-content {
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
  align-items: center;
  gap: 12px;
}

.pagination-container {
  display: flex;
  justify-content: center;
  margin-top: 20px;
}

.efficiency-excellent {
  color: #52c41a;
  font-weight: bold;
}

.efficiency-good {
  color: #1890ff;
}

.efficiency-normal {
  color: #faad14;
}

.efficiency-poor {
  color: #ff4d4f;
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

:deep(.el-tabs__content) {
  padding: 0;
}
</style> 