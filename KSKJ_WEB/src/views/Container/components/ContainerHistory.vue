<template>
  <div class="container-history">
    <!-- 查询工具栏 -->
    <div class="search-toolbar">
      <el-form :model="searchForm" inline>
        <el-form-item label="时间范围">
          <el-date-picker
            v-model="searchForm.dateRange"
            type="datetimerange"
            range-separator="至"
            start-placeholder="开始时间"
            end-placeholder="结束时间"
            format="YYYY-MM-DD HH:mm:ss"
            value-format="YYYY-MM-DD HH:mm:ss"
            style="width: 350px;"
          />
        </el-form-item>
        <el-form-item label="料箱ID">
          <el-input
            v-model="searchForm.containerId"
            placeholder="请输入料箱ID"
            style="width: 150px;"
            clearable
          />
        </el-form-item>
        <el-form-item label="操作类型">
          <el-select
            v-model="searchForm.operationType"
            placeholder="请选择操作类型"
            style="width: 150px;"
            clearable
          >
            <el-option label="创建" value="create" />
            <el-option label="移动" value="move" />
            <el-option label="装载" value="load" />
            <el-option label="卸载" value="unload" />
            <el-option label="维护" value="maintenance" />
            <el-option label="删除" value="delete" />
          </el-select>
        </el-form-item>
        <el-form-item label="状态">
          <el-select
            v-model="searchForm.status"
            placeholder="请选择状态"
            style="width: 120px;"
            clearable
          >
            <el-option label="成功" value="success" />
            <el-option label="失败" value="failed" />
            <el-option label="进行中" value="processing" />
          </el-select>
        </el-form-item>
        <el-form-item>
          <el-button type="primary" @click="handleSearch">
            <el-icon><Search /></el-icon>
            查询
          </el-button>
          <el-button @click="handleReset">
            <el-icon><Refresh /></el-icon>
            重置
          </el-button>
          <el-button @click="handleExport">
            <el-icon><Download /></el-icon>
            导出
          </el-button>
        </el-form-item>
      </el-form>
    </div>

    <!-- 统计卡片 -->
    <el-row :gutter="20" class="stats-cards">
      <el-col :span="6">
        <el-card class="stat-card">
          <div class="stat-item">
            <div class="stat-icon total">
              <el-icon><Document /></el-icon>
            </div>
            <div class="stat-content">
              <div class="stat-title">总记录数</div>
              <div class="stat-value">{{ historyStats.total }}</div>
              <div class="stat-subtitle">历史操作记录</div>
            </div>
          </div>
        </el-card>
      </el-col>
      <el-col :span="6">
        <el-card class="stat-card">
          <div class="stat-item">
            <div class="stat-icon success">
              <el-icon><CircleCheck /></el-icon>
            </div>
            <div class="stat-content">
              <div class="stat-title">成功操作</div>
              <div class="stat-value">{{ historyStats.success }}</div>
              <div class="stat-subtitle">成功率 {{ historyStats.successRate }}%</div>
            </div>
          </div>
        </el-card>
      </el-col>
      <el-col :span="6">
        <el-card class="stat-card">
          <div class="stat-item">
            <div class="stat-icon failed">
              <el-icon><CircleClose /></el-icon>
            </div>
            <div class="stat-content">
              <div class="stat-title">失败操作</div>
              <div class="stat-value">{{ historyStats.failed }}</div>
              <div class="stat-subtitle">失败率 {{ historyStats.failedRate }}%</div>
            </div>
          </div>
        </el-card>
      </el-col>
      <el-col :span="6">
        <el-card class="stat-card">
          <div class="stat-item">
            <div class="stat-icon efficiency">
              <el-icon><TrendCharts /></el-icon>
            </div>
            <div class="stat-content">
              <div class="stat-title">平均耗时</div>
              <div class="stat-value">{{ historyStats.avgDuration }}s</div>
              <div class="stat-subtitle">操作效率</div>
            </div>
          </div>
        </el-card>
      </el-col>
    </el-row>

    <!-- 历史记录表格 -->
    <el-card style="margin-top: 20px;">
      <template #header>
        <span>历史记录列表</span>
        <div style="float: right;">
          <el-button-group>
            <el-button :type="viewMode === 'table' ? 'primary' : ''" @click="setViewMode('table')">
              <el-icon><List /></el-icon>
              表格视图
            </el-button>
            <el-button :type="viewMode === 'timeline' ? 'primary' : ''" @click="setViewMode('timeline')">
              <el-icon><Clock /></el-icon>
              时间线视图
            </el-button>
          </el-button-group>
        </div>
      </template>

      <!-- 表格视图 -->
      <div v-if="viewMode === 'table'">
        <el-table
          :data="historyList"
          v-loading="loading"
          style="width: 100%"
          @selection-change="handleSelectionChange"
        >
          <el-table-column type="selection" width="55" />
          <el-table-column prop="id" label="记录ID" width="120" />
          <el-table-column prop="containerId" label="料箱ID" width="120" />
          <el-table-column prop="operationType" label="操作类型" width="100">
            <template #default="{ row }">
              <el-tag size="small" :type="getOperationTypeColor(row.operationType)">
                {{ getOperationTypeText(row.operationType) }}
              </el-tag>
            </template>
          </el-table-column>
          <el-table-column prop="status" label="状态" width="100">
            <template #default="{ row }">
              <el-tag size="small" :type="getStatusType(row.status)">
                {{ getStatusText(row.status) }}
              </el-tag>
            </template>
          </el-table-column>
          <el-table-column prop="fromLocation" label="起始位置" width="120" />
          <el-table-column prop="toLocation" label="目标位置" width="120" />
          <el-table-column prop="operator" label="操作员" width="100" />
          <el-table-column prop="startTime" label="开始时间" width="150">
            <template #default="{ row }">
              {{ formatTime(row.startTime) }}
            </template>
          </el-table-column>
          <el-table-column prop="endTime" label="结束时间" width="150">
            <template #default="{ row }">
              {{ formatTime(row.endTime) }}
            </template>
          </el-table-column>
          <el-table-column prop="duration" label="耗时" width="100">
            <template #default="{ row }">
              {{ formatDuration(row.duration) }}
            </template>
          </el-table-column>
          <el-table-column label="操作" width="150" fixed="right">
            <template #default="{ row }">
              <el-button type="text" size="small" @click="handleViewDetails(row)">详情</el-button>
              <el-button type="text" size="small" @click="handleViewTrace(row)">轨迹</el-button>
              <el-button 
                type="text" 
                size="small" 
                @click="handleRetry(row)"
                v-if="row.status === 'failed'"
              >
                重试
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

      <!-- 时间线视图 -->
      <div v-else class="timeline-view">
        <el-timeline>
          <el-timeline-item
            v-for="record in historyList"
            :key="record.id"
            :timestamp="formatTime(record.startTime)"
            :type="getTimelineType(record.status)"
            :icon="getTimelineIcon(record.operationType)"
            placement="top"
          >
            <el-card class="timeline-card" :class="getTimelineCardClass(record.status)">
              <div class="timeline-header">
                <span class="operation-type">{{ getOperationTypeText(record.operationType) }}</span>
                <el-tag size="small" :type="getStatusType(record.status)">
                  {{ getStatusText(record.status) }}
                </el-tag>
              </div>
              <div class="timeline-content">
                <div class="timeline-info">
                  <span><strong>料箱:</strong> {{ record.containerId }}</span>
                  <span><strong>操作员:</strong> {{ record.operator }}</span>
                  <span><strong>耗时:</strong> {{ formatDuration(record.duration) }}</span>
                </div>
                <div class="timeline-location" v-if="record.fromLocation || record.toLocation">
                  <span v-if="record.fromLocation"><strong>从:</strong> {{ record.fromLocation }}</span>
                  <span v-if="record.toLocation"><strong>到:</strong> {{ record.toLocation }}</span>
                </div>
                <div class="timeline-description" v-if="record.description">
                  {{ record.description }}
                </div>
              </div>
              <div class="timeline-actions">
                <el-button type="text" size="small" @click="handleViewDetails(record)">详情</el-button>
                <el-button type="text" size="small" @click="handleViewTrace(record)">轨迹</el-button>
              </div>
            </el-card>
          </el-timeline-item>
        </el-timeline>
      </div>
    </el-card>

    <!-- 统计图表 -->
    <el-row :gutter="20" style="margin-top: 20px;">
      <el-col :span="12">
        <el-card>
          <template #header>
            <span>操作类型分布</span>
          </template>
          <div ref="operationChart" style="height: 300px;"></div>
        </el-card>
      </el-col>
      <el-col :span="12">
        <el-card>
          <template #header>
            <span>操作趋势分析</span>
          </template>
          <div ref="trendChart" style="height: 300px;"></div>
        </el-card>
      </el-col>
    </el-row>

    <el-row :gutter="20" style="margin-top: 20px;">
      <el-col :span="24">
        <el-card>
          <template #header>
            <span>成功率统计</span>
          </template>
          <div ref="successRateChart" style="height: 400px;"></div>
        </el-card>
      </el-col>
    </el-row>

    <!-- 详情对话框 -->
    <el-dialog v-model="detailVisible" title="操作详情" width="800px">
      <div v-if="currentRecord">
        <el-descriptions :column="2" border>
          <el-descriptions-item label="记录ID">{{ currentRecord.id }}</el-descriptions-item>
          <el-descriptions-item label="料箱ID">{{ currentRecord.containerId }}</el-descriptions-item>
          <el-descriptions-item label="操作类型">
            <el-tag :type="getOperationTypeColor(currentRecord.operationType)">
              {{ getOperationTypeText(currentRecord.operationType) }}
            </el-tag>
          </el-descriptions-item>
          <el-descriptions-item label="状态">
            <el-tag :type="getStatusType(currentRecord.status)">
              {{ getStatusText(currentRecord.status) }}
            </el-tag>
          </el-descriptions-item>
          <el-descriptions-item label="起始位置">{{ currentRecord.fromLocation || '无' }}</el-descriptions-item>
          <el-descriptions-item label="目标位置">{{ currentRecord.toLocation || '无' }}</el-descriptions-item>
          <el-descriptions-item label="操作员">{{ currentRecord.operator }}</el-descriptions-item>
          <el-descriptions-item label="操作耗时">{{ formatDuration(currentRecord.duration) }}</el-descriptions-item>
          <el-descriptions-item label="开始时间">{{ formatTime(currentRecord.startTime) }}</el-descriptions-item>
          <el-descriptions-item label="结束时间">{{ formatTime(currentRecord.endTime) }}</el-descriptions-item>
        </el-descriptions>

        <!-- 操作详情 -->
        <el-card style="margin-top: 20px;" v-if="currentRecord.details">
          <template #header>
            <span>操作详情</span>
          </template>
          <div class="operation-details">
            <div v-if="currentRecord.description" class="detail-item">
              <strong>描述:</strong> {{ currentRecord.description }}
            </div>
            <div v-if="currentRecord.errorMessage" class="detail-item error">
              <strong>错误信息:</strong> {{ currentRecord.errorMessage }}
            </div>
            <div v-if="currentRecord.parameters" class="detail-item">
              <strong>参数:</strong>
              <pre>{{ JSON.stringify(currentRecord.parameters, null, 2) }}</pre>
            </div>
          </div>
        </el-card>

        <!-- 操作步骤 -->
        <el-card style="margin-top: 20px;" v-if="currentRecord.steps">
          <template #header>
            <span>操作步骤</span>
          </template>
          <el-steps :active="currentRecord.steps.length" direction="vertical">
            <el-step
              v-for="(step, index) in currentRecord.steps"
              :key="index"
              :title="step.title"
              :description="step.description"
              :status="step.status"
            >
              <template #icon>
                <el-icon v-if="step.status === 'success'"><CircleCheck /></el-icon>
                <el-icon v-else-if="step.status === 'error'"><CircleClose /></el-icon>
                <el-icon v-else><Clock /></el-icon>
              </template>
            </el-step>
          </el-steps>
        </el-card>
      </div>
    </el-dialog>

    <!-- 轨迹查看对话框 -->
    <el-dialog v-model="traceVisible" title="操作轨迹" width="900px">
      <div v-if="currentRecord">
        <div class="trace-info">
          <el-descriptions :column="3" border size="small">
            <el-descriptions-item label="记录ID">{{ currentRecord.id }}</el-descriptions-item>
            <el-descriptions-item label="料箱ID">{{ currentRecord.containerId }}</el-descriptions-item>
            <el-descriptions-item label="操作类型">{{ getOperationTypeText(currentRecord.operationType) }}</el-descriptions-item>
          </el-descriptions>
        </div>
        
        <!-- 轨迹图表 -->
        <div class="trace-chart">
          <div ref="traceChart" style="height: 300px; margin-top: 20px;"></div>
        </div>
        
        <!-- 轨迹点列表 -->
        <el-card style="margin-top: 20px;">
          <template #header>
            <span>轨迹点详情</span>
          </template>
          <el-table :data="traceData" style="width: 100%" max-height="250">
            <el-table-column type="index" label="序号" width="60" />
            <el-table-column prop="location" label="位置" width="120" />
            <el-table-column prop="action" label="动作" width="100" />
            <el-table-column prop="timestamp" label="时间" width="150">
              <template #default="{ row }">
                {{ formatTime(row.timestamp) }}
              </template>
            </el-table-column>
            <el-table-column prop="duration" label="停留时长" width="100">
              <template #default="{ row }">
                {{ row.duration }}秒
              </template>
            </el-table-column>
            <el-table-column prop="status" label="状态" width="100">
              <template #default="{ row }">
                <el-tag size="small" :type="getStatusType(row.status)">
                  {{ getStatusText(row.status) }}
                </el-tag>
              </template>
            </el-table-column>
            <el-table-column prop="remark" label="备注" />
          </el-table>
        </el-card>
      </div>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted, reactive, computed, nextTick } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import { use } from 'echarts/core'
