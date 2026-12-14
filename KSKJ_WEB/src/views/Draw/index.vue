<template>
  <div class="monitoring-dashboard">
    <div class="page-header">
      <h1>实时监控</h1>
      <div class="control-bar">
        <el-tag :type="plcStatus.connected ? 'success' : 'danger'" size="large">
          PLC {{ plcStatus.connected ? '已连接' : '未连接' }}
        </el-tag>
        <el-tag type="info">IP: {{ plcStatus.plcIp || '-' }}</el-tag>
        <el-button type="primary" @click="refreshAll">
          <el-icon><Refresh /></el-icon>
          刷新
        </el-button>
        <el-button :type="autoRefresh ? 'danger' : 'default'" @click="toggleAutoRefresh">
          <el-icon><Timer /></el-icon>
          {{ autoRefresh ? '停止自动刷新' : '自动刷新(10s)' }}
        </el-button>
        <el-tag type="info">最后更新: {{ lastUpdateTime }}</el-tag>
      </div>
    </div>

    <!-- 牙叉机状态 -->
    <el-row :gutter="20" class="card-row">
      <el-col :span="12" v-for="forklift in forklifts" :key="forklift.forkliftCode">
        <el-card class="forklift-card" :class="{ 'has-pallet': !!forklift.palno }">
          <template #header>
            <div class="card-header">
              <span>牙叉机 {{ forklift.forkliftCode }}</span>
              <el-tag :type="forklift.palno ? 'primary' : 'info'" size="small">
                {{ forklift.palno ? '有托盘' : '空载' }}
              </el-tag>
            </div>
          </template>
          <div class="forklift-body">
            <div class="signal-grid">
              <div class="signal-item" :class="{ active: forklift.isHigh }">
                <span class="signal-dot"></span> 高位
              </div>
              <div class="signal-item" :class="{ active: forklift.isLow }">
                <span class="signal-dot"></span> 低位
              </div>
              <div class="signal-item" :class="{ active: forklift.canPickup }">
                <span class="signal-dot"></span> 可以取货
              </div>
              <div class="signal-item" :class="{ active: forklift.canPlace }">
                <span class="signal-dot"></span> 可以放货
              </div>
            </div>
            <div class="pallet-info">
              <span class="label">托盘码：</span>
              <el-tag v-if="forklift.palno" type="primary">{{ forklift.palno }}</el-tag>
              <span v-else class="empty">--</span>
            </div>
          </div>
        </el-card>
      </el-col>
    </el-row>

    <!-- PLC 数据块快照 -->
    <el-card class="block-card">
      <template #header>
        <div class="card-header">
          <span>PLC 数据块快照</span>
        </div>
      </template>
      <el-row :gutter="20">
        <el-col :span="12">
          <div class="block-title">DB5</div>
          <pre class="block-content">{{ plcStatus.db5 || '暂无数据' }}</pre>
        </el-col>
        <el-col :span="12">
          <div class="block-title">DB6</div>
          <pre class="block-content">{{ plcStatus.db6 || '暂无数据' }}</pre>
        </el-col>
      </el-row>
    </el-card>

    <!-- 站点流向 -->
    <el-card class="table-card">
      <template #header>
        <div class="card-header">
          <span>站点流向 / 映射状态</span>
          <el-tag type="info" size="small">共 {{ stationList.length }} 个站点</el-tag>
        </div>
      </template>
      <el-table :data="stationList" size="small" max-height="420" v-loading="loadingStation">
        <el-table-column prop="stationCode" label="站点编码" width="140" />
        <el-table-column prop="wmsStationName" label="WMS站点名" width="180" />
        <el-table-column prop="tesCheckName" label="TES检查点" width="180" />
        <el-table-column label="流向状态" width="140">
          <template #default="{ row }">
            <el-tag size="small" :type="getFlowType(row.status)">{{ getFlowText(row.status) }}</el-tag>
          </template>
        </el-table-column>
        <el-table-column label="紧急出库口" width="120">
          <template #default="{ row }">
            <el-tag v-if="row.isEmergencyOutbound" type="danger" size="small">是</el-tag>
            <span v-else class="muted">否</span>
          </template>
        </el-table-column>
      </el-table>
    </el-card>

    <!-- AGV 接驳口 -->
    <el-card class="table-card">
      <template #header>
        <div class="card-header">
          <span>AGV 接驳口占用状态</span>
          <el-tag type="info" size="small">共 {{ agvDockList.length }} 个接驳口</el-tag>
        </div>
      </template>
      <el-table :data="agvDockList" size="small" max-height="360" v-loading="loadingDock">
        <el-table-column prop="psStationCode" label="PS站点编码" width="150" />
        <el-table-column prop="agvStationCode" label="AGV站点编码" width="150" />
        <el-table-column prop="stationName" label="站点区域" min-width="160" />
        <el-table-column label="占用状态" width="130">
          <template #default="{ row }">
            <el-tag size="small" :type="getOccupyType(row.occupyStatus)">
              {{ getOccupyText(row.occupyStatus) }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="podid" label="容器号" min-width="180">
          <template #default="{ row }">
            <el-tag v-if="row.podid" type="primary" size="small">{{ row.podid }}</el-tag>
            <span v-else class="muted">--</span>
          </template>
        </el-table-column>
      </el-table>
    </el-card>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted, onUnmounted } from 'vue'
import { ElMessage } from 'element-plus'
import { Refresh, Timer } from '@element-plus/icons-vue'
import { monitoringApi } from '@/api'

interface ForkliftState {
  forkliftCode: string
  isHigh: boolean
  isLow: boolean
  canPickup: boolean
  canPlace: boolean
  palno: string
}

