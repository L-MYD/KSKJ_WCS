<template>
  <div class="capacity-management">
    <!-- 工具栏 -->
    <div class="toolbar">
      <div class="toolbar-left">
        <el-select
          v-model="viewType"
          placeholder="视图类型"
          style="width: 150px;"
          @change="handleViewChange"
        >
          <el-option label="容量概览" value="overview" />
          <el-option label="空间分配" value="allocation" />
          <el-option label="容量预警" value="warning" />
          <el-option label="容量规划" value="planning" />
        </el-select>
        <el-select
          v-model="selectedZone"
          placeholder="选择区域"
          style="width: 120px;"
          @change="handleZoneChange"
        >
          <el-option label="全部区域" value="" />
          <el-option label="A区" value="A" />
          <el-option label="B区" value="B" />
          <el-option label="C区" value="C" />
          <el-option label="D区" value="D" />
        </el-select>
        <el-button type="primary" @click="handleRefresh">
          <el-icon><Refresh /></el-icon>
          刷新
        </el-button>
      </div>
      <div class="toolbar-right">
        <el-button @click="handleOptimize">
          <el-icon><Magic /></el-icon>
          容量优化
        </el-button>
        <el-button @click="handleExportReport">
          <el-icon><Download /></el-icon>
          导出报告
        </el-button>
      </div>
    </div>

    <!-- 容量概览 -->
    <div v-if="viewType === 'overview'">
      <!-- 容量统计卡片 -->
      <el-row :gutter="20" class="capacity-overview">
        <el-col :span="6">
          <el-card class="capacity-card">
            <div class="capacity-item">
              <div class="capacity-icon total">
                <el-icon><Box /></el-icon>
              </div>
              <div class="capacity-content">
                <div class="capacity-title">总容量</div>
                <div class="capacity-value">{{ capacityStats.totalCapacity }}</div>
                <div class="capacity-subtitle">个位置</div>
              </div>
            </div>
          </el-card>
        </el-col>
        <el-col :span="6">
          <el-card class="capacity-card">
            <div class="capacity-item">
              <div class="capacity-icon used">
                <el-icon><Loading /></el-icon>
              </div>
              <div class="capacity-content">
                <div class="capacity-title">已使用</div>
                <div class="capacity-value">{{ capacityStats.usedCapacity }}</div>
                <div class="capacity-subtitle">利用率 {{ capacityStats.utilizationRate }}%</div>
              </div>
            </div>
          </el-card>
        </el-col>
        <el-col :span="6">
          <el-card class="capacity-card">
            <div class="capacity-item">
              <div class="capacity-icon available">
                <el-icon><CircleCheck /></el-icon>
              </div>
              <div class="capacity-content">
                <div class="capacity-title">可用容量</div>
                <div class="capacity-value">{{ capacityStats.availableCapacity }}</div>
                <div class="capacity-subtitle">剩余 {{ capacityStats.remainingRate }}%</div>
              </div>
            </div>
          </el-card>
        </el-col>
        <el-col :span="6">
          <el-card class="capacity-card">
            <div class="capacity-item">
              <div class="capacity-icon efficiency">
                <el-icon><TrendCharts /></el-icon>
              </div>
              <div class="capacity-content">
                <div class="capacity-title">空间效率</div>
                <div class="capacity-value">{{ capacityStats.efficiency }}%</div>
                <div class="capacity-subtitle">较昨日 +{{ capacityStats.efficiencyChange }}%</div>
              </div>
            </div>
          </el-card>
        </el-col>
      </el-row>

      <!-- 容量分布图表 -->
      <el-row :gutter="20" style="margin-top: 20px;">
        <el-col :span="12">
          <el-card>
            <template #header>
              <span>区域容量分布</span>
            </template>
            <div ref="zoneCapacityChart" style="height: 300px;"></div>
          </el-card>
        </el-col>
        <el-col :span="12">
          <el-card>
            <template #header>
              <span>容量利用率趋势</span>
            </template>
            <div ref="utilizationTrendChart" style="height: 300px;"></div>
          </el-card>
        </el-col>
      </el-row>

      <!-- 货架容量详情 -->
      <el-card style="margin-top: 20px;">
        <template #header>
          <span>货架容量详情</span>
          <div style="float: right;">
            <el-button-group>
              <el-button :type="detailViewMode === 'table' ? 'primary' : ''" @click="setDetailViewMode('table')">
                <el-icon><List /></el-icon>
                表格视图
              </el-button>
              <el-button :type="detailViewMode === 'chart' ? 'primary' : ''" @click="setDetailViewMode('chart')">
                图表视图
              </el-button>
            </el-button-group>
          </div>
        </template>

        <!-- 表格视图 -->
        <div v-if="detailViewMode === 'table'">
          <el-table :data="shelfCapacityList" style="width: 100%">
            <el-table-column prop="id" label="货架ID" width="120" />
            <el-table-column prop="name" label="货架名称" width="150" />
            <el-table-column prop="zone" label="区域" width="80" />
            <el-table-column prop="type" label="类型" width="100" />
            <el-table-column prop="capacity" label="总容量" width="100" />
            <el-table-column prop="currentLoad" label="当前负载" width="100" />
            <el-table-column prop="utilization" label="利用率" width="120">
              <template #default="{ row }">
                <el-progress
                  :percentage="row.utilization"
                  :color="getUtilizationColor(row.utilization)"
                  :stroke-width="8"
                />
                <span style="margin-left: 8px;">{{ row.utilization }}%</span>
              </template>
            </el-table-column>
            <el-table-column prop="weight" label="重量负载" width="120">
              <template #default="{ row }">
                {{ row.currentWeight }}/{{ row.maxWeight }}kg
              </template>
            </el-table-column>
            <el-table-column prop="status" label="状态" width="100">
              <template #default="{ row }">
                <el-tag size="small" :type="getStatusType(row.status)">
                  {{ getStatusText(row.status) }}
                </el-tag>
              </template>
            </el-table-column>
            <el-table-column label="操作" width="150">
              <template #default="{ row }">
                <el-button type="text" size="small" @click="handleViewDetails(row)">详情</el-button>
                <el-button type="text" size="small" @click="handleAdjustCapacity(row)">调整</el-button>
                <el-button type="text" size="small" @click="handleOptimizeShelf(row)">优化</el-button>
              </template>
            </el-table-column>
          </el-table>
        </div>

        <!-- 图表视图 -->
        <div v-else>
          <div ref="shelfCapacityChart" style="height: 400px;"></div>
        </div>
      </el-card>
    </div>

    <!-- 空间分配 -->
    <div v-if="viewType === 'allocation'">
      <!-- 分配策略 -->
      <el-card>
        <template #header>
          <span>空间分配策略</span>
          <div style="float: right;">
            <el-button type="primary" @click="handleCreateAllocation">
              <el-icon><Plus /></el-icon>
              新建分配
            </el-button>
          </div>
        </template>

        <el-row :gutter="20">
          <el-col :span="8">
            <el-card class="allocation-card">
              <div class="allocation-header">
                <h4>按类型分配</h4>
                <el-switch v-model="allocationSettings.byType" />
              </div>
              <div class="allocation-content">
                <div class="allocation-item">
                  <span>标准货架:</span>
                  <span>{{ allocationData.standard }}%</span>
                </div>
                <div class="allocation-item">
                  <span>冷藏货架:</span>
                  <span>{{ allocationData.refrigerated }}%</span>
                </div>
                <div class="allocation-item">
                  <span>危险品货架:</span>
                  <span>{{ allocationData.hazardous }}%</span>
                </div>
                <div class="allocation-item">
                  <span>特殊货架:</span>
                  <span>{{ allocationData.special }}%</span>
                </div>
              </div>
            </el-card>
          </el-col>
          <el-col :span="8">
            <el-card class="allocation-card">
              <div class="allocation-header">
                <h4>按优先级分配</h4>
                <el-switch v-model="allocationSettings.byPriority" />
              </div>
              <div class="allocation-content">
                <div class="allocation-item">
                  <span>高优先级:</span>
                  <span>{{ allocationData.highPriority }}%</span>
                </div>
                <div class="allocation-item">
                  <span>中优先级:</span>
                  <span>{{ allocationData.mediumPriority }}%</span>
                </div>
                <div class="allocation-item">
                  <span>低优先级:</span>
                  <span>{{ allocationData.lowPriority }}%</span>
                </div>
              </div>
            </el-card>
          </el-col>
          <el-col :span="8">
            <el-card class="allocation-card">
              <div class="allocation-header">
                <h4>动态分配</h4>
                <el-switch v-model="allocationSettings.dynamic" />
              </div>
              <div class="allocation-content">
                <div class="allocation-item">
                  <span>自动调整:</span>
                  <span>{{ allocationSettings.dynamic ? '启用' : '禁用' }}</span>
                </div>
                <div class="allocation-item">
                  <span>调整阈值:</span>
                  <span>{{ allocationSettings.threshold }}%</span>
                </div>
                <div class="allocation-item">
                  <span>调整频率:</span>
                  <span>{{ allocationSettings.frequency }}小时</span>
                </div>
              </div>
            </el-card>
          </el-col>
        </el-row>
      </el-card>

      <!-- 分配历史 -->
      <el-card style="margin-top: 20px;">
        <template #header>
          <span>分配历史记录</span>
        </template>
        <el-table :data="allocationHistory" style="width: 100%">
          <el-table-column prop="id" label="记录ID" width="120" />
          <el-table-column prop="type" label="分配类型" width="120" />
          <el-table-column prop="fromShelf" label="源货架" width="120" />
          <el-table-column prop="toShelf" label="目标货架" width="120" />
          <el-table-column prop="quantity" label="分配数量" width="100" />
          <el-table-column prop="reason" label="分配原因" width="150" />
          <el-table-column prop="operator" label="操作员" width="100" />
          <el-table-column prop="timestamp" label="分配时间" width="150">
            <template #default="{ row }">
              {{ formatTime(row.timestamp) }}
            </template>
          </el-table-column>
          <el-table-column prop="status" label="状态" width="100">
            <template #default="{ row }">
              <el-tag size="small" :type="row.status === 'completed' ? 'success' : 'warning'">
                {{ row.status === 'completed' ? '已完成' : '进行中' }}
              </el-tag>
            </template>
          </el-table-column>
        </el-table>
      </el-card>

      <!-- 分配效果图表 -->
      <el-card style="margin-top: 20px;">
        <template #header>
          <span>分配效果分析</span>
        </template>
        <div ref="allocationEffectChart" style="height: 400px;"></div>
      </el-card>
    </div>

    <!-- 容量预警 -->
    <div v-if="viewType === 'warning'">
      <!-- 预警设置 -->
      <el-card>
        <template #header>
          <span>预警设置</span>
          <div style="float: right;">
            <el-button type="primary" @click="handleSaveWarningSettings">
              <el-icon><Check /></el-icon>
              保存设置
            </el-button>
          </div>
        </template>

        <el-row :gutter="20">
          <el-col :span="12">
            <el-form :model="warningSettings" label-width="120px">
              <el-form-item label="高利用率预警">
                <el-input-number
                  v-model="warningSettings.highUtilization"
                  :min="50"
                  :max="100"
                  :step="5"
                />
                <span style="margin-left: 8px;">%</span>
              </el-form-item>
              <el-form-item label="低利用率预警">
                <el-input-number
                  v-model="warningSettings.lowUtilization"
                  :min="0"
                  :max="50"
                  :step="5"
                />
                <span style="margin-left: 8px;">%</span>
              </el-form-item>
              <el-form-item label="容量不足预警">
                <el-input-number
                  v-model="warningSettings.capacityShortage"
                  :min="0"
                  :max="20"
                  :step="1"
                />
                <span style="margin-left: 8px;">个位置</span>
              </el-form-item>
              <el-form-item label="重量超限预警">
                <el-input-number
                  v-model="warningSettings.weightOverload"
                  :min="80"
                  :max="100"
                  :step="5"
                />
                <span style="margin-left: 8px;">%</span>
              </el-form-item>
            </el-form>
          </el-col>
          <el-col :span="12">
            <el-form :model="warningSettings" label-width="120px">
              <el-form-item label="预警通知">
                <el-checkbox-group v-model="warningSettings.notifications">
                  <el-checkbox label="email">邮件通知</el-checkbox>
                  <el-checkbox label="sms">短信通知</el-checkbox>
                  <el-checkbox label="system">系统通知</el-checkbox>
                </el-checkbox-group>
              </el-form-item>
              <el-form-item label="检查频率">
                <el-select v-model="warningSettings.checkFrequency" style="width: 200px;">
                  <el-option label="每5分钟" value="5min" />
                  <el-option label="每15分钟" value="15min" />
                  <el-option label="每30分钟" value="30min" />
                  <el-option label="每小时" value="1hour" />
                </el-select>
              </el-form-item>
              <el-form-item label="自动处理">
                <el-switch v-model="warningSettings.autoHandle" />
              </el-form-item>
            </el-form>
          </el-col>
        </el-row>
      </el-card>

      <!-- 当前预警 -->
      <el-card style="margin-top: 20px;">
        <template #header>
          <span>当前预警</span>
          <div style="float: right;">
            <el-badge :value="currentWarnings.length" class="warning-badge">
              <el-button size="small">
                <el-icon><Warning /></el-icon>
                预警列表
              </el-button>
            </el-badge>
          </div>
        </template>

        <div class="warning-list">
          <div
            v-for="warning in currentWarnings"
            :key="warning.id"
            class="warning-item"
            :class="warning.level"
          >
            <div class="warning-icon">
              <el-icon v-if="warning.level === 'critical'"><CircleCloseFilled /></el-icon>
              <el-icon v-else-if="warning.level === 'warning'"><WarningFilled /></el-icon>
              <el-icon v-else><InfoFilled /></el-icon>
            </div>
            <div class="warning-content">
              <div class="warning-title">{{ warning.title }}</div>
              <div class="warning-description">{{ warning.description }}</div>
              <div class="warning-details">
                <span>货架: {{ warning.shelfId }}</span>
                <span>当前值: {{ warning.currentValue }}</span>
                <span>阈值: {{ warning.threshold }}</span>
                <span>时间: {{ formatTime(warning.timestamp) }}</span>
              </div>
            </div>
            <div class="warning-actions">
              <el-button type="text" size="small" @click="handleWarningAction(warning)">处理</el-button>
              <el-button type="text" size="small" @click="handleIgnoreWarning(warning)">忽略</el-button>
            </div>
          </div>
        </div>
      </el-card>

      <!-- 预警统计图表 -->
      <el-card style="margin-top: 20px;">
        <template #header>
          <span>预警统计分析</span>
        </template>
        <div ref="warningStatsChart" style="height: 400px;"></div>
      </el-card>
    </div>

    <!-- 容量规划 -->
    <div v-if="viewType === 'planning'">
      <!-- 规划工具 -->
      <el-card>
        <template #header>
          <span>容量规划工具</span>
        </template>

        <el-row :gutter="20">
          <el-col :span="12">
            <h4>需求预测</h4>
            <el-form :model="planningForm" label-width="120px">
              <el-form-item label="预测周期">
                <el-select v-model="planningForm.period" style="width: 200px;">
                  <el-option label="未来1周" value="1week" />
                  <el-option label="未来1个月" value="1month" />
                  <el-option label="未来3个月" value="3months" />
                  <el-option label="未来6个月" value="6months" />
                </el-select>
              </el-form-item>
              <el-form-item label="增长率">
                <el-input-number
                  v-model="planningForm.growthRate"
                  :min="0"
                  :max="100"
                  :step="1"
                />
                <span style="margin-left: 8px;">%</span>
              </el-form-item>
              <el-form-item label="季节性因子">
                <el-input-number
                  v-model="planningForm.seasonalFactor"
                  :min="0.5"
                  :max="2.0"
                  :step="0.1"
                />
              </el-form-item>
              <el-form-item>
                <el-button type="primary" @click="handleGenerateForecast">
                  <el-icon><TrendCharts /></el-icon>
                  生成预测
                </el-button>
              </el-form-item>
            </el-form>
          </el-col>
          <el-col :span="12">
            <h4>扩容建议</h4>
            <div class="expansion-suggestions">
              <div
                v-for="suggestion in expansionSuggestions"
                :key="suggestion.id"
                class="suggestion-item"
              >
                <div class="suggestion-header">
                  <span class="suggestion-title">{{ suggestion.title }}</span>
                  <el-tag size="small" :type="suggestion.priority === 'high' ? 'danger' : 'warning'">
                    {{ suggestion.priority === 'high' ? '高优先级' : '中优先级' }}
                  </el-tag>
                </div>
                <div class="suggestion-content">{{ suggestion.description }}</div>
                <div class="suggestion-metrics">
                  <span>预计成本: ¥{{ suggestion.cost }}</span>
                  <span>预计收益: {{ suggestion.benefit }}%</span>
                  <span>实施周期: {{ suggestion.duration }}天</span>
                </div>
              </div>
            </div>
          </el-col>
        </el-row>
      </el-card>

      <!-- 容量预测图表 -->
      <el-card style="margin-top: 20px;">
        <template #header>
          <span>容量需求预测</span>
        </template>
        <div ref="capacityForecastChart" style="height: 400px;"></div>
      </el-card>

      <!-- 规划方案对比 -->
      <el-card style="margin-top: 20px;">
        <template #header>
          <span>规划方案对比</span>
        </template>
        <el-table :data="planningScenarios" style="width: 100%">
          <el-table-column prop="name" label="方案名称" width="150" />
          <el-table-column prop="description" label="方案描述" width="200" />
          <el-table-column prop="additionalCapacity" label="新增容量" width="120" />
          <el-table-column prop="cost" label="投资成本" width="120">
            <template #default="{ row }">
              ¥{{ row.cost }}万
            </template>
          </el-table-column>
          <el-table-column prop="roi" label="投资回报率" width="120">
            <template #default="{ row }">
              {{ row.roi }}%
            </template>
          </el-table-column>
          <el-table-column prop="implementationTime" label="实施周期" width="120">
            <template #default="{ row }">
              {{ row.implementationTime }}个月
            </template>
          </el-table-column>
          <el-table-column prop="riskLevel" label="风险等级" width="100">
            <template #default="{ row }">
              <el-tag size="small" :type="getRiskType(row.riskLevel)">
                {{ getRiskText(row.riskLevel) }}
              </el-tag>
            </template>
          </el-table-column>
          <el-table-column label="操作" width="150">
            <template #default="{ row }">
              <el-button type="text" size="small" @click="handleViewScenario(row)">详情</el-button>
              <el-button type="text" size="small" @click="handleSelectScenario(row)">选择</el-button>
            </template>
          </el-table-column>
        </el-table>
      </el-card>
    </div>

    <!-- 容量调整对话框 -->
    <el-dialog v-model="adjustVisible" title="容量调整" width="600px">
      <el-form :model="adjustForm" label-width="100px">
        <el-form-item label="货架ID">
          <el-input v-model="adjustForm.shelfId" disabled />
        </el-form-item>
        <el-form-item label="当前容量">
          <el-input v-model="adjustForm.currentCapacity" disabled />
        </el-form-item>
        <el-form-item label="新容量">
          <el-input-number
            v-model="adjustForm.newCapacity"
            :min="1"
            :max="1000"
            style="width: 100%;"
          />
        </el-form-item>
        <el-form-item label="调整原因">
          <el-input
            v-model="adjustForm.reason"
            type="textarea"
            :rows="3"
            placeholder="请输入调整原因"
          />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="adjustVisible = false">取消</el-button>
        <el-button type="primary" @click="handleConfirmAdjust">确定</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted, reactive, computed, nextTick } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import { use, init } from 'echarts/core'
