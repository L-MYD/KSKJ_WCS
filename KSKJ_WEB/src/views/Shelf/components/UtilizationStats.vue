<template>
  <div class="utilization-stats">
    <!-- 工具栏 -->
    <div class="toolbar">
      <div class="toolbar-left">
        <el-select
          v-model="timeRange"
          placeholder="时间范围"
          style="width: 150px;"
          @change="handleTimeRangeChange"
        >
          <el-option label="今日" value="today" />
          <el-option label="本周" value="week" />
          <el-option label="本月" value="month" />
          <el-option label="本季度" value="quarter" />
          <el-option label="本年" value="year" />
        </el-select>
        <el-select
          v-model="statsType"
          placeholder="统计类型"
          style="width: 150px;"
          @change="handleStatsTypeChange"
        >
          <el-option label="整体统计" value="overall" />
          <el-option label="区域统计" value="zone" />
          <el-option label="类型统计" value="type" />
          <el-option label="趋势分析" value="trend" />
        </el-select>
        <el-button type="primary" @click="handleRefresh">
          <el-icon><Refresh /></el-icon>
          刷新
        </el-button>
      </div>
      <div class="toolbar-right">
        <el-button @click="handleGenerateReport">
          <el-icon><Document /></el-icon>
          生成报告
        </el-button>
        <el-button @click="handleExportData">
          <el-icon><Download /></el-icon>
          导出数据
        </el-button>
      </div>
    </div>

    <!-- 整体统计 -->
    <div v-if="statsType === 'overall'">
      <!-- 关键指标卡片 -->
      <el-row :gutter="20" class="metrics-overview">
        <el-col :span="6">
          <el-card class="metric-card">
            <div class="metric-item">
              <div class="metric-icon overall">
                <el-icon><TrendCharts /></el-icon>
              </div>
              <div class="metric-content">
                <div class="metric-title">平均利用率</div>
                <div class="metric-value">{{ overallStats.avgUtilization }}%</div>
                <div class="metric-change">
                  <span :class="overallStats.utilizationChange > 0 ? 'change-up' : 'change-down'">
                    {{ overallStats.utilizationChange > 0 ? '↑' : '↓' }}
                    {{ Math.abs(overallStats.utilizationChange) }}%
                  </span>
                  <span class="change-period">较{{ getChangePeriodText() }}</span>
                </div>
              </div>
            </div>
          </el-card>
        </el-col>
        <el-col :span="6">
          <el-card class="metric-card">
            <div class="metric-item">
              <div class="metric-icon peak">
                <el-icon><Top /></el-icon>
              </div>
              <div class="metric-content">
                <div class="metric-title">峰值利用率</div>
                <div class="metric-value">{{ overallStats.peakUtilization }}%</div>
                <div class="metric-change">
                  <span class="change-time">{{ overallStats.peakTime }}</span>
                </div>
              </div>
            </div>
          </el-card>
        </el-col>
        <el-col :span="6">
          <el-card class="metric-card">
            <div class="metric-item">
              <div class="metric-icon efficiency">
                <el-icon><Odometer /></el-icon>
              </div>
              <div class="metric-content">
                <div class="metric-title">空间效率</div>
                <div class="metric-value">{{ overallStats.spaceEfficiency }}%</div>
                <div class="metric-change">
                  <span :class="overallStats.efficiencyChange > 0 ? 'change-up' : 'change-down'">
                    {{ overallStats.efficiencyChange > 0 ? '↑' : '↓' }}
                    {{ Math.abs(overallStats.efficiencyChange) }}%
                  </span>
                </div>
              </div>
            </div>
          </el-card>
        </el-col>
        <el-col :span="6">
          <el-card class="metric-card">
            <div class="metric-item">
              <div class="metric-icon turnover">
                <el-icon><Refresh /></el-icon>
              </div>
              <div class="metric-content">
                <div class="metric-title">周转率</div>
                <div class="metric-value">{{ overallStats.turnoverRate }}</div>
                <div class="metric-change">
                  <span class="change-unit">次/天</span>
                </div>
              </div>
            </div>
          </el-card>
        </el-col>
      </el-row>

      <!-- 利用率分布 -->
      <el-row :gutter="20" style="margin-top: 20px;">
        <el-col :span="12">
          <el-card>
            <template #header>
              <span>利用率分布</span>
            </template>
            <div ref="utilizationDistributionChart" style="height: 300px;"></div>
          </el-card>
        </el-col>
        <el-col :span="12">
          <el-card>
            <template #header>
              <span>利用率趋势</span>
            </template>
            <div ref="utilizationTrendChart" style="height: 300px;"></div>
          </el-card>
        </el-col>
      </el-row>

      <!-- 详细统计表格 -->
      <el-card style="margin-top: 20px;">
        <template #header>
          <span>货架利用率详情</span>
          <div style="float: right;">
            <el-input
              v-model="searchKeyword"
              placeholder="搜索货架"
              style="width: 200px;"
              clearable
            >
              <template #prefix>
                <el-icon><Search /></el-icon>
              </template>
            </el-input>
          </div>
        </template>
        <el-table :data="filteredShelfStats" style="width: 100%">
          <el-table-column prop="id" label="货架ID" width="120" />
          <el-table-column prop="name" label="货架名称" width="150" />
          <el-table-column prop="zone" label="区域" width="80" />
          <el-table-column prop="type" label="类型" width="100" />
          <el-table-column prop="avgUtilization" label="平均利用率" width="120">
            <template #default="{ row }">
              <el-progress
                :percentage="row.avgUtilization"
                :color="getUtilizationColor(row.avgUtilization)"
                :stroke-width="8"
              />
              <span style="margin-left: 8px;">{{ row.avgUtilization }}%</span>
            </template>
          </el-table-column>
          <el-table-column prop="peakUtilization" label="峰值利用率" width="120">
            <template #default="{ row }">
              {{ row.peakUtilization }}%
            </template>
          </el-table-column>
          <el-table-column prop="lowUtilization" label="最低利用率" width="120">
            <template #default="{ row }">
              {{ row.lowUtilization }}%
            </template>
          </el-table-column>
          <el-table-column prop="turnoverRate" label="周转率" width="100">
            <template #default="{ row }">
              {{ row.turnoverRate }}次/天
            </template>
          </el-table-column>
          <el-table-column prop="efficiency" label="效率评级" width="100">
            <template #default="{ row }">
              <el-tag size="small" :type="getEfficiencyType(row.efficiency)">
                {{ getEfficiencyText(row.efficiency) }}
              </el-tag>
            </template>
          </el-table-column>
          <el-table-column label="操作" width="150">
            <template #default="{ row }">
              <el-button type="text" size="small" @click="handleViewDetails(row)">详情</el-button>
              <el-button type="text" size="small" @click="handleOptimize(row)">优化</el-button>
            </template>
          </el-table-column>
        </el-table>
      </el-card>
    </div>

    <!-- 区域统计 -->
    <div v-if="statsType === 'zone'">
      <!-- 区域对比 -->
      <el-row :gutter="20" class="zone-comparison">
        <el-col :span="6" v-for="zone in zoneStats" :key="zone.name">
          <el-card class="zone-card">
            <div class="zone-header">
              <h3>{{ zone.name }}</h3>
              <el-tag size="small" :type="getZonePerformanceType(zone.performance)">
                {{ getZonePerformanceText(zone.performance) }}
              </el-tag>
            </div>
            <div class="zone-metrics">
              <div class="zone-metric">
                <span class="metric-label">平均利用率</span>
                <span class="metric-value">{{ zone.avgUtilization }}%</span>
              </div>
              <div class="zone-metric">
                <span class="metric-label">货架数量</span>
                <span class="metric-value">{{ zone.shelfCount }}个</span>
              </div>
              <div class="zone-metric">
                <span class="metric-label">总容量</span>
                <span class="metric-value">{{ zone.totalCapacity }}位</span>
              </div>
              <div class="zone-metric">
                <span class="metric-label">周转率</span>
                <span class="metric-value">{{ zone.turnoverRate }}次/天</span>
              </div>
            </div>
            <div class="zone-progress">
              <el-progress
                :percentage="zone.avgUtilization"
                :color="getUtilizationColor(zone.avgUtilization)"
                :stroke-width="12"
              />
            </div>
          </el-card>
        </el-col>
      </el-row>

      <!-- 区域对比图表 -->
      <el-card style="margin-top: 20px;">
        <template #header>
          <span>区域利用率对比</span>
        </template>
        <div ref="zoneComparisonChart" style="height: 400px;"></div>
      </el-card>

      <!-- 区域热力图 -->
      <el-card style="margin-top: 20px;">
        <template #header>
          <span>区域利用率热力图</span>
        </template>
        <div ref="zoneHeatmapChart" style="height: 400px;"></div>
      </el-card>
    </div>

    <!-- 类型统计 -->
    <div v-if="statsType === 'type'">
      <!-- 类型对比卡片 -->
      <el-row :gutter="20" class="type-comparison">
        <el-col :span="6" v-for="type in typeStats" :key="type.name">
          <el-card class="type-card">
            <div class="type-header">
              <h3>{{ type.name }}</h3>
              <div class="type-icon" :class="type.name.toLowerCase()">
                <el-icon><Box /></el-icon>
              </div>
            </div>
            <div class="type-metrics">
              <div class="type-metric">
                <span class="metric-label">平均利用率</span>
                <span class="metric-value">{{ type.avgUtilization }}%</span>
              </div>
              <div class="type-metric">
                <span class="metric-label">数量</span>
                <span class="metric-value">{{ type.count }}个</span>
              </div>
              <div class="type-metric">
                <span class="metric-label">容量占比</span>
                <span class="metric-value">{{ type.capacityRatio }}%</span>
              </div>
            </div>
            <div class="type-chart">
              <el-progress
                type="circle"
                :percentage="type.avgUtilization"
                :color="getUtilizationColor(type.avgUtilization)"
                :width="80"
              />
            </div>
          </el-card>
        </el-col>
      </el-row>

      <!-- 类型详细对比 -->
      <el-card style="margin-top: 20px;">
        <template #header>
          <span>货架类型利用率对比</span>
        </template>
        <div ref="typeComparisonChart" style="height: 400px;"></div>
      </el-card>

      <!-- 类型性能分析 -->
      <el-card style="margin-top: 20px;">
        <template #header>
          <span>类型性能分析</span>
        </template>
        <el-table :data="typeStats" style="width: 100%">
          <el-table-column prop="name" label="货架类型" width="150" />
          <el-table-column prop="count" label="数量" width="100" />
          <el-table-column prop="avgUtilization" label="平均利用率" width="120">
            <template #default="{ row }">
              <el-progress
                :percentage="row.avgUtilization"
                :color="getUtilizationColor(row.avgUtilization)"
                :stroke-width="8"
              />
              <span style="margin-left: 8px;">{{ row.avgUtilization }}%</span>
            </template>
          </el-table-column>
          <el-table-column prop="peakUtilization" label="峰值利用率" width="120" />
          <el-table-column prop="capacityRatio" label="容量占比" width="120" />
          <el-table-column prop="turnoverRate" label="周转率" width="120" />
          <el-table-column prop="efficiency" label="效率评级" width="120">
            <template #default="{ row }">
              <el-tag size="small" :type="getEfficiencyType(row.efficiency)">
                {{ getEfficiencyText(row.efficiency) }}
              </el-tag>
            </template>
          </el-table-column>
          <el-table-column label="操作" width="150">
            <template #default="{ row }">
              <el-button type="text" size="small" @click="handleTypeAnalysis(row)">分析</el-button>
              <el-button type="text" size="small" @click="handleTypeOptimize(row)">优化</el-button>
            </template>
          </el-table-column>
        </el-table>
      </el-card>
    </div>

    <!-- 趋势分析 -->
    <div v-if="statsType === 'trend'">
      <!-- 趋势预测 -->
      <el-card>
        <template #header>
          <span>利用率趋势预测</span>
          <div style="float: right;">
            <el-button-group>
              <el-button :type="trendPeriod === 'hour' ? 'primary' : ''" @click="setTrendPeriod('hour')">
                小时
              </el-button>
              <el-button :type="trendPeriod === 'day' ? 'primary' : ''" @click="setTrendPeriod('day')">
                日
              </el-button>
              <el-button :type="trendPeriod === 'week' ? 'primary' : ''" @click="setTrendPeriod('week')">
                周
              </el-button>
              <el-button :type="trendPeriod === 'month' ? 'primary' : ''" @click="setTrendPeriod('month')">
                月
              </el-button>
            </el-button-group>
          </div>
        </template>
        <div ref="trendForecastChart" style="height: 400px;"></div>
      </el-card>

      <!-- 趋势分析指标 -->
      <el-row :gutter="20" style="margin-top: 20px;">
        <el-col :span="8">
          <el-card>
            <template #header>
              <span>趋势指标</span>
            </template>
            <div class="trend-metrics">
              <div class="trend-metric">
                <span class="metric-label">增长趋势</span>
                <span class="metric-value" :class="trendAnalysis.growthTrend > 0 ? 'trend-up' : 'trend-down'">
                  {{ trendAnalysis.growthTrend > 0 ? '↗' : '↘' }}
                  {{ Math.abs(trendAnalysis.growthTrend) }}%
                </span>
              </div>
              <div class="trend-metric">
                <span class="metric-label">波动性</span>
                <span class="metric-value">{{ trendAnalysis.volatility }}%</span>
              </div>
              <div class="trend-metric">
                <span class="metric-label">季节性因子</span>
                <span class="metric-value">{{ trendAnalysis.seasonality }}</span>
              </div>
              <div class="trend-metric">
                <span class="metric-label">预测准确度</span>
                <span class="metric-value">{{ trendAnalysis.accuracy }}%</span>
              </div>
            </div>
          </el-card>
        </el-col>
        <el-col :span="8">
          <el-card>
            <template #header>
              <span>峰谷分析</span>
            </template>
            <div class="peak-valley-analysis">
              <div class="analysis-item">
                <span class="analysis-label">高峰时段</span>
                <span class="analysis-value">{{ peakValleyAnalysis.peakHours }}</span>
              </div>
              <div class="analysis-item">
                <span class="analysis-label">低谷时段</span>
                <span class="analysis-value">{{ peakValleyAnalysis.valleyHours }}</span>
              </div>
              <div class="analysis-item">
                <span class="analysis-label">峰谷差</span>
                <span class="analysis-value">{{ peakValleyAnalysis.difference }}%</span>
              </div>
              <div class="analysis-item">
                <span class="analysis-label">平衡度</span>
                <span class="analysis-value">{{ peakValleyAnalysis.balance }}%</span>
              </div>
            </div>
          </el-card>
        </el-col>
        <el-col :span="8">
          <el-card>
            <template #header>
              <span>优化建议</span>
            </template>
            <div class="optimization-suggestions">
              <div
                v-for="suggestion in optimizationSuggestions"
                :key="suggestion.id"
                class="suggestion-item"
              >
                <div class="suggestion-title">{{ suggestion.title }}</div>
                <div class="suggestion-description">{{ suggestion.description }}</div>
                <div class="suggestion-impact">
                  预期提升: {{ suggestion.expectedImprovement }}%
                </div>
              </div>
            </div>
          </el-card>
        </el-col>
      </el-row>

      <!-- 相关性分析 -->
      <el-card style="margin-top: 20px;">
        <template #header>
          <span>利用率相关性分析</span>
        </template>
        <div ref="correlationChart" style="height: 400px;"></div>
      </el-card>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted, reactive, computed, nextTick } from 'vue'
