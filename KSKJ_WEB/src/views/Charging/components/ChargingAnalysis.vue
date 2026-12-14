<template>
    <div class="charging-analysis">
      <el-row :gutter="20">
        <!-- 电量统计 -->
        <el-col :span="12">
          <el-card>
            <template #header>
              <div class="card-header">
                <span>电量消耗统计</span>
                <el-select v-model="period" size="small" style="width: 120px;">
                  <el-option label="今日" value="today" />
                  <el-option label="本周" value="week" />
                  <el-option label="本月" value="month" />
                </el-select>
              </div>
            </template>
            <div class="chart-container">
              <v-chart :option="energyChartOption" style="height: 300px;" />
            </div>
          </el-card>
        </el-col>
  
        <!-- 充电效率 -->
        <el-col :span="12">
          <el-card>
            <template #header>
              <span>充电效率分析</span>
            </template>
            <div class="chart-container">
              <v-chart :option="efficiencyChartOption" style="height: 300px;" />
            </div>
          </el-card>
        </el-col>
      </el-row>
  
      <el-row :gutter="20" style="margin-top: 20px;">
        <!-- 设备利用率 -->
        <el-col :span="12">
          <el-card>
            <template #header>
              <span>设备利用率</span>
            </template>
            <div class="chart-container">
              <v-chart :option="utilizationChartOption" style="height: 300px;" />
            </div>
          </el-card>
        </el-col>
  
        <!-- 成本分析 -->
        <el-col :span="12">
          <el-card>
            <template #header>
              <span>成本分析</span>
            </template>
            <div class="cost-analysis">
              <div class="cost-item">
                <span class="label">今日电费:</span>
                <span class="value">¥{{ todayCost }}</span>
              </div>
              <div class="cost-item">
                <span class="label">本月电费:</span>
                <span class="value">¥{{ monthCost }}</span>
              </div>
              <div class="cost-item">
                <span class="label">平均单价:</span>
                <span class="value">¥{{ avgPrice }}/kWh</span>
              </div>
              <div class="cost-item">
                <span class="label">节能效果:</span>
                <span class="value efficiency-good">{{ energySaving }}%</span>
              </div>
            </div>
            <div class="chart-container" style="margin-top: 20px;">
              <v-chart :option="costChartOption" style="height: 200px;" />
            </div>
          </el-card>
        </el-col>
      </el-row>
    </div>
  </template>
  
  <script setup lang="ts">
  import { ref, computed } from 'vue'
  import { use } from 'echarts/core'
  import { CanvasRenderer } from 'echarts/renderers'
  import { LineChart, PieChart } from 'echarts/charts'
  import { TitleComponent, TooltipComponent, LegendComponent, GridComponent } from 'echarts/components'
  import VChart from 'vue-echarts'
  
  use([
    CanvasRenderer,
    LineChart,
    PieChart,
    TitleComponent,
    TooltipComponent,
    LegendComponent,
    GridComponent
  ])
  
  const period = ref('today')
  const todayCost = ref(1250)
  const monthCost = ref(38500)
  const avgPrice = ref(0.65)
  const energySaving = ref(15)
  
  // 电量消耗图表
  const energyChartOption = computed(() => ({
    tooltip: {
      trigger: 'axis'
    },
    legend: {
      data: ['输出电量', '消耗电量']
    },
    grid: {
      left: '3%',
      right: '4%',
      bottom: '3%',
      containLabel: true
    },
    xAxis: {
      type: 'category',
      data: ['00:00', '04:00', '08:00', '12:00', '16:00', '20:00', '24:00']
    },
    yAxis: {
      type: 'value',
      name: '电量(kWh)'
    },
    series: [
      {
        name: '输出电量',
        type: 'line',
        data: [120, 150, 180, 220, 250, 200, 180],
        smooth: true,
        lineStyle: {
          color: '#1890ff'
        }
      },
      {
        name: '消耗电量',
        type: 'line',
        data: [130, 165, 195, 240, 270, 220, 195],
        smooth: true,
        lineStyle: {
          color: '#52c41a'
        }
      }
    ]
  }))
  
  // 充电效率图表
  const efficiencyChartOption = computed(() => ({
    tooltip: {
      trigger: 'axis',
      formatter: '{b}<br/>{a}: {c}%'
    },
    grid: {
      left: '3%',
      right: '4%',
      bottom: '3%',
      containLabel: true
    },
    xAxis: {
      type: 'category',
      data: ['CS-001', 'CS-002', 'CS-003', 'CS-004', 'CS-005', 'CS-006']
    },
    yAxis: {
      type: 'value',
      name: '效率(%)',
      min: 80,
      max: 100
    },
    series: [{
      name: '充电效率',
      type: 'bar',
      data: [92, 95, 88, 96, 91, 94],
      itemStyle: {
        color: function(params: any) {
          const value = params.value
          if (value > 95) return '#52c41a'
          if (value > 90) return '#1890ff'
          if (value > 85) return '#faad14'
          return '#ff4d4f'
        }
      }
    }]
  }))
  
  // 设备利用率图表
  const utilizationChartOption = computed(() => ({
    tooltip: {
      trigger: 'item',
      formatter: '{a} <br/>{b}: {c}% ({d}%)'
    },
    legend: {
      orient: 'vertical',
      left: 'left'
    },
    series: [{
      name: '设备利用率',
      type: 'pie',
      radius: '50%',
      data: [
        { value: 65, name: '工作中' },
        { value: 20, name: '空闲' },
        { value: 10, name: '维护' },
        { value: 5, name: '故障' }
      ],
      emphasis: {
        itemStyle: {
          shadowBlur: 10,
          shadowOffsetX: 0,
          shadowColor: 'rgba(0, 0, 0, 0.5)'
        }
      }
    }]
  }))
  
  // 成本分析图表
  const costChartOption = computed(() => ({
    tooltip: {
      trigger: 'axis'
    },
    grid: {
      left: '3%',
      right: '4%',
      bottom: '3%',
      containLabel: true
    },
    xAxis: {
      type: 'category',
      data: ['1月', '2月', '3月', '4月', '5月', '6月']
    },
    yAxis: {
      type: 'value',
      name: '费用(元)'
    },
    series: [{
      name: '电费',
      type: 'bar',
      data: [35000, 38000, 42000, 39000, 41000, 38500],
      itemStyle: {
        color: '#1890ff'
      }
    }]
  }))
  </script>
  
  <style scoped>
  .charging-analysis {
    padding: 0;
  }
  
  .card-header {
    display: flex;
    justify-content: space-between;
    align-items: center;
  }
  
  .chart-container {
    height: 300px;
  }
  
  .cost-analysis {
    padding: 0;
  }
  
  .cost-item {
    display: flex;
    justify-content: space-between;
    align-items: center;
    padding: 12px 0;
    border-bottom: 1px solid #f0f0f0;
  }
  
  .cost-item:last-child {
    border-bottom: none;
  }
  
  .cost-item .label {
    color: #666;
    font-size: 14px;
  }
  
  .cost-item .value {
    font-weight: bold;
    color: #333;
    font-size: 16px;
  }
  
  .efficiency-good {
    color: #52c41a;
  }
  </style>