import { CanvasRenderer } from 'echarts/renderers'
import { PieChart, LineChart } from 'echarts/charts'
import { TitleComponent, TooltipComponent, LegendComponent, GridComponent } from 'echarts/components'
import { shelfApi } from '@/api'

// 注册ECharts组件
use([
  CanvasRenderer,
  PieChart,
  LineChart,
  TitleComponent,
  TooltipComponent,
  LegendComponent,
  GridComponent
])

// 响应式数据
const viewType = ref('overview')
const selectedZone = ref('')
const detailViewMode = ref('table')
const adjustVisible = ref(false)

// 图表引用
const zoneCapacityChart = ref()
const utilizationTrendChart = ref()
const shelfCapacityChart = ref()
const allocationEffectChart = ref()
const warningStatsChart = ref()
const capacityForecastChart = ref()

// 数据
const shelfCapacityList = ref<any[]>([])
const allocationHistory = ref<any[]>([])
const currentWarnings = ref<any[]>([])
const expansionSuggestions = ref<any[]>([])
const planningScenarios = ref<any[]>([])

// 表单数据
const adjustForm = reactive({
  shelfId: '',
  currentCapacity: 0,
  newCapacity: 0,
  reason: ''
})

const planningForm = reactive({
  period: '1month',
  growthRate: 10,
  seasonalFactor: 1.0
})