import { ElMessage } from 'element-plus'
import { use, init } from 'echarts/core'
import { CanvasRenderer } from 'echarts/renderers'
import { PieChart, LineChart, BarChart, HeatmapChart, ScatterChart } from 'echarts/charts'
import { TitleComponent, TooltipComponent, LegendComponent, GridComponent, VisualMapComponent } from 'echarts/components'
import { shelfApi } from '@/api'

// 注册ECharts组件
use([
  CanvasRenderer,
  PieChart,
  LineChart,
  BarChart,
  HeatmapChart,
  ScatterChart,
  TitleComponent,
  TooltipComponent,
  LegendComponent,
  GridComponent,
  VisualMapComponent
])

// 响应式数据
const timeRange = ref('week')
const statsType = ref('overall')
const trendPeriod = ref('day')
const searchKeyword = ref('')

// 图表引用
const utilizationDistributionChart = ref()
const utilizationTrendChart = ref()
const zoneComparisonChart = ref()
const zoneHeatmapChart = ref()
const typeComparisonChart = ref()
const trendForecastChart = ref()
const correlationChart = ref()

// 数据
const shelfStats = ref<any[]>([])
const zoneStats = ref<any[]>([])
const typeStats = ref<any[]>([])
const optimizationSuggestions = ref<any[]>([])