import { CanvasRenderer } from 'echarts/renderers'
import { PieChart, LineChart, BarChart } from 'echarts/charts'
import { TitleComponent, TooltipComponent, LegendComponent, GridComponent } from 'echarts/components'
import * as echarts from 'echarts'
import { containerApi } from '@/api'

use([
  CanvasRenderer,
  PieChart,
  LineChart,
  BarChart,
  TitleComponent,
  TooltipComponent,
  LegendComponent,
  GridComponent
])

// 响应式数据
const viewMode = ref('table')
const loading = ref(false)
const detailVisible = ref(false)
const traceVisible = ref(false)
const currentRecord = ref<any>(null)
const selectedRecords = ref<any[]>([])

// 图表引用
const operationChart = ref()
const trendChart = ref()
const successRateChart = ref()
const traceChart = ref()

// 数据
const historyList = ref<any[]>([])
const traceData = ref<any[]>([])

// 搜索表单
const searchForm = reactive({
  dateRange: [],
  containerId: '',
  operationType: '',
  status: ''
})

// 分页
const pagination = reactive({
  page: 1,
  pageSize: 20,
  total: 0
})

// 统计数据
const historyStats = computed(() => {
  const total = historyList.value.length
  const success = historyList.value.filter(r => r.status === 'success').length
  const failed = historyList.value.filter(r => r.status === 'failed').length
  const successRate = total > 0 ? Math.round((success / total) * 100) : 0
  const failedRate = total > 0 ? Math.round((failed / total) * 100) : 0
  const avgDuration = total > 0 ? Math.round(historyList.value.reduce((sum, r) => sum + r.duration, 0) / total) : 0
  
  return {
    total,
    success,
    failed,
    successRate,
    failedRate,
    avgDuration
  }
})

