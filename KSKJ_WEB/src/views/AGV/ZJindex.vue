<template>
  <div class="car-management">
    <!-- 页面头部 -->
    <div class="page-header">
      <h1>载具管理中心</h1>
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
        <el-tab-pane label="AGV管理" name="agv">
          <router-view v-if="activeTab === 'agv'" />
        </el-tab-pane>
        <el-tab-pane label="PS管理" name="ps">
          <router-view v-if="activeTab === 'ps'" />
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
const activeTab = ref('agv')

// 根据当前路由设置活跃标签页
const setActiveTabFromRoute = () => {
  const path = route.path
  if (path.includes('/car/agv') || path === '/car') {
    activeTab.value = 'agv'
  } else if (path.includes('/car/ps')) {
    activeTab.value = 'ps'
  }
}

// 标签页切换处理
const handleTabChange = (tabName: string) => {
  router.push(`/car/${tabName}`)
}

// 刷新处理
const handleRefresh = () => {
  ElMessage.success('数据已刷新')
  // 这里可以添加刷新逻辑，比如重新加载当前页面的数据
  // 可以通过事件总线或provide/inject通知子组件刷新
  window.dispatchEvent(new CustomEvent('car-management-refresh'))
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
.car-management {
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

/* 响应式设计 */
@media (max-width: 768px) {
  .page-header {
    flex-direction: column;
    gap: 16px;
    align-items: flex-start;
  }
  
  .header-actions {
    width: 100%;
    justify-content: flex-end;
  }
}
</style>