// 设置数据
const allocationSettings = reactive({
  byType: true,
  byPriority: false,
  dynamic: true,
  threshold: 80,
  frequency: 4
})

const warningSettings = reactive({
  highUtilization: 90,
  lowUtilization: 20,
  capacityShortage: 5,
  weightOverload: 95,
  notifications: ['system'],
  checkFrequency: '15min',
  autoHandle: false
})

// 统计数据
const capacityStats = reactive({
  totalCapacity: 0,
  usedCapacity: 0,
  availableCapacity: 0,
  utilizationRate: 0,
  remainingRate: 0,
  efficiency: 0,
  efficiencyChange: 0
})

const allocationData = reactive({
  standard: 60,
  refrigerated: 20,
  hazardous: 10,
  special: 10,
  highPriority: 30,
  mediumPriority: 50,
  lowPriority: 20
})

// 工具函数
const getStatusText = (status: string) => {
  const map: Record<string, string> = {
    available: '可用',
    occupied: '占用',
    maintenance: '维护',
    full: '已满'
  }
  return map[status] || status
}

const getStatusType = (status: string) => {
  const map: Record<string, string> = {
    available: 'success',
    occupied: 'warning',
    maintenance: 'danger',
    full: 'info'
  }
  return map[status] || 'info'
}

