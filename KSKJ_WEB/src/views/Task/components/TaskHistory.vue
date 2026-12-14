<template>
  <div class="task-history">
    <!-- 工具栏 -->
    <div class="toolbar">
      <div class="toolbar-left">
        <!-- 日期范围选择 -->
        <el-date-picker
          v-model="dateRange"
          type="daterange"
          range-separator="至"
          start-placeholder="开始日期"
          end-placeholder="结束日期"
          style="width: 240px;"
          :shortcuts="dateShortcuts"
          @change="handleDateChange"
        />

        <!-- 任务类型筛选（简化版） -->
        <el-select 
          v-model="typeFilter" 
          placeholder="任务类型" 
          style="width: 140px;" 
          clearable
          @change="handleFilterChange"
        >
          <el-option label="全部类型" value="" />
          <el-option label="入库任务" value="入库任务" />
          <el-option label="出库任务" value="出库任务" />          
        </el-select>        

        <!-- 容器号搜索 -->
        <el-input
          v-model="podIdFilter"
          placeholder="容器号"
          style="width: 140px;"
          clearable
          @change="handleFilterChange"
        >
          <template #prefix>
            <el-icon><Box /></el-icon>
          </template>
        </el-input>

        <!-- 位置搜索 -->
        <el-input
          v-model="locationFilter"
          placeholder="位置"
          style="width: 140px;"
          clearable
          @change="handleFilterChange"
        >
          <template #prefix>
            <el-icon><Location /></el-icon>
          </template>
        </el-input>

        <!-- 任务ID搜索 -->
        <el-input
          v-model="searchKeyword"
          placeholder="搜索任务ID"
          style="width: 200px;"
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
        
        <!-- 高级搜索按钮 -->
        <el-button type="text" @click="showAdvancedSearch = !showAdvancedSearch">
          <el-icon><Setting /></el-icon>
          {{ showAdvancedSearch ? '收起' : '高级搜索' }}
        </el-button>
      </div>
      <div class="toolbar-right">
        <el-button @click="handleStatistics">
          <el-icon><DataAnalysis /></el-icon>
          统计分析
        </el-button>
      </div>
    </div>

    <!-- 高级搜索区域 -->
    <el-collapse-transition>
      <div v-show="showAdvancedSearch" class="advanced-search">
        <el-card>
          <template #header>
            <span>高级搜索</span>
          </template>
          <el-form :model="advancedFilters" label-width="100px">
            <el-row :gutter="20">
              <el-col :span="8">
                <el-form-item label="创建时间">
                  <el-date-picker
                    v-model="advancedFilters.creationTimeRange"
                    type="datetimerange"
                    range-separator="至"
                    start-placeholder="开始时间"
                    end-placeholder="结束时间"
                    style="width: 100%;"
                  />
                </el-form-item>
              </el-col>
              <el-col :span="8">
                <el-form-item label="完成时间">
                  <el-date-picker
                    v-model="advancedFilters.completionTimeRange"
                    type="datetimerange"
                    range-separator="至"
                    start-placeholder="开始时间"
                    end-placeholder="结束时间"
                    style="width: 100%;"
                  />
                </el-form-item>
              </el-col>
              <el-col :span="8">
                <el-form-item label="执行时长">
                  <el-input-number
                    v-model="advancedFilters.minDuration"
                    placeholder="最小时长(分钟)"
                    :min="0"
                    style="width: 48%;"
                  />
                  <span style="margin: 0 2%;">-</span>
                  <el-input-number
                    v-model="advancedFilters.maxDuration"
                    placeholder="最大时长(分钟)"
                    :min="0"
                    style="width: 48%;"
                  />
                </el-form-item>
              </el-col>
            </el-row>
            <el-row :gutter="20">
              <el-col :span="8">
                <el-form-item label="AGV编号">
                  <el-input
                    v-model="advancedFilters.agvId"
                    placeholder="请输入AGV编号"
                    clearable
                  />
                </el-form-item>
              </el-col>
              <el-col :span="8">
                <el-form-item label="优先级">
                  <el-select v-model="advancedFilters.priority" placeholder="请选择优先级" clearable>
                    <el-option label="高" value="high" />
                    <el-option label="中" value="medium" />
                    <el-option label="低" value="low" />
                  </el-select>
                </el-form-item>
              </el-col>
              <el-col :span="8">
                <el-form-item>
                  <el-button type="primary" @click="handleAdvancedSearch">搜索</el-button>
                  <el-button @click="handleAdvancedReset">重置</el-button>
                </el-form-item>
              </el-col>
            </el-row>
          </el-form>
        </el-card>
      </div>
    </el-collapse-transition>

    <!-- 查询结果统计 -->
    <div class="search-result-info">
      <el-text type="info">
        共找到 {{ pagination.total }} 条记录
        <template v-if="hasActiveFilters">
          （
          <el-button type="primary" link @click="handleReset">清除所有筛选条件</el-button>
          ）
        </template>
      </el-text>
    </div>

    <!-- 统计卡片 -->
    <el-row :gutter="20" class="stats-cards">
      <el-col :span="6">
        <el-card>
          <div class="stat-item">
            <div class="stat-icon completed">
              <el-icon><Check /></el-icon>
            </div>
            <div class="stat-content">
              <div class="stat-title">已完成任务</div>
              <div class="stat-value">{{ historyStats.totalCompleted }}</div>
            </div>
          </div>
        </el-card>
      </el-col>
      <el-col :span="6">
        <el-card>
          <div class="stat-item">
            <div class="stat-icon pending">
              <el-icon><Clock /></el-icon>
            </div>
            <div class="stat-content">
              <div class="stat-title">待执行任务</div>
              <div class="stat-value">{{ historyStats.totalPending }}</div>
            </div>
          </div>
        </el-card>
      </el-col>
      <el-col :span="6">
        <el-card>
          <div class="stat-item">
            <div class="stat-icon success-rate">
              <el-icon><TrendCharts /></el-icon>
            </div>
            <div class="stat-content">
              <div class="stat-title">成功率</div>
              <div class="stat-value">{{ historyStats.successRate }}%</div>
            </div>
          </div>
        </el-card>
      </el-col>
      <el-col :span="6">
        <el-card>
          <div class="stat-item">
            <div class="stat-icon efficiency">
              <el-icon><Cpu /></el-icon>
            </div>
            <div class="stat-content">
              <div class="stat-title">系统效率</div>
              <div class="stat-value">{{ historyStats.systemEfficiency }}%</div>
            </div>
          </div>
        </el-card>
      </el-col>
    </el-row>

    <!-- 历史记录表格 -->
    <el-card>
      <template #header>
        <span>历史记录</span>
        <div style="float: right;">
          <el-button type="text" @click="handleRefresh">
            <el-icon><Refresh /></el-icon>
            刷新
          </el-button>
        </div>
      </template>
      <el-table
        :data="historyList"
        v-loading="loading"
        style="width: 100%"
        @sort-change="handleSortChange"
      >
        <el-table-column prop="WmsTaskID" label="WMS任务ID" width="150" sortable="custom" />
        <el-table-column prop="WmsTaskType" label="类型" width="120">
          <template #default="{ row }">
            <el-tag size="small">{{ row.WmsTaskType }}</el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="Statu" label="状态" width="120">
          <template #default="{ row }">
            <el-tag size="small" :type="getStatusType(row.Statu)">
              {{ row.Statu }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="Podid" label="容器号" width="120" />
        <!-- NAN_T 2026-10-09: 起始/目标位置优先显示 WMS 站点名称，映射不到则显示原 TES 值 -->
        <el-table-column prop="CurrentPosition" label="起始位置" width="120">
          <template #default="{ row }">{{ toWmsStationName(row.CurrentPosition) }}</template>
        </el-table-column>
        <el-table-column prop="TargetLocation" label="目标位置" width="120">
          <template #default="{ row }">{{ toWmsStationName(row.TargetLocation) }}</template>
        </el-table-column>
        <!-- NAN_T 2026-09-24: 任务节点（跨地图移库阶段）列 -->
        <el-table-column prop="MoveStage" label="任务节点" width="140">
          <template #default="{ row }">
            <el-tag v-if="row.MoveStage" size="small" type="info">{{ row.MoveStage }}</el-tag>
            <span v-else>-</span>
          </template>
        </el-table-column>
        <!-- NAN_T 2026-09-24: 输送线（PLC）指令类型列 -->
        <el-table-column prop="ConveMessType" label="指令类型" width="100">
          <template #default="{ row }">
            <el-tag v-if="row.ConveMessType" size="small" type="warning">{{ row.ConveMessType }}</el-tag>
            <span v-else>-</span>
          </template>
        </el-table-column>
        <!-- NAN_T 2026-09-24: 关联任务数（同一 WMS 任务号下的记录条数） -->
        <el-table-column prop="SubTaskCount" label="关联数" width="90">
          <template #default="{ row }">
            <el-tag v-if="row.SubTaskCount > 1" size="small" type="success">{{ row.SubTaskCount }}</el-tag>
            <span v-else>{{ row.SubTaskCount || 1 }}</span>
          </template>
        </el-table-column>
        <el-table-column prop="CreationTime" label="创建时间" width="150" sortable="custom">
          <template #default="{ row }">
            {{ formatTime(row.CreationTime) }}
          </template>
        </el-table-column>
        <el-table-column prop="CompletionTime" label="结束时间" width="150" sortable="custom">
          <template #default="{ row }">
            {{ formatTime(row.CompletionTime) }}
          </template>
        </el-table-column>
        <el-table-column label="操作" width="120" fixed="right">
          <template #default="{ row }">
            <el-button type="text" size="small" @click="handleViewDetail(row)">详情</el-button>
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

    <!-- 任务详情对话框 -->
    <el-dialog v-model="detailVisible" title="任务详情" width="1000px">
      <div v-if="currentTask">
        <el-descriptions :column="2" border>
          <el-descriptions-item label="WMS任务ID">{{ currentTask.WmsTaskID }}</el-descriptions-item>
          <el-descriptions-item label="任务类型">
            <el-tag>{{ currentTask.WmsTaskType }}</el-tag>
          </el-descriptions-item>
          <el-descriptions-item label="状态">
            <el-tag :type="getStatusType(currentTask.Statu)">
              {{ currentTask.Statu }}
            </el-tag>
          </el-descriptions-item>
          <el-descriptions-item label="容器号">{{ currentTask.Podid }}</el-descriptions-item>
          <!-- NAN_T 2026-10-09: 起始/目标位置优先显示 WMS 站点名称 -->
          <el-descriptions-item label="起始位置">{{ toWmsStationName(currentTask.CurrentPosition) }}</el-descriptions-item>
          <el-descriptions-item label="目标位置">{{ toWmsStationName(currentTask.TargetLocation) }}</el-descriptions-item>
          <el-descriptions-item label="创建时间">{{ formatTime(currentTask.CreationTime) }}</el-descriptions-item>
          <el-descriptions-item label="结束时间">{{ formatTime(currentTask.CompletionTime) }}</el-descriptions-item>
        </el-descriptions>

        <!-- NAN_T 2026-09-24: 关联任务（同一 WMS 任务号下的所有记录） -->
        <div class="related-tasks" v-loading="relatedLoading">
          <div class="related-title">
            关联任务（同一 WMS 任务号 "{{ currentTask.WmsTaskID || currentTask.WcsId }}" 下共 {{ relatedTasks.length }} 条）
          </div>
          <el-table :data="relatedTasks" size="small" border stripe>
            <el-table-column prop="WcsId" label="WCS任务号" width="180" show-overflow-tooltip />
            <el-table-column prop="TesTaskID" label="TES任务ID" width="140" show-overflow-tooltip />
            <el-table-column prop="WmsTaskType" label="类型" width="110" />
            <el-table-column prop="Statu" label="状态" width="120">
              <template #default="{ row }">
                <el-tag size="small" :type="getStatusType(row.Statu)">{{ row.Statu }}</el-tag>
              </template>
            </el-table-column>
            <!-- NAN_T 2026-10-09: 关联任务起始/目标位置优先显示 WMS 站点名称 -->
            <el-table-column prop="CurrentPosition" label="起始位置" width="100" show-overflow-tooltip>
              <template #default="{ row }">{{ toWmsStationName(row.CurrentPosition) }}</template>
            </el-table-column>
            <el-table-column prop="TargetLocation" label="目标位置" width="100" show-overflow-tooltip>
              <template #default="{ row }">{{ toWmsStationName(row.TargetLocation) }}</template>
            </el-table-column>
            <el-table-column prop="MoveStage" label="任务节点" width="100">
              <template #default="{ row }">{{ row.MoveStage || '-' }}</template>
            </el-table-column>
            <el-table-column prop="CreationTime" label="创建时间" width="150">
              <template #default="{ row }">{{ formatTime(row.CreationTime) }}</template>
            </el-table-column>
            <el-table-column prop="CompletionTime" label="完成时间" width="150">
              <template #default="{ row }">{{ formatTime(row.CompletionTime) }}</template>
            </el-table-column>
          </el-table>
        </div>
      </div>
    </el-dialog>

    <!-- 统计分析对话框 -->
    <el-dialog v-model="statisticsVisible" title="统计分析" width="1000px">
      <el-tabs v-model="activeStatTab">
        <el-tab-pane label="时间分析" name="time">
          <div ref="timeChart" style="height: 400px;"></div>
        </el-tab-pane>
        <el-tab-pane label="类型分析" name="type">
          <div ref="typeChart" style="height: 400px;"></div>
        </el-tab-pane>
        <el-tab-pane label="状态分析" name="status">
          <div ref="statusChart" style="height: 400px;"></div>
        </el-tab-pane>
      </el-tabs>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted, computed, reactive, nextTick } from 'vue'
