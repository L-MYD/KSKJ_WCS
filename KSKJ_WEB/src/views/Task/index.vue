<template>
  <div class="task-management">
    <!-- 页面头部 -->
    <div class="page-header">
      <h1>任务管理中心</h1>
      <div class="header-actions">
        <el-button type="primary" @click="handleRefresh">
          <el-icon><Refresh /></el-icon>
          刷新
        </el-button>
        <el-button @click="handleFullscreen">
          <el-icon><FullScreen /></el-icon>
          全屏
        </el-button>
      </div>
    </div>

    <!-- 功能标签页 -->
    <el-card>
      <el-tabs v-model="activeTab" @tab-change="handleTabChange">
        <!-- nan_T 2026-09-23: 任务创建/调度分配 tab 已移除（对应视图删除） -->
        <el-tab-pane label="执行监控" name="monitoring">
          <router-view v-if="activeTab === 'monitoring'" />
        </el-tab-pane>
        <el-tab-pane label="历史记录" name="history">
          <router-view v-if="activeTab === 'history'" />
        </el-tab-pane>
        <el-tab-pane label="WMS上报记录" name="wmsReport">
          <router-view v-if="activeTab === 'wmsReport'" />
        </el-tab-pane>
        <!-- nan_T 2026-12-15：拣选待下发任务监控（sorting_pending_task） -->
        <el-tab-pane label="拣选待下发" name="sortingPending">
          <router-view v-if="activeTab === 'sortingPending'" />
        </el-tab-pane>
        <!-- NAN_T 2026-10-14: 紧急任务 tab（紧急出库/紧急入库/紧急补空托盘垛，均不上报WMS） -->
        <el-tab-pane label="紧急任务" name="emergency">
          <router-view v-if="activeTab === 'emergency'" />
        </el-tab-pane>
      </el-tabs>
    </el-card>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { ElMessage } from 'element-plus'

const route = useRoute()
const router = useRouter()
// nan_T 2026-09-23: 默认 tab 改为 monitoring（TaskCreation/TaskScheduling 视图已删除）
const activeTab = ref('monitoring')

// 根据当前路由设置活跃标签页
const setActiveTabFromRoute = () => {
  const path = route.path
  if (path.includes('/task/monitoring')) {
    activeTab.value = 'monitoring'
  } else if (path.includes('/task/history')) {
    activeTab.value = 'history'
  } else if (path.includes('/task/wmsReport')) {
    activeTab.value = 'wmsReport'
  } else if (path.includes('/task/sortingPending')) {
    // nan_T 2026-12-15: 拣选待下发任务监控
    activeTab.value = 'sortingPending'
  } else if (path.includes('/task/emergency')) {
    // NAN_T 2026-10-14: 紧急任务 tab
    activeTab.value = 'emergency'
  }
}

// 标签页切换处理
const handleTabChange = (tabName: string) => {
  router.push(`/task/${tabName}`)
}

// 刷新处理
const handleRefresh = () => {
  ElMessage.success('数据已刷新')
  // 这里可以添加刷新逻辑
}

// 全屏处理
const handleFullscreen = () => {
  if (document.fullscreenElement) {
    document.exitFullscreen()
  } else {
    document.documentElement.requestFullscreen()
  }
}

// 监听路由变化
watch(() => route.path, () => {
  setActiveTabFromRoute()
}, { immediate: true })

onMounted(() => {
  setActiveTabFromRoute()
})
</script>

<style scoped>
.task-management {
  padding: 0;
}

.page-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 20px;
}

.page-header h1 {
  margin: 0;
  color: #333;
  font-size: 24px;
  font-weight: 500;
}

.header-actions {
  display: flex;
  gap: 12px;
}

:deep(.el-tabs__content) {
  padding: 0;
}
</style> 