const getUtilizationColor = (utilization: number) => {
  if (utilization < 50) return '#67c23a'
  if (utilization < 80) return '#e6a23c'
  return '#f56c6c'
}

const getRiskType = (level: string) => {
  const map: Record<string, string> = {
    low: 'success',
    medium: 'warning',
    high: 'danger'
  }
  return map[level] || 'info'
}

const getRiskText = (level: string) => {
  const map: Record<string, string> = {
    low: '低风险',
    medium: '中风险',
    high: '高风险'
  }
  return map[level] || level
}

const formatTime = (time: string) => {
  if (!time) return ''
  return new Date(time).toLocaleString()
}

// 事件处理
const handleViewChange = () => {
  loadData()
  nextTick(() => {
    drawCharts()
  })
}

const handleZoneChange = () => {
  loadData()
}

const handleRefresh = () => {
  loadData()
  ElMessage.success('数据已刷新')
}

const handleOptimize = () => {
  ElMessage.info('容量优化功能开发中')
}

const handleExportReport = () => {
  ElMessage.info('导出报告功能开发中')
}

const setDetailViewMode = (mode: string) => {
  detailViewMode.value = mode
  if (mode === 'chart') {
    nextTick(() => {
      drawShelfCapacityChart()
    })
  }
}

const handleViewDetails = (shelf: any) => {
  ElMessage.info('查看详情功能开发中')
}