import { ElMessage } from 'element-plus'
import { use } from 'echarts/core'
import { CanvasRenderer } from 'echarts/renderers'
import { LineChart, BarChart, PieChart } from 'echarts/charts'
import { TitleComponent, TooltipComponent, LegendComponent, GridComponent } from 'echarts/components'
import * as echarts from 'echarts'
import { taskApi, stationNameApi, storagelocationApi } from '@/api'
import type { StationNameMap } from '@/api'
import type { Task } from '@/types'

use([
  CanvasRenderer,
  LineChart,
  BarChart,
  PieChart,
  TitleComponent,
  TooltipComponent,
  LegendComponent,
  GridComponent
])

// 响应式数据
const loading = ref(false)

// NAN_T 2026-10-09: 站点名称映射 TesStationName → WmsStationName（站点没有 WMS 名时回退原值）
const stationMap = ref<Map<string, string>>(new Map())
// NAN_T 2026-10-14: 货位映射 TES Location → WMS Wmsreference，供起始/终点位置展示 WMS 货位地址
const storageMap = ref<Map<string, string>>(new Map())

// NAN_T 2026-10-09: 把 TES 站点名转成 WMS 站点名，映射不到则返回原值
// NAN_T 2026-10-14: 先查站点映射（PLC工位号/TES站点→WMS站点名），查不到再查货位映射（TES Location→WMS货位地址），都查不到返回原值
const toWmsStationName = (tesName?: string): string => {
  if (!tesName) return '-'
  return stationMap.value.get(tesName) || storageMap.value.get(tesName) || tesName
}