// 统计数据
const overallStats = reactive({
  avgUtilization: 0,
  peakUtilization: 0,
  spaceEfficiency: 0,
  turnoverRate: 0,
  utilizationChange: 0,
  efficiencyChange: 0,
  peakTime: ''
})

const trendAnalysis = reactive({
  growthTrend: 0,
  volatility: 0,
  seasonality: 0,
  accuracy: 0
})

const peakValleyAnalysis = reactive({
  peakHours: '',
  valleyHours: '',
  difference: 0,
  balance: 0
})

// 计算属性
const filteredShelfStats = computed(() => {
  if (!searchKeyword.value) {
    return shelfStats.value
  }
  return shelfStats.value.filter(shelf => 
    shelf.id.toLowerCase().includes(searchKeyword.value.toLowerCase()) ||
    shelf.name.toLowerCase().includes(searchKeyword.value.toLowerCase())
  )
})

// 工具函数
const getUtilizationColor = (utilization: number) => {
  if (utilization < 50) return '#67c23a'
  if (utilization < 80) return '#e6a23c'
  return '#f56c6c'
}

const getEfficiencyType = (efficiency: string) => {
  const map: Record<string, string> = {
    excellent: 'success',
    good: 'primary',
    average: 'warning',
    poor: 'danger'
  }
  return map[efficiency] || 'info'
}

