<template>
  <div class="charging-schedule">
    <div class="toolbar">
      <div class="toolbar-left">
        <el-input
          v-model="searchForm.keyword"
          placeholder="搜索AGV ID"
          style="width: 200px;"
          clearable
        >
          <template #prefix>
            <el-icon><Search /></el-icon>
          </template>
        </el-input>
        <el-select v-model="searchForm.status" placeholder="状态筛选" style="width: 120px;" clearable>
          <el-option label="待调度" value="pending" />
          <el-option label="已调度" value="scheduled" />
          <el-option label="充电中" value="charging" />
          <el-option label="已完成" value="completed" />
          <el-option label="已取消" value="cancelled" />
        </el-select>
        <el-button type="primary" @click="handleSearch">
          <el-icon><Search /></el-icon>
          搜索
        </el-button>
      </div>
      <div class="toolbar-right">
        <el-button type="success" @click="handleAutoSchedule">
          <el-icon><Magic /></el-icon>
          自动调度
        </el-button>
        <el-button type="primary" @click="handleAddTask">
          <el-icon><Plus /></el-icon>
          新增任务
        </el-button>
      </div>
    </div>

    <el-table :data="taskList" v-loading="loading" stripe>
      <el-table-column prop="id" label="任务ID" width="140" />
      <el-table-column prop="agvId" label="AGV" width="120" />
      <el-table-column prop="chargingStationId" label="充电桩" width="120">
        <template #default="{ row }">
          {{ row.chargingStationId || '未分配' }}
        </template>
      </el-table-column>
      <el-table-column prop="priority" label="优先级" width="100">
        <template #default="{ row }">
          <el-tag :type="getPriorityType(row.priority)">
            {{ getPriorityText(row.priority) }}
          </el-tag>
        </template>
      </el-table-column>
      <el-table-column prop="currentBattery" label="当前电量" width="100">
        <template #default="{ row }">
          {{ row.currentBattery }}%
        </template>
      </el-table-column>
      <el-table-column prop="targetBattery" label="目标电量" width="100">
        <template #default="{ row }">
          {{ row.targetBattery }}%
        </template>
      </el-table-column>
      <el-table-column prop="estimatedDuration" label="预计时长" width="100">
        <template #default="{ row }">
          {{ row.estimatedDuration }}分钟
        </template>
      </el-table-column>
      <el-table-column prop="status" label="状态" width="100">
        <template #default="{ row }">
          <el-tag :type="getStatusType(row.status)">
            {{ getStatusText(row.status) }}
          </el-tag>
        </template>
      </el-table-column>
      <el-table-column prop="requestTime" label="请求时间" width="160" />
      <el-table-column label="操作" width="150" fixed="right">
        <template #default="{ row }">
          <el-button 
            type="text" 
            size="small" 
            @click="handleEdit(row)"
            :disabled="row.status === 'completed' || row.status === 'cancelled'"
          >
            编辑
          </el-button>
          <el-button 
            type="text" 
            size="small" 
            style="color: #f56c6c;"
            @click="handleCancel(row)"
            :disabled="row.status === 'completed' || row.status === 'cancelled'"
          >
            取消
          </el-button>
        </template>
      </el-table-column>
    </el-table>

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

    <!-- 任务编辑对话框 -->
    <el-dialog
      v-model="editVisible"
      :title="isEdit ? '编辑调度任务' : '新增调度任务'"
      width="600px"
    >
      <el-form :model="taskForm" label-width="100px">
        <el-form-item label="AGV ID">
          <el-input v-model="taskForm.agvId" placeholder="请输入AGV ID" />
        </el-form-item>
        <el-form-item label="优先级">
          <el-select v-model="taskForm.priority" placeholder="请选择优先级">
            <el-option label="低" value="low" />
            <el-option label="中" value="medium" />
            <el-option label="高" value="high" />
            <el-option label="紧急" value="urgent" />
          </el-select>
        </el-form-item>
        <el-form-item label="当前电量">
          <el-input-number v-model="taskForm.currentBattery" :min="0" :max="100" />
          <span style="margin-left: 8px;">%</span>
        </el-form-item>
        <el-form-item label="目标电量">
          <el-input-number v-model="taskForm.targetBattery" :min="0" :max="100" />
          <span style="margin-left: 8px;">%</span>
        </el-form-item>
        <el-form-item label="预计时长">
          <el-input-number v-model="taskForm.estimatedDuration" :min="1" />
          <span style="margin-left: 8px;">分钟</span>
        </el-form-item>
        <el-form-item label="充电原因">
          <el-input v-model="taskForm.reason" placeholder="请输入充电原因" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="editVisible = false">取消</el-button>
        <el-button type="primary" @click="handleSaveTask">保存</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted, reactive } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import { chargingApi } from '@/api'