// NAN_T 2026-10-09: 加载站点名称映射表
// 同一条记录可能同时有 TesStationName 和 WmsStationName（直接映射）；
// 也可能分开存（Tes 记录和 WMS 记录通过 PLCStationName 关联），故用 PLC 桥梁补充映射
// NAN_T 2026-10-14: 后端返回 camelCase 字段；stationMap 的 key 同时包含 TesStationName 和 PLCStationName，
// 使得历史记录里的 PLC 工位号（如 6004）也能映射到 WMS 名（如 PORT02）展示
const loadStationNames = async () => {
  try {
    const res = await stationNameApi.getList()
    const list = res.data || []
    const m = new Map<string, string>()          // key: TesStationName 或 PLCStationName → WmsStationName
    const plcToWms = new Map<string, string>()   // PLCStationName → WmsStationName
    const tesToPlc = new Map<string, string>()   // TesStationName → PLCStationName
    list.forEach((s: StationNameMap) => {
      const wms = s.wmsStationName || ''
      const plc = s.plcStationName || ''
      const tes = s.tesStationName || ''
      if (plc && wms) {
        plcToWms.set(plc, wms)
        m.set(plc, wms)   // PLC 工位号直接映射，供 CurrentPosition/TargetLocation 展示
      }
      if (tes && plc) {
        tesToPlc.set(tes, plc)
      }
      // 同一条记录同时有两者，直接映射
      if (tes && wms) {
        m.set(tes, wms)
      }
    })
    // 通过 PLC 桥梁补充映射：TES → PLC → WMS
    tesToPlc.forEach((plc, tes) => {
      if (!m.has(tes)) {
        const wms = plcToWms.get(plc)
        if (wms) m.set(tes, wms)
      }
    })
    stationMap.value = m
  } catch (e) {
    console.error('加载站点名称映射失败:', e)
  }
}

