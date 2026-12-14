<template>
  <div class="map-management">
    <!-- 页面头部 -->
    <div class="page-header">
      <h1>地图管理中心</h1>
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
        <el-tab-pane label="仓库地图" name="warehouse">
          <router-view v-if="activeTab === 'warehouse'" />
        </el-tab-pane>
        <el-tab-pane label="地图编辑" name="editor">
          <router-view v-if="activeTab === 'editor'" />
        </el-tab-pane>
        <el-tab-pane label="路径规划" name="path-planning">
          <router-view v-if="activeTab === 'path-planning'" />
        </el-tab-pane>
        <el-tab-pane label="位置追踪" name="location-tracking">
          <router-view v-if="activeTab === 'location-tracking'" />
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
const activeTab = ref('warehouse')

// 根据当前路由设置活跃标签页
const setActiveTabFromRoute = () => {
  const path = route.path
  if (path.includes('/map/warehouse')) {
    activeTab.value = 'warehouse'
  } else if (path.includes('/map/editor')) {
    activeTab.value = 'editor'
  } else if (path.includes('/map/path-planning')) {
    activeTab.value = 'path-planning'
  } else if (path.includes('/map/location-tracking')) {
    activeTab.value = 'location-tracking'
  }
}

// 标签页切换处理
const handleTabChange = (tabName: string) => {
  router.push(`/map/${tabName}`)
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
.map-management {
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