// 工具函数
const getOperationTypeText = (type: string) => {
  const map: Record<string, string> = {
    create: '创建',
    move: '移动',
    load: '装载',
    unload: '卸载',
    maintenance: '维护',
    delete: '删除'
  }
  return map[type] || type
}

const getOperationTypeColor = (type: string) => {
  const map: Record<string, string> = {
    create: 'success',
    move: 'primary',
    load: 'warning',
    unload: 'info',
    maintenance: 'warning',
    delete: 'danger'
  }
  return map[type] || 'info'
}

const getStatusText = (status: string) => {
  const map: Record<string, string> = {
    success: '成功',
    failed: '失败',
    processing: '进行中'
  }
  return map[status] || status
}

const getStatusType = (status: string) => {
  const map: Record<string, string> = {
    success: 'success',
    failed: 'danger',
    processing: 'warning'
  }
  return map[status] || 'info'
}

const getTimelineType = (status: string) => {
  const map: Record<string, string> = {
    success: 'success',
    failed: 'danger',
    processing: 'warning'
  }
  return map[status] || 'primary'
}

const getTimelineIcon = (operationType: string) => {
  const map: Record<string, any> = {
    create: 'Plus',
    move: 'Position',
    load: 'Upload',
    unload: 'Download',
    maintenance: 'Tools',
    delete: 'Delete'
  }
  return map[operationType] || 'Document'
}