// NAN_T 2026-10-14: 加载货位映射 TES Location → WMS Wmsreference（站点映射不到时用于货位展示）
const loadStorageNames = async () => {
  try {
    const res = await storagelocationApi.getList({ pageIndex: 1, pageSize: 99999 })
    const list = (res.data as any)?.list || (res.data as any)?.records || (res.data as any) || []
    const m = new Map<string, string>()
    list.forEach((s: any) => {
      const loc = s.location || s.Location || ''
      const wms = s.wmsreference || s.Wmsreference || ''
      if (loc && wms) m.set(loc, wms)
    })
    storageMap.value = m
  } catch (e) {
    console.error('加载货位映射失败:', e)
  }
}
const dateRange = ref<[Date, Date] | null>(null)
// 移除状态筛选器变量 statusFilter
const typeFilter = ref('')
const searchKeyword = ref('')
const podIdFilter = ref('')
const locationFilter = ref('')
const showAdvancedSearch = ref(false)
const detailVisible = ref(false)
// NAN_T 2026-09-24: 关联任务（同一 WMS 任务号下的所有记录）
const relatedTasks = ref<Task[]>([])
const relatedLoading = ref(false)
const statisticsVisible = ref(false)
const activeStatTab = ref('time')
const currentTask = ref<Task | null>(null)

