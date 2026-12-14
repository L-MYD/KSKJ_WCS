<template>
  <div class="charging-detail">
    <el-tabs v-model="activeTab">
      <!-- 基本信息 -->
      <el-tab-pane label="基本信息" name="basic">
        <el-descriptions :column="2" border>
          <el-descriptions-item label="充电桩ID">{{ station.id }}</el-descriptions-item>
          <el-descriptions-item label="设备名称">{{ station.name }}</el-descriptions-item>
          <el-descriptions-item label="设备型号">{{ station.model }}</el-descriptions-item>
          <el-descriptions-item label="序列号">{{ station.serialNumber }}</el-descriptions-item>
          <el-descriptions-item label="固件版本">{{ station.firmware }}</el-descriptions-item>
          <el-descriptions-item label="IP地址">{{ station.ip }}</el-descriptions-item>
          <el-descriptions-item label="最大功率">{{ station.maxPower }}W</el-descriptions-item>
          <el-descriptions-item label="充电效率">{{ station.efficiency }}%</el-descriptions-item>
          <el-descriptions-item label="设备状态">
            <el-tag :type="getStatusType(station.status)">
              {{ getStatusText(station.status) }}
            </el-tag>
          </el-descriptions-item>
          <el-descriptions-item label="当前AGV">
            {{ station.agvId || '无' }}
          </el-descriptions-item>
          <el-descriptions-item label="位置信息">
            ({{ station.position.x }}, {{ station.position.y }}) F{{ station.position.floor }}
          </el-descriptions-item>
          <el-descriptions-item label="设备温度">
            <span :class="getTemperatureClass(station.temperature)">
              {{ station.temperature }}°C
            </span>
          </el-descriptions-item>
        </el-descriptions>
      </el-tab-pane>

      <!-- 运行统计 -->
      <el-tab-pane label="运行统计" name="statistics">
        <el-row :gutter="20">
          <el-col :span="12">
            <el-card>
              <template #header>
                <span>运行数据</span>
              </template>
              <el-descriptions :column="1" border>
                <el-descriptions-item label="总运行时间">
                  {{ formatUptime(station.totalChargingTime) }}
                </el-descriptions-item>
                <el-descriptions-item label="总充电次数">
                  {{ station.totalChargingCount }} 次
                </el-descriptions-item>
                <el-descriptions-item label="总输出电量">
                  {{ station.totalEnergyOutput }} kWh
                </el-descriptions-item>
                <el-descriptions-item label="平均效率">
                  {{ station.efficiency }}%
                </el-descriptions-item>
                <el-descriptions-item label="上次维护">
                  {{ station.lastMaintenance }}
                </el-descriptions-item>
                <el-descriptions-item label="下次维护">
                  {{ station.nextMaintenance }}
                </el-descriptions-item>
              </el-descriptions>
            </el-card>
          </el-col>
          <el-col :span="12">
            <el-card>
              <template #header>
                <span>性能图表</span>
              </template>
              <div class="chart-container">
                <v-chart :option="statisticsChartOption" style="height: 300px;" />
              </div>
            </el-card>
          </el-col>
        </el-row>
      </el-tab-pane>

      <!-- 维护记录 -->
      <el-tab-pane label="维护记录" name="maintenance">
        <div class="maintenance-section">
          <div class="section-header">
            <h3>维护记录</h3>
            <el-button type="primary" @click="handleScheduleMaintenance">
              <el-icon><Plus /></el-icon>
              安排维护
            </el-button>
          </div>
          <el-table :data="maintenanceRecords" stripe>
            <el-table-column prop="date" label="维护日期" width="120" />
            <el-table-column prop="type" label="维护类型" width="120" />
            <el-table-column prop="status" label="状态" width="100">
              <template #default="{ row }">
                <el-tag :type="getMaintenanceStatusType(row.status)">
                  {{ getMaintenanceStatusText(row.status) }}
                </el-tag>
              </template>
            </el-table-column>
            <el-table-column prop="description" label="维护内容" show-overflow-tooltip />
            <el-table-column prop="technician" label="技术员" width="100" />
            <el-table-column prop="duration" label="耗时" width="80">
              <template #default="{ row }">
                {{ row.duration }}h
              </template>
            </el-table-column>
            <el-table-column prop="cost" label="费用" width="100">
              <template #default="{ row }">
                ¥{{ row.cost }}
              </template>
            </el-table-column>
          </el-table>
        </div>
      </el-tab-pane>

      <!-- 实时数据 -->
      <el-tab-pane label="实时数据" name="realtime">
        <el-row :gutter="20">
          <el-col :span="8">
            <el-card>
              <template #header>
                <span>输出参数</span>
              </template>
              <div class="realtime-data">
                <div class="data-item">
                  <span class="label">输出电压:</span>
                  <span class="value">{{ station.realTimeData.outputVoltage }}V</span>
                </div>
                <div class="data-item">
                  <span class="label">输出电流:</span>
                  <span class="value">{{ station.realTimeData.outputCurrent }}A</span>
                </div>
                <div class="data-item">
                  <span class="label">输出功率:</span>
                  <span class="value">{{ station.realTimeData.outputPower }}W</span>
                </div>
                <div class="data-item">
                  <span class="label">充电时间:</span>
                  <span class="value">{{ formatTime(station.realTimeData.chargingTime) }}</span>
                </div>
                <div class="data-item">
                  <span class="label">已输出电量:</span>
                  <span class="value">{{ station.realTimeData.energyDelivered }}kWh</span>
                </div>
                <div class="data-item">
                  <span class="label">充电进度:</span>
                  <span class="value">{{ station.realTimeData.chargingProgress }}%</span>
                </div>
              </div>
            </el-card>
          </el-col>
          <el-col :span="8">
            <el-card>
              <template #header>
                <span>环境参数</span>
              </template>
              <div class="realtime-data">
                <div class="data-item">
                  <span class="label">设备温度:</span>
                  <span class="value" :class="getTemperatureClass(station.temperature)">
                    {{ station.temperature }}°C
                  </span>
                </div>
                <div class="data-item">
                  <span class="label">环境湿度:</span>
                  <span class="value">{{ station.humidity }}%</span>
                </div>
                <div class="data-item">
                  <span class="label">充电效率:</span>
                  <span class="value" :class="getEfficiencyClass(station.efficiency)">
                    {{ station.efficiency }}%
                  </span>
                </div>
              </div>
            </el-card>
          </el-col>
          <el-col :span="8">
            <el-card>
              <template #header>
                <span>调度信息</span>
              </template>
              <div class="realtime-data">
                <div class="data-item">
                  <span class="label">是否已调度:</span>
                  <span class="value">
                    <el-tag :type="station.schedule.isScheduled ? 'success' : 'info'">
                      {{ station.schedule.isScheduled ? '是' : '否' }}
                    </el-tag>
                  </span>
                </div>
                <div class="data-item" v-if="station.schedule.scheduledAGV">
                  <span class="label">调度AGV:</span>
                  <span class="value">{{ station.schedule.scheduledAGV }}</span>
                </div>
                <div class="data-item" v-if="station.schedule.scheduledTime">
                  <span class="label">调度时间:</span>
                  <span class="value">{{ station.schedule.scheduledTime }}</span>
                </div>
                <div class="data-item">
                  <span class="label">优先级:</span>
                  <span class="value">
                    <el-tag :type="getPriorityType(station.schedule.priority)">
                      {{ getPriorityText(station.schedule.priority) }}
                    </el-tag>
                  </span>
                </div>
              </div>
            </el-card>
          </el-col>
        </el-row>
      </el-tab-pane>
    </el-tabs>

    <!-- 安排维护对话框 -->
    <el-dialog
      v-model="maintenanceVisible"
      title="安排维护"
      width="500px"
    >
      <el-form :model="maintenanceForm" label-width="100px">
        <el-form-item label="维护类型">
          <el-select v-model="maintenanceForm.type" placeholder="请选择维护类型">
            <el-option label="定期保养" value="定期保养" />
            <el-option label="故障维修" value="故障维修" />
            <el-option label="清洁维护" value="清洁维护" />
            <el-option label="部件更换" value="部件更换" />
          </el-select>
        </el-form-item>
        <el-form-item label="维护日期">
          <el-date-picker
            v-model="maintenanceForm.date"
            type="datetime"
            placeholder="选择维护时间"
            style="width: 100%;"
          />
        </el-form-item>
        <el-form-item label="维护描述">
          <el-input
            v-model="maintenanceForm.description"
            type="textarea"
            :rows="3"
            placeholder="请输入维护内容描述"
          />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="maintenanceVisible = false">取消</el-button>
        <el-button type="primary" @click="handleSaveMaintenance">确定</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted, computed } from 'vue'
