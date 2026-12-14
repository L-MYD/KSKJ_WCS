<template>
  <div class="dashboard">
    <h1>系统概览</h1>

    <!-- NAN_T 2026-10-24: 统计卡片 - 任务管理 + 未完成入库 + 未完成出库 -->
    <el-row :gutter="20" class="stats-row">
      <el-col :span="8">
        <el-card class="stats-card task-card">
          <div class="stats-content">
            <div class="stats-icon">
              <el-icon size="40"><List /></el-icon>
            </div>
            <div class="stats-info">
              <div class="stats-title">任务管理</div>
              <div class="stats-number">{{ stats.tasks.total }}</div>
              <div class="stats-detail">
                执行中: {{ stats.tasks.executing }} | 待处理: {{ stats.tasks.pending }} | 已完成: {{ stats.tasks.completed }}
              </div>            </div>
          </div>
        </el-card>
      </el-col>
      <el-col :span="8">
        <el-card class="stats-card inbound-card">
          <el-statistic
            title="未完成入库任务"
            :value="stats.tasks.inboundUnfinished"
            :value-style="{ color: stats.tasks.inboundUnfinished > 0 ? '#1890ff' : '#999' }"
          >
            <template #prefix>
              <el-icon><Box /></el-icon>
            </template>
          </el-statistic>
        </el-card>
      </el-col>
      <el-col :span="8">
        <el-card class="stats-card outbound-card">
          <el-statistic
            title="未完成出库任务"
            :value="stats.tasks.outboundUnfinished"
            :value-style="{ color: stats.tasks.outboundUnfinished > 0 ? '#fa8c16' : '#999' }"
          >
            <template #prefix>
              <el-icon><Van /></el-icon>
            </template>
          </el-statistic>
        </el-card>
      </el-col>
    </el-row>

    <!-- 最新任务列表 -->
    <el-row :gutter="20" class="info-row">
      <el-col :span="24">
        <el-card>
          <template #header>
            <div class="card-header">
              <span>最新任务</span>
              <el-button type="text" @click="$router.push('/task/monitoring')">查看更多</el-button>
            </div>
          </template>
          <el-table :data="recentTasks" size="small" max-height="400">
            <el-table-column prop="WmsTaskID" label="Wms任务ID" width="150" />
            <el-table-column prop="WmsTaskType" label="类型" width="120">
              <template #default="{ row }">
                <el-tag size="small">{{ row.WmsTaskType }}</el-tag>
              </template>
            </el-table-column>
            <el-table-column prop="Statu" label="状态" width="100">
              <template #default="{ row }">
                <el-tag :type="getStatusType(row.Statu)" size="small">
                  {{ row.Statu }}
                </el-tag>
              </template>
            </el-table-column>
            <el-table-column prop="CreationTime" label="创建时间" width="160">
              <template #default="{ row }">
                {{ formatTime(row.CreationTime) }}
              </template>
            </el-table-column>
          </el-table>
        </el-card>
      </el-col>
    </el-row>

    <!-- WMS-TES 货位映射表 -->
    <el-row :gutter="20" class="info-row">
      <el-col :span="24">
        <el-card>
          <template #header>
            <div class="card-header">
              <span>WMS-TES 货位映射表</span>
              <div style="display: flex; gap: 8px;">
                <el-input
                  v-model="searchKeyword"
                  placeholder="按点位/巷道号/WMS货位/库区搜索"
                  clearable
                  style="width: 300px;"
                  @clear="handleSearch"
                  @keyup.enter="handleSearch"
                >
                  <template #append>
                    <el-button @click="handleSearch" :icon="Search">搜索</el-button>
                  </template>
                </el-input>
                <el-button @click="refreshStoragelocations" :icon="RefreshRight">刷新</el-button>
              </div>
            </div>
          </template>
          <el-table
            :data="storagelocationList"
            size="small"
            max-height="400"
            v-loading="storagelocationLoading"
          >
            <!-- nan_T 2026-12-14：字段对齐宁波后端 jx_storagelocation 表 -->
            <el-table-column prop="location" label="TES点位" min-width="150" />
            <el-table-column prop="originalcode" label="TES巷道号" min-width="150" />
            <el-table-column prop="wmsreference" label="WMS货位地址" min-width="180" />
            <el-table-column prop="podID" label="容器号" min-width="150" />
          </el-table>
          <el-pagination
            v-if="storagelocationTotal > 0"
            @size-change="handleSizeChange"
            @current-change="handleCurrentChange"
            :current-page="storagelocationPageIndex"
            :page-sizes="[10, 20, 50]"
            :page-size="storagelocationPageSize"
            layout="total, sizes, prev, pager, next, jumper"
            :total="storagelocationTotal"
            style="margin-top: 20px; justify-content: flex-end;"
          />
        </el-card>
      </el-col>
    </el-row>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { List, Search, RefreshRight, Box, Van } from '@element-plus/icons-vue'
import { taskApi, dashboardApi, storagelocationApi } from '@/api'
import type { Task, TaskStats, Storagelocation } from '@/types'
import { ElMessage } from 'element-plus'