// 高级搜索条件
const advancedFilters = reactive({
  creationTimeRange: null as [Date, Date] | null,
  completionTimeRange: null as [Date, Date] | null,
  minDuration: null as number | null,
  maxDuration: null as number | null,
  agvId: '',
  priority: ''
})

// 日期快捷选项
const dateShortcuts = [
  {
    text: '今天',
    value: () => {
      const start = new Date()
      start.setHours(0, 0, 0, 0)
      const end = new Date()
      end.setHours(23, 59, 59, 999)
      return [start, end]
    }
  },
  {
    text: '昨天',
    value: () => {
      const start = new Date()
      start.setDate(start.getDate() - 1)
      start.setHours(0, 0, 0, 0)
      const end = new Date()
      end.setDate(end.getDate() - 1)
      end.setHours(23, 59, 59, 999)
      return [start, end]
    }
  },
  {
    text: '最近7天',
    value: () => {
      const end = new Date()
      end.setHours(23, 59, 59, 999)
      const start = new Date()
      start.setDate(start.getDate() - 7)
      start.setHours(0, 0, 0, 0)
      return [start, end]
    }
  },
  {
    text: '最近30天',
    value: () => {
      const end = new Date()
      end.setHours(23, 59, 59, 999)
      const start = new Date()
      start.setDate(start.getDate() - 30)
      start.setHours(0, 0, 0, 0)
      return [start, end]
    }
  },
  {
    text: '本月',
    value: () => {
      const start = new Date()
      start.setDate(1)
      start.setHours(0, 0, 0, 0)
      const end = new Date()
      end.setHours(23, 59, 59, 999)
      return [start, end]
    }
  }
]

// 图表引用
const timeChart = ref()
const typeChart = ref()
const statusChart = ref()

// 数据
const historyList = ref<Task[]>([])

// 分页
const pagination = reactive({
  page: 1,
  pageSize: 20,
  total: 0
})

// 排序
const sortConfig = reactive({
  prop: '',
  order: ''
})

// 计算属性
const historyStats = computed(() => {
  // 使用与监控页面一致的状态分类
  const completed = historyList.value.filter(task => 
    ['托盘入库完毕', '输送机出库完成'].includes(task.Statu))
  const failed = historyList.value.filter(task => task.Statu === '任务失败')
  const pending = historyList.value.filter(task => task.Statu === '待执行')
  const total = historyList.value.length
  
  const successRate = total > 0 ? Math.round((completed.length / total) * 100) : 0
  
  return {
    totalCompleted: completed.length,
    totalPending: pending.length,
    totalFailed: failed.length,
    successRate,
    systemEfficiency: Math.max(0, successRate - 5)
  }
})