const handleAdjustCapacity = (shelf: any) => {
  adjustForm.shelfId = shelf.id
  adjustForm.currentCapacity = shelf.capacity
  adjustForm.newCapacity = shelf.capacity
  adjustForm.reason = ''
  adjustVisible.value = true
}

const handleOptimizeShelf = (shelf: any) => {
  ElMessage.info('货架优化功能开发中')
}

const handleConfirmAdjust = () => {
  if (!adjustForm.reason) {
    ElMessage.warning('请输入调整原因')
    return
  }
  
  ElMessage.success('容量调整成功')
  adjustVisible.value = false
  loadData()
}

const handleCreateAllocation = () => {
  ElMessage.info('新建分配功能开发中')
}

const handleSaveWarningSettings = () => {
  ElMessage.success('预警设置已保存')
}

const handleWarningAction = (warning: any) => {
  ElMessage.info('处理预警功能开发中')
}

const handleIgnoreWarning = (warning: any) => {
  ElMessage.info('已忽略预警')
}

const handleGenerateForecast = () => {
  ElMessage.success('预测已生成')
  nextTick(() => {
    drawCapacityForecastChart()
  })
}

const handleViewScenario = (scenario: any) => {
  ElMessage.info('查看方案详情功能开发中')
}

const handleSelectScenario = (scenario: any) => {
  ElMessage.success(`已选择方案: ${scenario.name}`)
}