const getTimelineCardClass = (status: string) => {
  return `timeline-${status}`
}

const formatTime = (time: string) => {
  if (!time) return ''
  return new Date(time).toLocaleString()
}

const formatDuration = (seconds: number) => {
  if (seconds < 60) return `${seconds}秒`
  const minutes = Math.floor(seconds / 60)
  const remainingSeconds = seconds % 60
  return `${minutes}分${remainingSeconds}秒`
}

// 事件处理
const setViewMode = (mode: string) => {
  viewMode.value = mode
}

const handleSearch = () => {
  pagination.page = 1
  loadData()
}

const handleReset = () => {
  searchForm.dateRange = []
  searchForm.containerId = ''
  searchForm.operationType = ''
  searchForm.status = ''
  pagination.page = 1
  loadData()
}

const handleExport = () => {
  if (selectedRecords.value.length === 0) {
    ElMessage.warning('请先选择要导出的记录')
    return
  }
  ElMessage.info('导出功能开发中')
}

const handleSelectionChange = (selection: any[]) => {
  selectedRecords.value = selection
}

const handleViewDetails = (record: any) => {
  currentRecord.value = {
    ...record,
    details: true,
    parameters: {
      priority: 'medium',
      timeout: 300,
      retryCount: 3
    },
    steps: [
      {
        title: '初始化',
        description: '准备执行操作',
        status: 'success'
      },
      {
        title: '执行操作',
        description: '正在执行具体操作',
        status: record.status === 'success' ? 'success' : 'error'
      },
      {
        title: '完成',
        description: '操作执行完成',
        status: record.status === 'success' ? 'success' : 'error'
      }
    ]
  }
  detailVisible.value = true
}