import { ElMessage } from 'element-plus'
import { use } from 'echarts/core'
import { CanvasRenderer } from 'echarts/renderers'
import { TitleComponent, TooltipComponent, LegendComponent, GridComponent } from 'echarts/components'
import VChart from 'vue-echarts'
import { chargingApi } from '@/api'
import type { ChargingStation } from '@/types'

use([
  CanvasRenderer,
  TitleComponent,
  TooltipComponent,
  LegendComponent,
  GridComponent
])

interface Props {
  station: ChargingStation
}

const props = defineProps<Props>()

const activeTab = ref('basic')
const maintenanceVisible = ref(false)
const maintenanceRecords = ref<any[]>([])
const maintenanceForm = ref({
  type: '',
  date: '',
  description: ''
})

// 统计图表配置
const statisticsChartOption = computed(() => ({
  tooltip: {
    trigger: 'axis'
  },
  legend: {
    data: ['充电次数', '输出电量', '运行时间']
  },
  grid: {
    left: '3%',
    right: '4%',
    bottom: '3%',
    containLabel: true
  },
  xAxis: {
    type: 'category',
    data: ['周一', '周二', '周三', '周四', '周五', '周六', '周日']
  },
  yAxis: {
    type: 'value'
  },
  series: [
    {
      name: '充电次数',
      type: 'bar',
      data: [12, 15, 18, 22, 25, 20, 18]
    },
    {
      name: '输出电量',
      type: 'bar',
      data: [120, 150, 180, 220, 250, 200, 180]
    },
    {
      name: '运行时间',
      type: 'bar',
      data: [8, 10, 12, 14, 16, 12, 10]
    }
  ]
}))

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