const getEfficiencyText = (efficiency: string) => {
  const map: Record<string, string> = {
    excellent: '优秀',
    good: '良好',
    average: '一般',
    poor: '较差'
  }
  return map[efficiency] || efficiency
}

const getZonePerformanceType = (performance: string) => {
  const map: Record<string, string> = {
    high: 'success',
    medium: 'warning',
    low: 'danger'
  }
  return map[performance] || 'info'
}

const getZonePerformanceText = (performance: string) => {
  const map: Record<string, string> = {
    high: '高效',
    medium: '中等',
    low: '低效'
  }
  return map[performance] || performance
}

const getChangePeriodText = () => {
  const map: Record<string, string> = {
    today: '昨日',
    week: '上周',
    month: '上月',
    quarter: '上季度',
    year: '去年'
  }
  return map[timeRange.value] || '上期'
}

// 事件处理
const handleTimeRangeChange = () => {
  loadData()
  nextTick(() => {
    drawCharts()
  })
}

const handleStatsTypeChange = () => {
  loadData()
  nextTick(() => {
    drawCharts()
  })
}

const handleRefresh = () => {
  loadData()
  ElMessage.success('数据已刷新')
}

const handleGenerateReport = () => {
  ElMessage.info('生成报告功能开发中')
}

const handleExportData = () => {
  ElMessage.info('导出数据功能开发中')
}

