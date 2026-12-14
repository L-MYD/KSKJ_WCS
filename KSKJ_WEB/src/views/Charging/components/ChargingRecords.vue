<template>
  <div class="charging-records">
    <div class="toolbar">
      <el-input
        v-model="searchForm.keyword"
        placeholder="搜索充电桩或AGV"
        style="width: 200px;"
        clearable
      >
        <template #prefix>
          <el-icon><Search /></el-icon>
        </template>
      </el-input>
      <el-select v-model="searchForm.status" placeholder="状态筛选" style="width: 120px;" clearable>
        <el-option label="充电中" value="charging" />
        <el-option label="已完成" value="completed" />
        <el-option label="中断" value="interrupted" />
        <el-option label="失败" value="failed" />
      </el-select>
      <el-button type="primary" @click="handleSearch">
        <el-icon><Search /></el-icon>
        搜索
      </el-button>
    </div>

    <el-table :data="recordList" v-loading="loading" stripe>
      <el-table-column prop="id" label="记录ID" width="140" />
      <el-table-column prop="chargingStationId" label="充电桩" width="120" />
      <el-table-column prop="agvId" label="AGV" width="120" />
      <el-table-column prop="startTime" label="开始时间" width="160" />
      <el-table-column prop="endTime" label="结束时间" width="160" />
      <el-table-column prop="duration" label="时长" width="80">
        <template #default="{ row }">
          {{ row.duration }}分钟
        </template>
      </el-table-column>
      <el-table-column prop="energyDelivered" label="电量" width="100">
        <template #default="{ row }">
          {{ row.energyDelivered }}kWh
        </template>
      </el-table-column>
      <el-table-column prop="status" label="状态" width="100">
        <template #default="{ row }">
          <el-tag :type="getStatusType(row.status)">
            {{ getStatusText(row.status) }}
          </el-tag>
        </template>
      </el-table-column>
      <el-table-column prop="cost" label="费用" width="100">
        <template #default="{ row }">
          ¥{{ row.cost }}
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
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted, reactive } from 'vue'
import { chargingApi } from '@/api'
import type { ChargingRecord } from '@/types'

const loading = ref(false)
const recordList = ref<ChargingRecord[]>([])

const searchForm = reactive({
  keyword: '',
  status: ''
})

const pagination = reactive({
  page: 1,
  pageSize: 10,
  total: 0
})

const getStatusText = (status: string) => {
  const map: Record<string, string> = {
    charging: '充电中',
    completed: '已完成',
    interrupted: '中断',
    failed: '失败'
  }
  return map[status] || status
}

const getStatusType = (status: string) => {
  const map: Record<string, string> = {
    charging: 'primary',
    completed: 'success',
    interrupted: 'warning',
    failed: 'danger'
  }
  return map[status] || 'info'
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
    const response = await chargingApi.getChargingRecords(params)
    recordList.value = response.data.list
    pagination.total = response.data.total
  } catch (error) {
    console.error('加载充电记录失败:', error)
  } finally {
    loading.value = false
  }
}

const handleSearch = () => {
  pagination.page = 1
  loadData()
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
.charging-records {
  padding: 0;
}

.toolbar {
  display: flex;
  gap: 12px;
  margin-bottom: 20px;
  padding: 16px;
  background: #f8f9fa;
  border-radius: 8px;
}

.pagination-container {
  display: flex;
  justify-content: center;
  margin-top: 20px;
}
</style> 