// 是否有活跃的筛选条件（移除状态筛选器）
const hasActiveFilters = computed(() => {
  return typeFilter.value || 
         searchKeyword.value || 
         podIdFilter.value || 
         locationFilter.value ||
         dateRange.value !== null
})

// 工具函数 - 状态标签颜色（与监控页面一致）
const getStatusType = (status: string) => {
  // nan_T 2026-12-14：状态值对齐宁波后端（TescorrespondsWms.Statu）
  const successStatus = ['托盘入库完毕', '输送机出库完成', '拆膜完成', '异常处理完成', '任务完成']
  const inprogressStatus = ['待执行', '任务创建中', '首段任务创建中', '派单结果待核对', '开始执行任务', '入库开始执行', '穿梭车开始执行', '通道请求深度', '到达拣选点', 'YC']
  const errorStatus = ['空取', '空取货', '入库双重', '其它异常', '任务失败']
  
  if (successStatus.includes(status)) return 'success'
  if (inprogressStatus.includes(status)) return 'warning'
  if (errorStatus.includes(status)) return 'danger'
  return 'info'
}

const formatTime = (time: string) => {
  if (!time) return ''
  return new Date(time).toLocaleString()
}

// 从localStorage加载查询条件（移除状态筛选器）
const loadQueryParams = () => {
  const savedParams = localStorage.getItem('taskHistoryQueryParams')
  if (savedParams) {
    try {
      const params = JSON.parse(savedParams)
      if (params.dateRange) {
        dateRange.value = [new Date(params.dateRange[0]), new Date(params.dateRange[1])]
      }
      typeFilter.value = params.typeFilter || ''
      searchKeyword.value = params.searchKeyword || ''
      podIdFilter.value = params.podIdFilter || ''
      locationFilter.value = params.locationFilter || ''
      pagination.page = params.page || 1
      pagination.pageSize = params.pageSize || 20
    } catch (error) {
      console.error('加载查询参数失败:', error)
    }
  }
}

// 保存查询条件到localStorage（移除状态筛选器）
const saveQueryParams = () => {
  const params = {
    dateRange: dateRange.value ? [dateRange.value[0].toISOString(), dateRange.value[1].toISOString()] : null,
    typeFilter: typeFilter.value,
    searchKeyword: searchKeyword.value,
    podIdFilter: podIdFilter.value,
    locationFilter: locationFilter.value,
    page: pagination.page,
    pageSize: pagination.pageSize
  }
  localStorage.setItem('taskHistoryQueryParams', JSON.stringify(params))
}

// 事件处理
const handleDateChange = () => {
  pagination.page = 1
  handleSearch()
}

const handleFilterChange = () => {
  clearTimeout((window as any).filterTimer)
  ;(window as any).filterTimer = setTimeout(() => {
    pagination.page = 1
    handleSearch()
  }, 300)
}

const handleSearch = () => {
  pagination.page = 1
  saveQueryParams()
  loadData()
}

const handleReset = () => {
  dateRange.value = null
  typeFilter.value = ''
  searchKeyword.value = ''
  podIdFilter.value = ''
  locationFilter.value = ''
  showAdvancedSearch.value = false
  handleAdvancedReset()
  sortConfig.prop = ''
  sortConfig.order = ''
  pagination.page = 1
  localStorage.removeItem('taskHistoryQueryParams')
  loadData()
}

const handleAdvancedSearch = () => {
  pagination.page = 1
  handleSearch()
}

const handleAdvancedReset = () => {
  Object.assign(advancedFilters, {
    creationTimeRange: null,
    completionTimeRange: null,
    minDuration: null,
    maxDuration: null,
    agvId: '',
    priority: ''
  })
}

const handleRefresh = () => {
  loadData()
}

const handleStatistics = () => {
  statisticsVisible.value = true
  nextTick(() => {
    drawStatisticsCharts()
  })
}

const handleSortChange = ({ prop, order }: any) => {
  sortConfig.prop = prop
  sortConfig.order = order
  loadData()
}

const handleSizeChange = (size: number) => {
  pagination.pageSize = size
  pagination.page = 1
  saveQueryParams()
  loadData()
}

