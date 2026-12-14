<template>
  <div class="container-management">
    <!-- 页面头部 -->
    <div class="page-header">
      <h1>料箱管理中心</h1>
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
        <el-tab-pane label="库存管理" name="inventory">
          <InventoryManagement v-if="activeTab === 'inventory'" />
        </el-tab-pane>
        <el-tab-pane label="位置追踪" name="tracking">
          <LocationTracking v-if="activeTab === 'tracking'" />
        </el-tab-pane>
        <el-tab-pane label="状态监控" name="monitoring">
          <StatusMonitoring v-if="activeTab === 'monitoring'" />
        </el-tab-pane>
        <el-tab-pane label="历史记录" name="history">
          <ContainerHistory v-if="activeTab === 'history'" />
        </el-tab-pane>
      </el-tabs>
    </el-card>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { ElMessage } from 'element-plus'
import InventoryManagement from './components/InventoryManagement.vue'
import LocationTracking from './components/LocationTracking.vue'
import StatusMonitoring from './components/StatusMonitoring.vue'
import ContainerHistory from './components/ContainerHistory.vue'

const route = useRoute()
const router = useRouter()

const activeTab = ref('inventory')

// 根据路由设置活跃标签页
const setActiveTabFromRoute = () => {
  const path = route.path
  if (path.includes('/container/inventory')) {
    activeTab.value = 'inventory'
  } else if (path.includes('/container/tracking')) {
    activeTab.value = 'tracking'
  } else if (path.includes('/container/monitoring')) {
    activeTab.value = 'monitoring'
  } else if (path.includes('/container/history')) {
    activeTab.value = 'history'
  } else {
    activeTab.value = 'inventory'
  }
}

// 标签页切换处理
const handleTabChange = (tabName: string) => {
  const routeMap: Record<string, string> = {
    inventory: '/container/inventory',
    tracking: '/container/tracking',
    monitoring: '/container/monitoring',
    history: '/container/history'
  }
  
  if (routeMap[tabName]) {
    router.push(routeMap[tabName])
  }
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
.container-management {
  padding: 20px;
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