import type { ChargingScheduleTask } from '@/types'

const loading = ref(false)
const taskList = ref<ChargingScheduleTask[]>([])
const editVisible = ref(false)
const isEdit = ref(false)
const currentTask = ref<ChargingScheduleTask | null>(null)

const searchForm = reactive({
  keyword: '',
  status: ''
})

const pagination = reactive({
  page: 1,
  pageSize: 10,
  total: 0
})

// nan_T 2026-09-23: 加 Partial<ChargingScheduleTask> 类型注解，避免 priority 被推断为 string 导致 createScheduleTask 参数不匹配
const taskForm = reactive<Partial<ChargingScheduleTask>>({
  agvId: '',
  priority: 'medium',
  currentBattery: 20,
  targetBattery: 90,
  estimatedDuration: 60,
  reason: ''
})

const getStatusText = (status: string) => {
  const map: Record<string, string> = {
    pending: '待调度',
    scheduled: '已调度',
    charging: '充电中',
    completed: '已完成',
    cancelled: '已取消'
  }
  return map[status] || status
}

const getStatusType = (status: string) => {
  const map: Record<string, string> = {
    pending: 'warning',
    scheduled: 'primary',
    charging: 'success',
    completed: 'info',
    cancelled: 'danger'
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

const loadData = async () => {
  loading.value = true
  try {
    const params = {
      page: pagination.page,
      pageSize: pagination.pageSize,
      keyword: searchForm.keyword,
      status: searchForm.status
    }
    const response = await chargingApi.getScheduleTasks(params)
    taskList.value = response.data.list
    pagination.total = response.data.total
  } catch (error) {
    console.error('加载调度任务失败:', error)
  } finally {
    loading.value = false
  }
}

const handleSearch = () => {
  pagination.page = 1
  loadData()
}

const handleAutoSchedule = async () => {
  try {
    const response = await chargingApi.autoSchedule()
    ElMessage.success(response.data.message)
    loadData()
  } catch (error) {
    console.error('自动调度失败:', error)
    ElMessage.error('自动调度失败')
  }
}

const handleAddTask = () => {
  isEdit.value = false
  Object.assign(taskForm, {
    agvId: '',
    priority: 'medium',
    currentBattery: 20,
    targetBattery: 90,
    estimatedDuration: 60,
    reason: ''
  })
  editVisible.value = true
}

const handleEdit = (row: ChargingScheduleTask) => {
  isEdit.value = true
  currentTask.value = row
  Object.assign(taskForm, {
    agvId: row.agvId,
    priority: row.priority,
    currentBattery: row.currentBattery,
    targetBattery: row.targetBattery,
    estimatedDuration: row.estimatedDuration,
    reason: row.reason
  })
  editVisible.value = true
}

const handleSaveTask = async () => {
  try {
    if (isEdit.value && currentTask.value) {
      await chargingApi.updateScheduleTask(currentTask.value.id, taskForm)
      ElMessage.success('更新成功')
    } else {
      await chargingApi.createScheduleTask(taskForm)
      ElMessage.success('创建成功')
    }
    editVisible.value = false
    loadData()
  } catch (error) {
    console.error('保存任务失败:', error)
    ElMessage.error('保存任务失败')
  }
}

const handleCancel = async (row: ChargingScheduleTask) => {
  try {
    await ElMessageBox.confirm(
      `确定要取消调度任务 "${row.id}" 吗？`,
      '确认取消',
      {
        confirmButtonText: '确定',
        cancelButtonText: '取消',
        type: 'warning'
      }
    )
    await chargingApi.cancelScheduleTask(row.id)
    ElMessage.success('取消成功')
    loadData()
  } catch (error) {
    if (error !== 'cancel') {
      console.error('取消任务失败:', error)
      ElMessage.error('取消任务失败')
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

onMounted(() => {
  loadData()
})
</script>

<style scoped>
.charging-schedule {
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
  gap: 12px;
}

.toolbar-right {
  display: flex;
  gap: 12px;
}

.pagination-container {
  display: flex;
  justify-content: center;
  margin-top: 20px;
}
</style> 