const handleCurrentChange = (page: number) => {
  pagination.page = page
  saveQueryParams()
  loadData()
}

const handleViewDetail = (task: Task) => {
  currentTask.value = task
  // NAN_T 2026-09-24: 加载同一 WMS 任务号下的所有关联任务
  loadRelatedTasks()
  detailVisible.value = true
}

// NAN_T 2026-09-24: 加载同一 WMS 任务号下的所有关联任务（详情弹窗展示）
const loadRelatedTasks = async () => {
  if (!currentTask.value) return
  relatedLoading.value = true
  try {
    const response = await taskApi.getRelatedTasks(currentTask.value.WmsTaskID || '', currentTask.value.WcsId)
    const data = response.data || []
    relatedTasks.value = data.map((item: any) => {
      const newObj: any = {}
      for (const key in item) {
        newObj[key.charAt(0).toUpperCase() + key.slice(1)] = item[key]
      }
      return newObj
    })
  } catch (error) {
    console.error('加载关联任务失败:', error)
    ElMessage.error('加载关联任务失败')
    relatedTasks.value = []
  } finally {
    relatedLoading.value = false
  }
}

// 图表绘制（保持原有逻辑）
const drawStatisticsCharts = () => {
  drawTimeChart()
  drawTypeChart()
  drawStatusChart()
}

const drawTimeChart = () => {
  if (!timeChart.value) return
  const chart = echarts.init(timeChart.value)
  const timeData = []
  const completedData = []
  const failedData = []
  for (let i = 0; i < 7; i++) {
    const date = new Date()
    date.setDate(date.getDate() - i)
    timeData.unshift(date.toLocaleDateString())
    completedData.unshift(Math.floor(Math.random() * 50) + 20)
    failedData.unshift(Math.floor(Math.random() * 10) + 2)
  }
  const option = {
    title: { text: '近7天任务完成情况', left: 'center' },
    tooltip: { trigger: 'axis' },
    legend: { data: ['已完成', '失败'], top: 30 },
    grid: { left: '3%', right: '4%', bottom: '3%', containLabel: true },
    xAxis: { type: 'category', data: timeData },
    yAxis: { type: 'value' },
    series: [
      { name: '已完成', type: 'bar', data: completedData, itemStyle: { color: '#52c41a' } },
      { name: '失败', type: 'bar', data: failedData, itemStyle: { color: '#ff4d4f' } }
    ]
  }
  chart.setOption(option)
}

const drawTypeChart = () => {
  if (!typeChart.value) return
  const chart = echarts.init(typeChart.value)
  const typeCounts: Record<string, number> = {}
  historyList.value.forEach(task => {
    const typeName = task.WmsTaskType
    typeCounts[typeName] = (typeCounts[typeName] || 0) + 1
  })
  const typeStats = Object.entries(typeCounts).map(([name, value]) => ({ name, value }))
  const option = {
    title: { text: '任务类型分布', left: 'center' },
    tooltip: { trigger: 'item', formatter: '{a} <br/>{b}: {c} ({d}%)' },
    legend: { orient: 'vertical', left: 'left', top: 50 },
    series: [
      { name: '任务类型', type: 'pie', radius: '50%', data: typeStats }
    ]
  }
  chart.setOption(option)
}

const drawStatusChart = () => {
  if (!statusChart.value) return
  const chart = echarts.init(statusChart.value)
  const statusCounts: Record<string, number> = {}
  historyList.value.forEach(task => {
    const status = task.Statu
    statusCounts[status] = (statusCounts[status] || 0) + 1
  })
  const statusData = Object.entries(statusCounts).map(([name, value]) => ({ name, value }))
  const option = {
    title: { text: '任务状态分布', left: 'center' },
    tooltip: { trigger: 'item', formatter: '{a} <br/>{b}: {c} ({d}%)' },
    legend: { orient: 'vertical', left: 'left', top: 50 },
    series: [
      { name: '任务状态', type: 'pie', radius: '50%', data: statusData }
    ]
  }
  chart.setOption(option)
}