const handleViewTrace = (record: any) => {
  currentRecord.value = record
  loadTraceData(record.id)
  traceVisible.value = true
}

const handleRetry = async (record: any) => {
  try {
    await ElMessageBox.confirm(
      `确定要重试操作 "${record.id}" 吗？`,
      '确认重试',
      {
        confirmButtonText: '确定',
        cancelButtonText: '取消',
        type: 'warning'
      }
    )
    
    ElMessage.success('重试操作已提交')
    loadData()
  } catch (error) {
    if (error !== 'cancel') {
      ElMessage.error('重试失败')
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

// 图表绘制
const drawCharts = () => {
  nextTick(() => {
    drawOperationChart()
    drawTrendChart()
    drawSuccessRateChart()
  })
}

const drawOperationChart = () => {
  if (!operationChart.value) return
  
  const chart = echarts.init(operationChart.value)
  
  const operationTypes = ['create', 'move', 'load', 'unload', 'maintenance', 'delete']
  const data = operationTypes.map(type => ({
    name: getOperationTypeText(type),
    value: historyList.value.filter(r => r.operationType === type).length
  }))
  
  const option = {
    title: {
      text: '操作类型分布',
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
        name: '操作类型',
        type: 'pie',
        radius: '50%',
        data: data,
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

const drawTrendChart = () => {
  if (!trendChart.value) return
  
  const chart = echarts.init(trendChart.value)
  
  const days = []
  const successData = []
  const failedData = []
  
  for (let i = 6; i >= 0; i--) {
    const date = new Date(Date.now() - i * 24 * 60 * 60 * 1000)
    days.push(`${date.getMonth() + 1}/${date.getDate()}`)
    successData.push(Math.floor(Math.random() * 50) + 20)
    failedData.push(Math.floor(Math.random() * 10) + 2)
  }
  
  const option = {
    title: {
      text: '操作趋势分析',
      left: 'center'
    },
    tooltip: {
      trigger: 'axis'
    },
    legend: {
      data: ['成功', '失败']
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
        name: '成功',
        type: 'line',
        data: successData,
        smooth: true,
        lineStyle: { color: '#67c23a' },
        areaStyle: { color: 'rgba(103, 194, 58, 0.1)' }
      },
      {
        name: '失败',
        type: 'line',
        data: failedData,
        smooth: true,
        lineStyle: { color: '#f56c6c' },
        areaStyle: { color: 'rgba(245, 108, 108, 0.1)' }
      }
    ]
  }
  
  chart.setOption(option)
}

const drawSuccessRateChart = () => {
  if (!successRateChart.value) return
  
  const chart = echarts.init(successRateChart.value)
  
  const hours = []
  const successRateData = []
  
  for (let i = 23; i >= 0; i--) {
    const hour = new Date(Date.now() - i * 60 * 60 * 1000).getHours()
    hours.push(`${hour}:00`)
    successRateData.push(Math.floor(Math.random() * 20) + 80)
  }
  
  const option = {
    title: {
      text: '24小时成功率统计',
      left: 'center'
    },
    tooltip: {
      trigger: 'axis',
      formatter: '{b}: {c}%'
    },
    xAxis: {
      type: 'category',
      data: hours
    },
    yAxis: {
      type: 'value',
      min: 0,
      max: 100,
      axisLabel: {
        formatter: '{value}%'
      }
    },
    series: [
      {
        name: '成功率',
        type: 'bar',
        data: successRateData,
        itemStyle: {
          color: function(params: any) {
            const value = params.value
            if (value >= 95) return '#67c23a'
            if (value >= 85) return '#e6a23c'
            return '#f56c6c'
          }
        }
      }
    ]
  }
  
  chart.setOption(option)
}

const drawTraceChart = () => {
  if (!traceChart.value) return
  
  const chart = echarts.init(traceChart.value)
  
  const data = traceData.value.map((point, index) => [index, point.duration])
  
  const option = {
    title: {
      text: '操作轨迹时间线',
      left: 'center'
    },
    tooltip: {
      trigger: 'item',
      formatter: (params: any) => {
        const point = traceData.value[params.dataIndex]
        return `位置: ${point.location}<br/>动作: ${point.action}<br/>停留: ${point.duration}秒`
      }
    },
    xAxis: {
      type: 'category',
      data: traceData.value.map((_, index) => `步骤${index + 1}`)
    },
    yAxis: {
      type: 'value',
      name: '停留时间(秒)'
    },
    series: [
      {
        name: '轨迹',
        type: 'line',
        data: data.map(d => d[1]),
        lineStyle: { color: '#1890ff', width: 3 },
        symbol: 'circle',
        symbolSize: 8,
        itemStyle: { color: '#1890ff' }
      }
    ]
  }
  
  chart.setOption(option)
}

// 数据加载
const loadData = async () => {
  loading.value = true
  try {
    // 模拟历史记录数据
    const mockData = []
    const operationTypes = ['create', 'move', 'load', 'unload', 'maintenance', 'delete']
    const statuses = ['success', 'failed', 'processing']
    const operators = ['张三', '李四', '王五', '赵六']
    
    for (let i = 0; i < 100; i++) {
      const startTime = new Date(Date.now() - Math.random() * 30 * 24 * 60 * 60 * 1000)
      const duration = Math.floor(Math.random() * 300) + 30
      const endTime = new Date(startTime.getTime() + duration * 1000)
      
      mockData.push({
        id: `H${String(i + 1).padStart(4, '0')}`,
        containerId: `C${String(Math.floor(Math.random() * 100) + 1).padStart(3, '0')}`,
        operationType: operationTypes[Math.floor(Math.random() * operationTypes.length)],
        status: statuses[Math.floor(Math.random() * statuses.length)],
        fromLocation: Math.random() > 0.5 ? `A${Math.floor(Math.random() * 10) + 1}` : null,
        toLocation: Math.random() > 0.5 ? `B${Math.floor(Math.random() * 10) + 1}` : null,
        operator: operators[Math.floor(Math.random() * operators.length)],
        startTime: startTime.toISOString(),
        endTime: endTime.toISOString(),
        duration: duration,
        description: '操作执行正常',
        errorMessage: Math.random() > 0.8 ? '网络连接超时' : null
      })
    }
    
    // 应用搜索过滤
    let filteredData = mockData
    
    if (searchForm.containerId) {
      filteredData = filteredData.filter(r => 
        r.containerId.toLowerCase().includes(searchForm.containerId.toLowerCase())
      )
    }
    
    if (searchForm.operationType) {
      filteredData = filteredData.filter(r => r.operationType === searchForm.operationType)
    }
    
    if (searchForm.status) {
      filteredData = filteredData.filter(r => r.status === searchForm.status)
    }
    
    if (searchForm.dateRange && searchForm.dateRange.length === 2) {
      const [startDate, endDate] = searchForm.dateRange
      filteredData = filteredData.filter(r => {
        const recordTime = new Date(r.startTime)
        return recordTime >= new Date(startDate) && recordTime <= new Date(endDate)
      })
    }
    
    // 分页
    const start = (pagination.page - 1) * pagination.pageSize
    const end = start + pagination.pageSize
    
    historyList.value = filteredData.slice(start, end)
    pagination.total = filteredData.length
    
    drawCharts()
  } catch (error) {
    console.error('加载历史记录失败:', error)
    ElMessage.error('加载数据失败')
  } finally {
    loading.value = false
  }
}

const loadTraceData = (recordId: string) => {
  // 模拟轨迹数据
  const actions = ['开始', '移动', '到达', '装载', '移动', '卸载', '完成']
  const locations = ['A001', 'A002', 'B001', 'B002', 'C001']
  
  traceData.value = actions.map((action, index) => ({
    location: locations[Math.floor(Math.random() * locations.length)],
    action: action,
    timestamp: new Date(Date.now() - (actions.length - index) * 60 * 1000).toISOString(),
    duration: Math.floor(Math.random() * 60) + 10,
    status: index < actions.length - 1 ? 'success' : 'success',
    remark: index === 3 ? '装载完成' : ''
  }))
  
  nextTick(() => {
    drawTraceChart()
  })
}

onMounted(() => {
  loadData()
})
</script>

<style scoped>
.container-history {
  padding: 0;
}

.search-toolbar {
  margin-bottom: 20px;
  padding: 16px;
  background: #f8f9fa;
  border-radius: 8px;
}

.stats-cards {
  margin-bottom: 20px;
}

.stat-card {
  height: 120px;
}

.stat-item {
  display: flex;
  align-items: center;
  height: 100%;
  padding: 20px;
}

.stat-icon {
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

.stat-icon.total {
  background: #1890ff;
}

.stat-icon.success {
  background: #52c41a;
}

.stat-icon.failed {
  background: #f56c6c;
}

.stat-icon.efficiency {
  background: #722ed1;
}

.stat-content {
  flex: 1;
}

.stat-title {
  font-size: 14px;
  color: #666;
  margin-bottom: 8px;
}

.stat-value {
  font-size: 28px;
  font-weight: bold;
  color: #333;
  margin-bottom: 4px;
}

.stat-subtitle {
  font-size: 12px;
  color: #999;
}

.pagination-container {
  display: flex;
  justify-content: center;
  margin-top: 20px;
}

.timeline-view {
  max-height: 600px;
  overflow-y: auto;
  padding: 20px;
}

.timeline-card {
  margin-bottom: 16px;
  transition: all 0.3s ease;
}

.timeline-card:hover {
  box-shadow: 0 4px 12px rgba(0, 0, 0, 0.15);
}

.timeline-card.timeline-success {
  border-left: 4px solid #52c41a;
}

.timeline-card.timeline-failed {
  border-left: 4px solid #f56c6c;
}

.timeline-card.timeline-processing {
  border-left: 4px solid #faad14;
}

.timeline-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 12px;
}

.operation-type {
  font-weight: bold;
  font-size: 16px;
}

.timeline-content {
  margin-bottom: 12px;
}

.timeline-info {
  display: flex;
  gap: 20px;
  margin-bottom: 8px;
  font-size: 13px;
}

.timeline-location {
  display: flex;
  gap: 20px;
  margin-bottom: 8px;
  font-size: 13px;
  color: #666;
}

.timeline-description {
  font-size: 13px;
  color: #999;
}

.timeline-actions {
  display: flex;
  gap: 8px;
}

.operation-details {
  padding: 0;
}

.detail-item {
  margin-bottom: 12px;
  font-size: 14px;
}

.detail-item.error {
  color: #f56c6c;
}

.detail-item pre {
  background: #f5f5f5;
  padding: 12px;
  border-radius: 4px;
  font-size: 12px;
  margin-top: 8px;
}

.trace-info {
  margin-bottom: 20px;
}

.trace-chart {
  border: 1px solid #e8e8e8;
  border-radius: 8px;
  overflow: hidden;
}
</style> 