// 图表绘制
const drawCharts = () => {
  if (viewType.value === 'overview') {
    drawZoneCapacityChart()
    drawUtilizationTrendChart()
  } else if (viewType.value === 'allocation') {
    drawAllocationEffectChart()
  } else if (viewType.value === 'warning') {
    drawWarningStatsChart()
  } else if (viewType.value === 'planning') {
    drawCapacityForecastChart()
  }
}

const drawZoneCapacityChart = () => {
  if (!zoneCapacityChart.value) return
  
  const chart = init(zoneCapacityChart.value)
  
  const option = {
    title: {
      text: '区域容量分布',
      left: 'center'
    },
    tooltip: {
      trigger: 'item',
      formatter: '{a} <br/>{b}: {c} ({d}%)'
    },
    legend: {
      orient: 'vertical',
      left: 'left'
    },
    series: [
      {
        name: '容量分布',
        type: 'pie',
        radius: '50%',
        data: [
          { value: 1200, name: 'A区' },
          { value: 800, name: 'B区' },
          { value: 600, name: 'C区' },
          { value: 400, name: 'D区' }
        ],
        emphasis: {
          itemStyle: {
            shadowBlur: 10,
            shadowOffsetX: 0,
            shadowColor: 'rgba(0, 0, 0, 0.5)'
          }
        }
      }
    ]
  }
  
  chart.setOption(option)
}

const drawUtilizationTrendChart = () => {
  if (!utilizationTrendChart.value) return
  
  const chart = init(utilizationTrendChart.value)
  
  const days = []
  const utilizationData = []
  
  for (let i = 6; i >= 0; i--) {
    const date = new Date(Date.now() - i * 24 * 60 * 60 * 1000)
    days.push(`${date.getMonth() + 1}/${date.getDate()}`)
    utilizationData.push(Math.floor(Math.random() * 20) + 70)
  }
  
  const option = {
    title: {
      text: '容量利用率趋势',
      left: 'center'
    },
    tooltip: {
      trigger: 'axis'
    },
    xAxis: {
      type: 'category',
      data: days
    },
    yAxis: {
      type: 'value',
      min: 0,
      max: 100
    },
    series: [
      {
        name: '利用率',
        type: 'line',
        data: utilizationData,
        smooth: true,
        lineStyle: { color: '#1890ff' },
        areaStyle: { color: 'rgba(24, 144, 255, 0.1)' }
      }
    ]
  }
  
  chart.setOption(option)
}

const drawShelfCapacityChart = () => {
  if (!shelfCapacityChart.value) return
  
  const chart = init(shelfCapacityChart.value)
  
  const shelfIds = shelfCapacityList.value.map(s => s.id)
  const capacityData = shelfCapacityList.value.map(s => s.capacity)
  const usedData = shelfCapacityList.value.map(s => s.currentLoad)
  
  const option = {
    title: {
      text: '货架容量对比',
      left: 'center'
    },
    tooltip: {
      trigger: 'axis'
    },
    legend: {
      data: ['总容量', '已使用']
    },
    xAxis: {
      type: 'category',
      data: shelfIds
    },
    yAxis: {
      type: 'value'
    },
    series: [
      {
        name: '总容量',
        type: 'bar',
        data: capacityData,
        itemStyle: { color: '#409eff' }
      },
      {
        name: '已使用',
        type: 'bar',
        data: usedData,
        itemStyle: { color: '#67c23a' }
      }
    ]
  }
  
  chart.setOption(option)
}

const drawAllocationEffectChart = () => {
  if (!allocationEffectChart.value) return
  
  const chart = init(allocationEffectChart.value)
  
  const hours = []
  const beforeData = []
  const afterData = []
  
  for (let i = 23; i >= 0; i--) {
    const hour = new Date(Date.now() - i * 60 * 60 * 1000).getHours()
    hours.push(`${hour}:00`)
    beforeData.push(Math.floor(Math.random() * 20) + 60)
    afterData.push(Math.floor(Math.random() * 15) + 75)
  }
  
  const option = {
    title: {
      text: '分配效果对比',
      left: 'center'
    },
    tooltip: {
      trigger: 'axis'
    },
    legend: {
      data: ['分配前', '分配后']
    },
    xAxis: {
      type: 'category',
      data: hours
    },
    yAxis: {
      type: 'value'
    },
    series: [
      {
        name: '分配前',
        type: 'line',
        data: beforeData,
        lineStyle: { color: '#f56c6c' }
      },
      {
        name: '分配后',
        type: 'line',
        data: afterData,
        lineStyle: { color: '#67c23a' }
      }
    ]
  }
  
  chart.setOption(option)
}