// 数据加载
const loadData = async () => {
  loading.value = true
  try {
    const params = {
      page: pagination.page,
      pageSize: pagination.pageSize,
      startDate: dateRange.value?.[0]?.toISOString(),
      endDate: dateRange.value?.[1]?.toISOString(),
      type: typeFilter.value,
      keyword: searchKeyword.value,
      podId: podIdFilter.value,
      location: locationFilter.value,
      sortBy: sortConfig.prop,
      sortOrder: sortConfig.order,
      creationStartTime: advancedFilters.creationTimeRange?.[0]?.toISOString(),
      creationEndTime: advancedFilters.creationTimeRange?.[1]?.toISOString(),
      completionStartTime: advancedFilters.completionTimeRange?.[0]?.toISOString(),
      completionEndTime: advancedFilters.completionTimeRange?.[1]?.toISOString(),
      minDuration: advancedFilters.minDuration,
      maxDuration: advancedFilters.maxDuration,
      agvId: advancedFilters.agvId,
      priority: advancedFilters.priority
    }
    
    // 清理空参数
    Object.keys(params).forEach(key => {
      if (params[key] === '' || params[key] === null || params[key] === undefined) {
        delete params[key]
      }
    })
    
    const response = await taskApi.getHistory(params)
    
    // 将接口返回的小驼峰字段名转为大驼峰，与模板保持一致
    const convertKeysToUpperCase = (obj: any) => {
      const newObj: any = {}
      for (const key in obj) {
        const newKey = key.charAt(0).toUpperCase() + key.slice(1)
        newObj[newKey] = obj[key]
      }
      return newObj
    }

    historyList.value = (response.data.list || []).map(convertKeysToUpperCase)
    pagination.total = response.data.total
  } catch (error) {
    console.error('加载历史数据失败:', error)
    ElMessage.error('加载数据失败')
  } finally {
    loading.value = false
  }
}

onMounted(() => {
  loadQueryParams()
  if (!dateRange.value) {
    const endDate = new Date()
    endDate.setHours(23, 59, 59, 999)
    const startDate = new Date()
    startDate.setDate(startDate.getDate() - 7)
    startDate.setHours(0, 0, 0, 0)
    dateRange.value = [startDate, endDate]
  }
  // NAN_T 2026-10-09: 加载站点映射，用于把 TES 站点转成 WMS 站点名称展示
  loadStationNames()
  // NAN_T 2026-10-14: 加载货位映射，站点映射不到时用 WMS 货位地址展示
  loadStorageNames()
  loadData()
})
</script>

<style scoped>
/* 样式保持不变，与原有一致 */
.task-history { padding: 0; }
.toolbar { display: flex; justify-content: space-between; align-items: center; margin-bottom: 20px; padding: 16px; background: #f8f9fa; border-radius: 8px; }
.toolbar-left { display: flex; align-items: center; gap: 12px; flex-wrap: wrap; }
.toolbar-right { display: flex; gap: 8px; }
.advanced-search { margin-bottom: 20px; }
.search-result-info { margin-bottom: 16px; padding: 0 8px; }
.stats-cards { margin-bottom: 20px; }
.stat-item { display: flex; align-items: center; padding: 20px; }
.stat-icon { width: 60px; height: 60px; border-radius: 50%; display: flex; align-items: center; justify-content: center; font-size: 24px; color: white; margin-right: 16px; }
.stat-icon.completed { background: #52c41a; }
.stat-icon.pending { background: #faad14; }
.stat-icon.success-rate { background: #1890ff; }
.stat-icon.efficiency { background: #722ed1; }
.stat-content { flex: 1; }
.stat-title { font-size: 14px; color: #666; margin-bottom: 8px; }
.stat-value { font-size: 24px; font-weight: bold; color: #333; }
.pagination-container {
  display: flex;
  justify-content: center;
  margin-top: 20px;
}

/* NAN_T 2026-09-24: 详情弹窗中的关联任务区域 */
.related-tasks {
  margin-top: 18px;
}

.related-title {
  margin-bottom: 8px;
  font-weight: 500;
  color: #606266;
}
@media (max-width: 1200px) { .toolbar { flex-direction: column; gap: 16px; } .toolbar-left { width: 100%; } .toolbar-right { width: 100%; justify-content: flex-end; } }
@media (max-width: 768px) { .toolbar-left { flex-direction: column; align-items: stretch; } .toolbar-left > * { width: 100% !important; } }
</style>