const handleViewDetails = (shelf: any) => {
  ElMessage.info('查看详情功能开发中')
}

const handleOptimize = (shelf: any) => {
  ElMessage.info('优化功能开发中')
}

const handleTypeAnalysis = (type: any) => {
  ElMessage.info('类型分析功能开发中')
}

const handleTypeOptimize = (type: any) => {
  ElMessage.info('类型优化功能开发中')
}

const setTrendPeriod = (period: string) => {
  trendPeriod.value = period
  nextTick(() => {
    drawTrendForecastChart()
  })
}

// 图表绘制
const drawCharts = () => {
  if (statsType.value === 'overall') {
    drawUtilizationDistributionChart()
    drawUtilizationTrendChart()
  } else if (statsType.value === 'zone') {
    drawZoneComparisonChart()
    drawZoneHeatmapChart()
  } else if (statsType.value === 'type') {
    drawTypeComparisonChart()
  } else if (statsType.value === 'trend') {
    drawTrendForecastChart()
    drawCorrelationChart()
  }
}

const drawUtilizationDistributionChart = () => {
  if (!utilizationDistributionChart.value) return
  
  const chart = init(utilizationDistributionChart.value)
  
  const option = {
    title: {
      text: '利用率分布',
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
        name: '利用率分布',
        type: 'pie',
        radius: '50%',
        data: [
          { value: 15, name: '0-20%' },
          { value: 25, name: '21-40%' },
          { value: 35, name: '41-60%' },
          { value: 45, name: '61-80%' },
          { value: 30, name: '81-100%' }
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
  
  const hours = []
  const utilizationData = []
  
  for (let i = 23; i >= 0; i--) {
    const hour = new Date(Date.now() - i * 60 * 60 * 1000).getHours()
    hours.push(`${hour}:00`)
    utilizationData.push(Math.floor(Math.random() * 30) + 60)
  }
  
  const option = {
    title: {
      text: '利用率趋势',
      left: 'center'
    },
    tooltip: {
      trigger: 'axis'
    },
    xAxis: {
      type: 'category',
      data: hours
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

const drawZoneComparisonChart = () => {
  if (!zoneComparisonChart.value) return
  
  const chart = init(zoneComparisonChart.value)
  
  const zones = zoneStats.value.map(z => z.name)
  const avgData = zoneStats.value.map(z => z.avgUtilization)
  const peakData = zoneStats.value.map(z => z.peakUtilization || z.avgUtilization + 10)
  
  const option = {
    title: {
      text: '区域利用率对比',
      left: 'center'
    },
    tooltip: {
      trigger: 'axis'
    },
    legend: {
      data: ['平均利用率', '峰值利用率']
    },
    xAxis: {
      type: 'category',
      data: zones
    },
    yAxis: {
      type: 'value',
      min: 0,
      max: 100
    },
    series: [
      {
        name: '平均利用率',
        type: 'bar',
        data: avgData,
        itemStyle: { color: '#409eff' }
      },
      {
        name: '峰值利用率',
        type: 'bar',
        data: peakData,
        itemStyle: { color: '#67c23a' }
      }
    ]
  }
  
  chart.setOption(option)
}

const drawZoneHeatmapChart = () => {
  if (!zoneHeatmapChart.value) return
  
  const chart = init(zoneHeatmapChart.value)
  
  const hours = []
  for (let i = 0; i < 24; i++) {
    hours.push(i + ':00')
  }
  
  const zones = ['A区', 'B区', 'C区', 'D区']
  const data = []
  
  for (let i = 0; i < zones.length; i++) {
    for (let j = 0; j < hours.length; j++) {
      data.push([j, i, Math.floor(Math.random() * 50) + 50])
    }
  }
  
  const option = {
    title: {
      text: '区域利用率热力图',
      left: 'center'
    },
    tooltip: {
      position: 'top'
    },
    grid: {
      height: '50%',
      top: '10%'
    },
    xAxis: {
      type: 'category',
      data: hours,
      splitArea: {
        show: true
      }
    },
    yAxis: {
      type: 'category',
      data: zones,
      splitArea: {
        show: true
      }
    },
    visualMap: {
      min: 0,
      max: 100,
      calculable: true,
      orient: 'horizontal',
      left: 'center',
      bottom: '15%'
    },
    series: [
      {
        name: '利用率',
        type: 'heatmap',
        data: data,
        label: {
          show: true
        },
        emphasis: {
          itemStyle: {
            shadowBlur: 10,
            shadowColor: 'rgba(0, 0, 0, 0.5)'
          }
        }
      }
    ]
  }
  
  chart.setOption(option)
}

const drawTypeComparisonChart = () => {
  if (!typeComparisonChart.value) return
  
  const chart = init(typeComparisonChart.value)
  
  const types = typeStats.value.map(t => t.name)
  const utilizationData = typeStats.value.map(t => t.avgUtilization)
  const countData = typeStats.value.map(t => t.count)
  
  const option = {
    title: {
      text: '货架类型利用率对比',
      left: 'center'
    },
    tooltip: {
      trigger: 'axis'
    },
    legend: {
      data: ['平均利用率', '数量']
    },
    xAxis: {
      type: 'category',
      data: types
    },
    yAxis: [
      {
        type: 'value',
        name: '利用率(%)',
        min: 0,
        max: 100
      },
      {
        type: 'value',
        name: '数量(个)'
      }
    ],
    series: [
      {
        name: '平均利用率',
        type: 'bar',
        yAxisIndex: 0,
        data: utilizationData,
        itemStyle: { color: '#409eff' }
      },
      {
        name: '数量',
        type: 'line',
        yAxisIndex: 1,
        data: countData,
        lineStyle: { color: '#67c23a' }
      }
    ]
  }
  
  chart.setOption(option)
}

const drawTrendForecastChart = () => {
  if (!trendForecastChart.value) return
  
  const chart = init(trendForecastChart.value)
  
  const periods = []
  const historicalData = []
  const forecastData = []
  
  const periodCount = trendPeriod.value === 'hour' ? 48 : 
                     trendPeriod.value === 'day' ? 30 : 
                     trendPeriod.value === 'week' ? 12 : 24
  
  for (let i = 0; i < periodCount; i++) {
    if (trendPeriod.value === 'hour') {
      periods.push(`${i}:00`)
    } else if (trendPeriod.value === 'day') {
      periods.push(`${i + 1}日`)
    } else if (trendPeriod.value === 'week') {
      periods.push(`第${i + 1}周`)
    } else {
      periods.push(`${i + 1}月`)
    }
    
    if (i < periodCount * 0.7) {
      historicalData.push(Math.floor(Math.random() * 20) + 70)
      forecastData.push(null)
    } else {
      historicalData.push(null)
      forecastData.push(Math.floor(Math.random() * 15) + 75)
    }
  }
  
  const option = {
    title: {
      text: '利用率趋势预测',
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
      data: periods
    },
    yAxis: {
      type: 'value',
      min: 0,
      max: 100
    },
    series: [
      {
        name: '历史数据',
        type: 'line',
        data: historicalData,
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

const drawCorrelationChart = () => {
  if (!correlationChart.value) return
  
  const chart = init(correlationChart.value)
  
  const data = []
  for (let i = 0; i < 100; i++) {
    const utilization = Math.random() * 100
    const turnover = utilization * 0.8 + Math.random() * 20
    data.push([utilization, turnover])
  }
  
  const option = {
    title: {
      text: '利用率与周转率相关性',
      left: 'center'
    },
    tooltip: {
      trigger: 'item',
      formatter: '利用率: {c[0]}%<br/>周转率: {c[1]}'
    },
    xAxis: {
      type: 'value',
      name: '利用率(%)',
      min: 0,
      max: 100
    },
    yAxis: {
      type: 'value',
      name: '周转率'
    },
    series: [
      {
        name: '相关性',
        type: 'scatter',
        data: data,
        symbolSize: 8,
        itemStyle: {
          color: '#409eff',
          opacity: 0.7
        }
      }
    ]
  }
  
  chart.setOption(option)
}

// 数据加载
const loadData = async () => {
  try {
    const response = await shelfApi.getList()
    
    // 模拟货架统计数据
    shelfStats.value = response.data.list.map(shelf => ({
      ...shelf,
      zone: ['A区', 'B区', 'C区', 'D区'][Math.floor(Math.random() * 4)],
      avgUtilization: Math.floor(Math.random() * 80) + 20,
      peakUtilization: Math.floor(Math.random() * 20) + 80,
      lowUtilization: Math.floor(Math.random() * 30) + 10,
      turnoverRate: (Math.random() * 5 + 1).toFixed(1),
      efficiency: ['excellent', 'good', 'average', 'poor'][Math.floor(Math.random() * 4)]
    }))
    
    // 更新整体统计
    overallStats.avgUtilization = Math.round(
      shelfStats.value.reduce((sum, s) => sum + s.avgUtilization, 0) / shelfStats.value.length
    )
    overallStats.peakUtilization = Math.max(...shelfStats.value.map(s => s.peakUtilization))
    overallStats.spaceEfficiency = Math.floor(Math.random() * 15) + 80
    // nan_T 2026-09-24: toFixed 返回 string，转 Number 对齐字段类型
    overallStats.turnoverRate = Number((Math.random() * 2 + 2).toFixed(1))
    overallStats.utilizationChange = Math.floor(Math.random() * 10) - 5
    overallStats.efficiencyChange = Math.floor(Math.random() * 6) - 3
    overallStats.peakTime = '14:30'
    
    // 模拟区域统计
    zoneStats.value = [
      {
        name: 'A区',
        avgUtilization: Math.floor(Math.random() * 20) + 70,
        shelfCount: Math.floor(Math.random() * 20) + 30,
        totalCapacity: Math.floor(Math.random() * 500) + 1000,
        turnoverRate: (Math.random() * 2 + 2).toFixed(1),
        performance: ['high', 'medium', 'low'][Math.floor(Math.random() * 3)]
      },
      {
        name: 'B区',
        avgUtilization: Math.floor(Math.random() * 20) + 60,
        shelfCount: Math.floor(Math.random() * 15) + 25,
        totalCapacity: Math.floor(Math.random() * 400) + 800,
        turnoverRate: (Math.random() * 2 + 1.5).toFixed(1),
        performance: ['high', 'medium', 'low'][Math.floor(Math.random() * 3)]
      },
      {
        name: 'C区',
        avgUtilization: Math.floor(Math.random() * 20) + 65,
        shelfCount: Math.floor(Math.random() * 18) + 20,
        totalCapacity: Math.floor(Math.random() * 300) + 600,
        turnoverRate: (Math.random() * 1.5 + 1.8).toFixed(1),
        performance: ['high', 'medium', 'low'][Math.floor(Math.random() * 3)]
      },
      {
        name: 'D区',
        avgUtilization: Math.floor(Math.random() * 20) + 55,
        shelfCount: Math.floor(Math.random() * 12) + 15,
        totalCapacity: Math.floor(Math.random() * 250) + 400,
        turnoverRate: (Math.random() * 1.2 + 1.5).toFixed(1),
        performance: ['high', 'medium', 'low'][Math.floor(Math.random() * 3)]
      }
    ]
    
    // 模拟类型统计
    typeStats.value = [
      {
        name: '标准货架',
        count: Math.floor(Math.random() * 30) + 50,
        avgUtilization: Math.floor(Math.random() * 20) + 70,
        peakUtilization: Math.floor(Math.random() * 15) + 85,
        capacityRatio: Math.floor(Math.random() * 10) + 60,
        turnoverRate: (Math.random() * 2 + 2).toFixed(1),
        efficiency: ['excellent', 'good', 'average'][Math.floor(Math.random() * 3)]
      },
      {
        name: '冷藏货架',
        count: Math.floor(Math.random() * 15) + 20,
        avgUtilization: Math.floor(Math.random() * 15) + 75,
        peakUtilization: Math.floor(Math.random() * 10) + 90,
        capacityRatio: Math.floor(Math.random() * 8) + 20,
        turnoverRate: (Math.random() * 1.5 + 2.5).toFixed(1),
        efficiency: ['excellent', 'good'][Math.floor(Math.random() * 2)]
      },
      {
        name: '危险品货架',
        count: Math.floor(Math.random() * 8) + 10,
        avgUtilization: Math.floor(Math.random() * 20) + 60,
        peakUtilization: Math.floor(Math.random() * 15) + 80,
        capacityRatio: Math.floor(Math.random() * 5) + 10,
        turnoverRate: (Math.random() * 1 + 1.5).toFixed(1),
        efficiency: ['good', 'average'][Math.floor(Math.random() * 2)]
      },
      {
        name: '特殊货架',
        count: Math.floor(Math.random() * 5) + 5,
        avgUtilization: Math.floor(Math.random() * 25) + 50,
        peakUtilization: Math.floor(Math.random() * 20) + 75,
        capacityRatio: Math.floor(Math.random() * 3) + 5,
        turnoverRate: (Math.random() * 0.8 + 1.2).toFixed(1),
        efficiency: ['average', 'poor'][Math.floor(Math.random() * 2)]
      }
    ]
    
    // 模拟趋势分析数据
    trendAnalysis.growthTrend = Math.floor(Math.random() * 10) - 5
    trendAnalysis.volatility = Math.floor(Math.random() * 15) + 5
    // nan_T 2026-09-24: toFixed 返回 string，转 Number 对齐字段类型
    trendAnalysis.seasonality = Number((Math.random() * 0.5 + 0.8).toFixed(1))
    trendAnalysis.accuracy = Math.floor(Math.random() * 10) + 85
    
    // 模拟峰谷分析
    peakValleyAnalysis.peakHours = '10:00-12:00, 14:00-16:00'
    peakValleyAnalysis.valleyHours = '02:00-06:00, 22:00-24:00'
    peakValleyAnalysis.difference = Math.floor(Math.random() * 20) + 30
    peakValleyAnalysis.balance = Math.floor(Math.random() * 15) + 70
    
    // 模拟优化建议
    optimizationSuggestions.value = [
      {
        id: 'OPT001',
        title: '负载均衡优化',
        description: '调整高利用率货架的负载分配',
        expectedImprovement: Math.floor(Math.random() * 8) + 5
      },
      {
        id: 'OPT002',
        title: '时段调度优化',
        description: '优化高峰时段的货架使用策略',
        expectedImprovement: Math.floor(Math.random() * 6) + 3
      },
      {
        id: 'OPT003',
        title: '空间布局优化',
        description: '重新规划货架布局提高效率',
        expectedImprovement: Math.floor(Math.random() * 10) + 8
      }
    ]
    
    nextTick(() => {
      drawCharts()
    })
  } catch (error) {
    console.error('加载利用率统计数据失败:', error)
    ElMessage.error('加载数据失败')
  }
}

onMounted(() => {
  loadData()
})
</script>

<style scoped>
.utilization-stats {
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

.metrics-overview {
  margin-bottom: 20px;
}

.metric-card {
  height: 120px;
}

.metric-item {
  display: flex;
  align-items: center;
  height: 100%;
  padding: 20px;
}

.metric-icon {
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

.metric-icon.overall {
  background: #1890ff;
}

.metric-icon.peak {
  background: #f56c6c;
}

.metric-icon.efficiency {
  background: #52c41a;
}

.metric-icon.turnover {
  background: #722ed1;
}

.metric-content {
  flex: 1;
}

.metric-title {
  font-size: 14px;
  color: #666;
  margin-bottom: 8px;
}

.metric-value {
  font-size: 28px;
  font-weight: bold;
  color: #333;
  margin-bottom: 4px;
}

.metric-change {
  font-size: 12px;
  display: flex;
  align-items: center;
  gap: 4px;
}

.change-up {
  color: #52c41a;
}

.change-down {
  color: #f56c6c;
}

.change-period {
  color: #999;
}

.change-time {
  color: #666;
}

.change-unit {
  color: #999;
}

.zone-comparison {
  margin-bottom: 20px;
}

.zone-card {
  height: 200px;
}

.zone-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 16px;
}

.zone-header h3 {
  margin: 0;
  color: #333;
}

.zone-metrics {
  margin-bottom: 16px;
}

.zone-metric {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 4px 0;
  font-size: 14px;
}

.zone-progress {
  margin-top: 12px;
}

.type-comparison {
  margin-bottom: 20px;
}

.type-card {
  height: 220px;
}

.type-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 16px;
}

.type-header h3 {
  margin: 0;
  color: #333;
}

.type-icon {
  width: 40px;
  height: 40px;
  border-radius: 50%;
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 20px;
  color: white;
}

.type-icon.标准货架 {
  background: #409eff;
}

.type-icon.冷藏货架 {
  background: #67c23a;
}

.type-icon.危险品货架 {
  background: #f56c6c;
}

.type-icon.特殊货架 {
  background: #e6a23c;
}

.type-metrics {
  margin-bottom: 16px;
}

.type-metric {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 4px 0;
  font-size: 14px;
}

.type-chart {
  display: flex;
  justify-content: center;
  margin-top: 12px;
}

.trend-metrics {
  padding: 16px 0;
}

.trend-metric {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 8px 0;
  border-bottom: 1px solid #f0f0f0;
}

.trend-metric:last-child {
  border-bottom: none;
}

.metric-label {
  color: #666;
  font-size: 14px;
}

.metric-value {
  font-weight: 500;
  color: #333;
}

.trend-up {
  color: #52c41a;
}

.trend-down {
  color: #f56c6c;
}

.peak-valley-analysis {
  padding: 16px 0;
}

.analysis-item {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 8px 0;
  border-bottom: 1px solid #f0f0f0;
}

.analysis-item:last-child {
  border-bottom: none;
}

.analysis-label {
  color: #666;
  font-size: 14px;
}

.analysis-value {
  font-weight: 500;
  color: #333;
}

.optimization-suggestions {
  padding: 16px 0;
  max-height: 200px;
  overflow-y: auto;
}

.suggestion-item {
  padding: 12px;
  margin-bottom: 8px;
  border: 1px solid #e8e8e8;
  border-radius: 6px;
  background: #fafafa;
}

.suggestion-title {
  font-weight: 500;
  color: #333;
  margin-bottom: 4px;
}

.suggestion-description {
  color: #666;
  font-size: 12px;
  margin-bottom: 4px;
}

.suggestion-impact {
  color: #52c41a;
  font-size: 12px;
  font-weight: 500;
}
</style> 