// ==================== 响应式数据 ====================
const stats = ref<{ tasks: TaskStats }>({
  tasks: {
    total: 0,
    pending: 0,
    executing: 0,
    completed: 0,
    failed: 0,
    inboundUnfinished: 0,
    outboundUnfinished: 0
  }
})

const recentTasks = ref<Task[]>([])

const storagelocationList = ref<Storagelocation[]>([])
const storagelocationLoading = ref(false)
const searchKeyword = ref('')
const storagelocationPageIndex = ref(1)
const storagelocationPageSize = ref(10)
const storagelocationTotal = ref(0)

// ==================== 工具函数 ====================
const getStatusType = (status: string) => {
  // nan_T 2026-12-14：状态值对齐宁波后端（TescorrespondsWms.Statu）
  const successStatus = ['托盘入库完毕', '输送机出库完成', '拆膜完成', '异常处理完成']
  const warningStatus = ['待执行', '任务创建中', '首段任务创建中', '派单结果待核对', '入库开始执行', '穿梭车开始执行', '通道请求深度', '到达拣选点']
  const errorStatus = ['空取货', '入库双重', '其它异常', '任务失败']

  if (successStatus.includes(status)) return 'success'
  if (warningStatus.includes(status)) return 'warning'
  if (errorStatus.includes(status)) return 'danger'
  return 'info'
}

const formatTime = (time: string) => {
  if (!time) return ''
  return time.replace('T', ' ').substring(0, 19)
}

// NAN（豆包）修改时间：2026-08-27 17:39:47；
// 后端 JSON 使用小驼峰字段，Dashboard 模板使用首字母大写字段，这里与任务监控/历史页保持同一转换口径。
const convertKeysToUpperCase = (obj: any): Task => {
  const newObj: any = {}
  for (const key in obj) {
    const newKey = key.charAt(0).toUpperCase() + key.slice(1)
    newObj[newKey] = obj[key]
  }
  return newObj
}

// ==================== 数据加载函数 ====================
const loadStats = async () => {
  try {
    const res = await dashboardApi.getTaskStats()
    stats.value.tasks = res.data
  } catch (error) {
    console.error('获取任务统计失败', error)
    ElMessage.error('获取任务统计失败')
  }
}

const loadRecentTasks = async () => {
  try {
    const res = await taskApi.getListALL({
      pageSize: 5,
      sortBy: 'CreationTime',
      sortOrder: 'descending'
    })
    recentTasks.value = (res.data.list || []).map(convertKeysToUpperCase).slice(0, 5)
  } catch (error) {
    console.error('获取最新任务失败', error)
  }
}

// ★ 加载货位映射表数据（字段名与后端 JSON 完全一致，无需转换）
const loadStoragelocations = async () => {
  storagelocationLoading.value = true
  try {
    const res = await storagelocationApi.getList({
      keyword: searchKeyword.value,
      pageIndex: storagelocationPageIndex.value,
      pageSize: storagelocationPageSize.value
    })
    // ★ 根据实际返回结构：data.list, data.total
    storagelocationList.value = res.data.list || []
    storagelocationTotal.value = res.data.total || 0
  } catch (error) {
    console.error('获取货位映射表失败', error)
    ElMessage.error('获取货位映射表失败')
  } finally {
    storagelocationLoading.value = false
  }
}

// ==================== 事件处理 ====================
const handleSearch = () => {
  storagelocationPageIndex.value = 1
  loadStoragelocations()
}

const refreshStoragelocations = () => {
  searchKeyword.value = ''
  storagelocationPageIndex.value = 1
  loadStoragelocations()
}

const handleSizeChange = (val: number) => {
  storagelocationPageSize.value = val
  storagelocationPageIndex.value = 1
  loadStoragelocations()
}

const handleCurrentChange = (val: number) => {
  storagelocationPageIndex.value = val
  loadStoragelocations()
}

// ==================== 生命周期 ====================
onMounted(() => {
  loadStats()
  loadRecentTasks()
  loadStoragelocations()
  
  setInterval(() => {
    loadStats()
    loadRecentTasks()
  }, 30000)
})
</script>

<style scoped>
.dashboard {
  padding: 0;
}

.dashboard h1 {
  margin: 0 0 20px 0;
  color: #333;
  font-size: 24px;
  font-weight: 500;
}

.stats-row {
  margin-bottom: 20px;
}

.stats-card {
  height: 120px;
}

.stats-content {
  display: flex;
  align-items: center;
  height: 100%;
}

.stats-icon {
  margin-right: 16px;
  color: #1890ff;
}

.stats-info {
  flex: 1;
}

.stats-title {
  font-size: 14px;
  color: #666;
  margin-bottom: 8px;
}

.stats-number {
  font-size: 28px;
  font-weight: bold;
  color: #333;
  margin-bottom: 4px;
}

.stats-detail {
  font-size: 12px;
  color: #999;
}

.task-card .stats-icon {
  color: #1890ff;
}

.info-row {
  margin-bottom: 20px;
}

.card-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
}

:deep(.el-table) {
  font-size: 12px;
}

:deep(.el-table .cell) {
  padding: 0 8px;
}
</style>