const getTemperatureClass = (temperature: number) => {
  if (temperature > 40) return 'temperature-high'
  if (temperature > 35) return 'temperature-warning'
  return 'temperature-normal'
}

const getEfficiencyClass = (efficiency: number) => {
  if (efficiency > 95) return 'efficiency-excellent'
  if (efficiency > 90) return 'efficiency-good'
  if (efficiency > 85) return 'efficiency-normal'
  return 'efficiency-poor'
}

const getMaintenanceStatusText = (status: string) => {
  const map: Record<string, string> = {
    completed: '已完成',
    scheduled: '已安排',
    in_progress: '进行中'
  }
  return map[status] || status
}

const getMaintenanceStatusType = (status: string) => {
  const map: Record<string, string> = {
    completed: 'success',
    scheduled: 'warning',
    in_progress: 'primary'
  }
  return map[status] || 'info'
}

const getPriorityText = (priority: string) => {
  const map: Record<string, string> = {
    low: '低',
    medium: '中',
    high: '高',
    urgent: '紧急'
  }
  return map[priority] || priority
}

const getPriorityType = (priority: string) => {
  const map: Record<string, string> = {
    low: 'info',
    medium: 'warning',
    high: 'danger',
    urgent: 'danger'
  }
  return map[priority] || 'info'
}

const formatTime = (minutes: number) => {
  const hours = Math.floor(minutes / 60)
  const mins = minutes % 60
  return `${hours}h ${mins}m`
}

const formatUptime = (hours: number) => {
  const days = Math.floor(hours / 24)
  const remainingHours = hours % 24
  return `${days}天 ${remainingHours}小时`
}

// 数据加载
const loadMaintenanceRecords = async () => {
  try {
    const response = await chargingApi.getMaintenanceLog(props.station.id)
    // nan_T 2026-09-24: getMaintenanceLog 返回 ApiResponse<any[]>，response.data 即为数组
    maintenanceRecords.value = response.data
  } catch (error) {
    console.error('加载维护记录失败:', error)
  }
}

// 事件处理
const handleScheduleMaintenance = () => {
  maintenanceForm.value = {
    type: '',
    date: '',
    description: ''
  }
  maintenanceVisible.value = true
}

const handleSaveMaintenance = async () => {
  if (!maintenanceForm.value.type || !maintenanceForm.value.date) {
    ElMessage.warning('请填写完整的维护信息')
    return
  }
  
  try {
    await chargingApi.scheduleMaintenance(
      props.station.id,
      maintenanceForm.value.date,
      maintenanceForm.value.type
    )
    ElMessage.success('维护安排成功')
    maintenanceVisible.value = false
    loadMaintenanceRecords()
  } catch (error) {
    console.error('安排维护失败:', error)
    ElMessage.error('安排维护失败')
  }
}

onMounted(() => {
  loadMaintenanceRecords()
})
</script>

<style scoped>
.charging-detail {
  padding: 0;
}

.section-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 20px;
}

.section-header h3 {
  margin: 0;
  color: #333;
}

.maintenance-section {
  padding: 0;
}

.chart-container {
  height: 300px;
}

.realtime-data {
  padding: 0;
}

.data-item {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 12px 0;
  border-bottom: 1px solid #f0f0f0;
}

.data-item:last-child {
  border-bottom: none;
}

.data-item .label {
  color: #666;
  font-size: 14px;
}

.data-item .value {
  font-weight: 500;
  color: #333;
  font-size: 14px;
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
</style> 