const loading = ref(false)
const loadingStation = ref(false)
const loadingDock = ref(false)
const autoRefresh = ref(true)
const lastUpdateTime = ref('')

const plcStatus = reactive({
  connected: false,
  plcIp: '',
  db5: '',
  db6: ''
})

const forklifts = ref<ForkliftState[]>([
  { forkliftCode: '6001', isHigh: false, isLow: false, canPickup: false, canPlace: false, palno: '' },
  { forkliftCode: '6004', isHigh: false, isLow: false, canPickup: false, canPlace: false, palno: '' }
])

const stationList = ref<any[]>([])
const agvDockList = ref<any[]>([])

const getFlowText = (status: string) => {
  const map: Record<string, string> = { '11': '出库', '12': '入库', '1': '禁用' }
  return map[status] ?? (status || '-')
}

const getFlowType = (status: string) => {
  const map: Record<string, string> = { '11': 'warning', '12': 'success', '1': 'info' }
  return map[status] ?? 'info'
}

const getOccupyText = (status: number) => {
  const map: Record<number, string> = { 1: '预占用', 2: '托盘占用', 3: '无占用' }
  return map[status] ?? '-'
}

const getOccupyType = (status: number) => {
  const map: Record<number, string> = { 1: 'warning', 2: 'danger', 3: 'success' }
  return map[status] ?? 'info'
}

const loadPlcStatus = async () => {
  try {
    const response = await monitoringApi.getPlcStatus()
    const data = response.data || {}
    plcStatus.connected = !!data.connected
    plcStatus.plcIp = data.plcIp || ''
    plcStatus.db5 = data.db5 || ''
    plcStatus.db6 = data.db6 || ''
  } catch (error) {
    console.error('加载 PLC 状态失败:', error)
  }
}

const loadForklifts = async () => {
  try {
    const response = await monitoringApi.getForklifts()
    const list = Array.isArray(response.data) ? response.data : []
    if (list.length > 0) {
      forklifts.value = list.map((item: any) => ({
        forkliftCode: item.forkliftCode,
        isHigh: !!item.isHigh,
        isLow: !!item.isLow,
        canPickup: !!item.canPickup,
        canPlace: !!item.canPlace,
        palno: item.palno || ''
      }))
    }
  } catch (error) {
    console.error('加载牙叉机状态失败:', error)
  }
}

const loadStations = async () => {
  loadingStation.value = true
  try {
    const response = await monitoringApi.getStationStatus()
    stationList.value = Array.isArray(response.data) ? response.data : []
  } catch (error) {
    console.error('加载站点状态失败:', error)
  } finally {
    loadingStation.value = false
  }
}

const loadAgvDocks = async () => {
  loadingDock.value = true
  try {
    const response = await monitoringApi.getAgvDocks()
    agvDockList.value = Array.isArray(response.data) ? response.data : []
  } catch (error) {
    console.error('加载接驳口状态失败:', error)
  } finally {
    loadingDock.value = false
  }
}

const refreshAll = async () => {
  loading.value = true
  try {
    await Promise.all([loadPlcStatus(), loadForklifts(), loadStations(), loadAgvDocks()])
    lastUpdateTime.value = new Date().toLocaleString('zh-CN')
  } catch (error) {
    ElMessage.error('刷新失败')
  } finally {
    loading.value = false
  }
}

const toggleAutoRefresh = () => {
  autoRefresh.value = !autoRefresh.value
  ElMessage.info(autoRefresh.value ? '已开启自动刷新' : '已关闭自动刷新')
}

let timer: number | null = null
onMounted(() => {
  refreshAll()
  timer = window.setInterval(() => {
    if (autoRefresh.value) refreshAll()
  }, 10000)
})

onUnmounted(() => {
  if (timer) clearInterval(timer)
})
</script>

<style scoped>
.monitoring-dashboard { padding: 0; }
.page-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 20px; }
h1 { margin: 0; color: #333; font-size: 24px; font-weight: 500; }
.control-bar { display: flex; align-items: center; gap: 12px; }
.card-row { margin-bottom: 20px; }
.card-header { display: flex; justify-content: space-between; align-items: center; }
.forklift-card { transition: all 0.3s; }
.forklift-card.has-pallet { border-color: #409eff; box-shadow: 0 2px 12px rgba(64, 158, 255, 0.2); }
.forklift-body { display: flex; flex-direction: column; gap: 16px; }
.signal-grid { display: grid; grid-template-columns: repeat(2, 1fr); gap: 12px; }
.signal-item {
  display: flex; align-items: center; gap: 8px; padding: 10px 12px;
  background: #f5f7fa; border-radius: 6px; color: #909399; font-size: 14px;
}
.signal-item.active { background: #ecf5ff; color: #409eff; font-weight: 600; }
.signal-dot { width: 8px; height: 8px; border-radius: 50%; background: #c0c4cc; }
.signal-item.active .signal-dot { background: #409eff; box-shadow: 0 0 6px #409eff; }
.pallet-info { display: flex; align-items: center; }
.pallet-info .label { color: #606266; }
.empty, .muted { color: #c0c4cc; }
.block-card, .table-card { margin-bottom: 20px; }
.block-title { font-weight: 600; margin-bottom: 8px; color: #606266; }
.block-content {
  margin: 0; padding: 12px; background: #f5f7fa; border-radius: 6px;
  min-height: 80px; max-height: 160px; overflow: auto;
  font-size: 12px; color: #606266; white-space: pre-wrap; word-break: break-all;
}
</style>