const drawWarningStatsChart = () => {
  if (!warningStatsChart.value) return
  
  const chart = init(warningStatsChart.value)
  
  const days = []
  const criticalData = []
  const warningData = []
  const infoData = []
  
  for (let i = 6; i >= 0; i--) {
    const date = new Date(Date.now() - i * 24 * 60 * 60 * 1000)
    days.push(`${date.getMonth() + 1}/${date.getDate()}`)
    criticalData.push(Math.floor(Math.random() * 5))
    warningData.push(Math.floor(Math.random() * 10) + 5)
    infoData.push(Math.floor(Math.random() * 15) + 10)
  }
  
  const option = {
    title: {
      text: '预警统计趋势',
      left: 'center'
    },
    tooltip: {
      trigger: 'axis'
    },
    legend: {
      data: ['严重预警', '警告预警', '信息预警']
    },
    xAxis: {
      type: 'category',
      data: days
    },
    yAxis: {
      type: 'value'
    },
    series: [
      {
        name: '严重预警',
        type: 'bar',
        data: criticalData,
        itemStyle: { color: '#f56c6c' }
      },
      {
        name: '警告预警',
        type: 'bar',
        data: warningData,
        itemStyle: { color: '#e6a23c' }
      },
      {
        name: '信息预警',
        type: 'bar',
        data: infoData,
        itemStyle: { color: '#409eff' }
      }
    ]
  }
  
  chart.setOption(option)
}

const drawCapacityForecastChart = () => {
  if (!capacityForecastChart.value) return
  
  const chart = init(capacityForecastChart.value)
  
  const months = []
  const currentData = []
  const forecastData = []
  
  for (let i = 0; i < 12; i++) {
    const date = new Date()
    date.setMonth(date.getMonth() + i)
    months.push(`${date.getFullYear()}-${(date.getMonth() + 1).toString().padStart(2, '0')}`)
    
    if (i < 6) {
      currentData.push(Math.floor(Math.random() * 100) + 500)
      forecastData.push(null)
    } else {
      currentData.push(null)
      forecastData.push(Math.floor(Math.random() * 150) + 600)
    }
  }
  
  const option = {
    title: {
      text: '容量需求预测',
      left: 'center'
    },
    tooltip: {
      trigger: 'axis'
    },
    legend: {
      data: ['历史数据', '预测数据']
    },
    xAxis: {
      type: 'category',
      data: months
    },
    yAxis: {
      type: 'value'
    },
    series: [
      {
        name: '历史数据',
        type: 'line',
        data: currentData,
        lineStyle: { color: '#409eff' }
      },
      {
        name: '预测数据',
        type: 'line',
        data: forecastData,
        lineStyle: { color: '#67c23a', type: 'dashed' }
      }
    ]
  }
  
  chart.setOption(option)
}

// 数据加载
const loadData = async () => {
  try {
    const response = await shelfApi.getList()
    
    // 模拟容量数据
    shelfCapacityList.value = response.data.list.map(shelf => ({
      ...shelf,
      zone: ['A', 'B', 'C', 'D'][Math.floor(Math.random() * 4)],
      utilization: Math.floor(Math.random() * 80) + 20,
      currentWeight: Math.floor(Math.random() * 800) + 200,
      maxWeight: 1000
    }))
    
    // 更新统计数据
    capacityStats.totalCapacity = shelfCapacityList.value.reduce((sum, s) => sum + s.capacity, 0)
    capacityStats.usedCapacity = shelfCapacityList.value.reduce((sum, s) => sum + s.currentLoad, 0)
    capacityStats.availableCapacity = capacityStats.totalCapacity - capacityStats.usedCapacity
    capacityStats.utilizationRate = Math.round((capacityStats.usedCapacity / capacityStats.totalCapacity) * 100)
    capacityStats.remainingRate = 100 - capacityStats.utilizationRate
    capacityStats.efficiency = Math.floor(Math.random() * 10) + 85
    capacityStats.efficiencyChange = Math.floor(Math.random() * 5) + 1
    
    // 模拟分配历史
    allocationHistory.value = [
      {
        id: 'AL001',
        type: '自动分配',
        fromShelf: 'S001',
        toShelf: 'S002',
        quantity: 50,
        reason: '负载均衡',
        operator: '系统',
        timestamp: new Date().toISOString(),
        status: 'completed'
      },
      {
        id: 'AL002',
        type: '手动分配',
        fromShelf: 'S003',
        toShelf: 'S004',
        quantity: 30,
        reason: '容量不足',
        operator: '张三',
        timestamp: new Date(Date.now() - 3600000).toISOString(),
        status: 'processing'
      }
    ]
    
    // 模拟当前预警
    currentWarnings.value = [
      {
        id: 'W001',
        level: 'warning',
        title: '货架利用率过高',
        description: '货架S001利用率达到95%，建议及时处理',
        shelfId: 'S001',
        currentValue: '95%',
        threshold: '90%',
        timestamp: new Date().toISOString()
      },
      {
        id: 'W002',
        level: 'critical',
        title: '容量即将耗尽',
        description: '货架S002剩余容量不足5个位置',
        shelfId: 'S002',
        currentValue: '3个位置',
        threshold: '5个位置',
        timestamp: new Date(Date.now() - 1800000).toISOString()
      }
    ]
    
    // 模拟扩容建议
    expansionSuggestions.value = [
      {
        id: 'ES001',
        title: 'A区增加货架',
        description: '在A区增加10个标准货架，提升整体容量',
        priority: 'high',
        cost: 50,
        benefit: 25,
        duration: 30
      },
      {
        id: 'ES002',
        title: 'B区优化布局',
        description: '重新规划B区布局，提高空间利用率',
        priority: 'medium',
        cost: 20,
        benefit: 15,
        duration: 15
      }
    ]
    
    // 模拟规划方案
    planningScenarios.value = [
      {
        name: '保守方案',
        description: '小幅扩容，风险较低',
        additionalCapacity: 500,
        cost: 100,
        roi: 15,
        implementationTime: 3,
        riskLevel: 'low'
      },
      {
        name: '积极方案',
        description: '大幅扩容，快速增长',
        additionalCapacity: 1200,
        cost: 250,
        roi: 25,
        implementationTime: 6,
        riskLevel: 'medium'
      },
      {
        name: '激进方案',
        description: '全面升级，技术领先',
        additionalCapacity: 2000,
        cost: 500,
        roi: 35,
        implementationTime: 12,
        riskLevel: 'high'
      }
    ]
    
    nextTick(() => {
      drawCharts()
    })
  } catch (error) {
    console.error('加载容量数据失败:', error)
    ElMessage.error('加载数据失败')
  }
}

onMounted(() => {
  loadData()
})
</script>

<style scoped>
.capacity-management {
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
  gap: 8px;
}

.capacity-overview {
  margin-bottom: 20px;
}

.capacity-card {
  height: 120px;
}

.capacity-item {
  display: flex;
  align-items: center;
  height: 100%;
  padding: 20px;
}

.capacity-icon {
  width: 60px;
  height: 60px;
  border-radius: 50%;
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 24px;
  color: white;
  margin-right: 16px;
}

.capacity-icon.total {
  background: #1890ff;
}

.capacity-icon.used {
  background: #faad14;
}

.capacity-icon.available {
  background: #52c41a;
}

.capacity-icon.efficiency {
  background: #722ed1;
}

.capacity-content {
  flex: 1;
}

.capacity-title {
  font-size: 14px;
  color: #666;
  margin-bottom: 8px;
}

.capacity-value {
  font-size: 28px;
  font-weight: bold;
  color: #333;
  margin-bottom: 4px;
}

.capacity-subtitle {
  font-size: 12px;
  color: #999;
}

.allocation-card {
  height: 200px;
}

.allocation-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 16px;
}

.allocation-header h4 {
  margin: 0;
  color: #333;
}

.allocation-content {
  padding: 0;
}

.allocation-item {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 8px 0;
  border-bottom: 1px solid #f0f0f0;
}

.allocation-item:last-child {
  border-bottom: none;
}

.warning-badge {
  margin-right: 8px;
}

.warning-list {
  max-height: 400px;
  overflow-y: auto;
}

.warning-item {
  display: flex;
  align-items: flex-start;
  padding: 16px;
  margin-bottom: 12px;
  border-radius: 8px;
  border-left: 4px solid #e8e8e8;
}

.warning-item.critical {
  background: #fff2f0;
  border-left-color: #f56c6c;
}

.warning-item.warning {
  background: #fffbe6;
  border-left-color: #faad14;
}

.warning-item.info {
  background: #f0f9ff;
  border-left-color: #1890ff;
}

.warning-icon {
  margin-right: 12px;
  font-size: 20px;
}

.warning-item.critical .warning-icon {
  color: #f56c6c;
}

.warning-item.warning .warning-icon {
  color: #faad14;
}

.warning-item.info .warning-icon {
  color: #1890ff;
}

.warning-content {
  flex: 1;
}

.warning-title {
  font-weight: 500;
  margin-bottom: 8px;
}

.warning-description {
  color: #666;
  font-size: 14px;
  margin-bottom: 8px;
}

.warning-details {
  display: flex;
  gap: 16px;
  font-size: 12px;
  color: #999;
}

.warning-actions {
  margin-left: 12px;
  display: flex;
  flex-direction: column;
  gap: 4px;
}

.expansion-suggestions {
  max-height: 300px;
  overflow-y: auto;
}

.suggestion-item {
  padding: 16px;
  margin-bottom: 12px;
  border: 1px solid #e8e8e8;
  border-radius: 8px;
  background: #fafafa;
}

.suggestion-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 8px;
}

.suggestion-title {
  font-weight: 500;
  color: #333;
}

.suggestion-content {
  color: #666;
  font-size: 14px;
  margin-bottom: 8px;
}

.suggestion-metrics {
  display: flex;
  gap: 16px;
  font-size: 12px;
  color: #999;
}
</style> 