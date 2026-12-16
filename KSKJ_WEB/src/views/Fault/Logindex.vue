<template>
  <div class="log-management">
    <!-- 页面头部 -->
    <div class="page-header">
      <h1>日志管理中心</h1>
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
        <el-tab-pane label="系统日志管理" name="system">
          <router-view v-if="activeTab === 'system'" />
        </el-tab-pane>
        <el-tab-pane label="WEB日志管理" name="web">
          <router-view v-if="activeTab === 'web'" />
        </el-tab-pane>
        <el-tab-pane label="TES/RCS日志管理" name="tesorrcs">
          <router-view v-if="activeTab === 'tesorrcs'" />
        </el-tab-pane>
        <el-tab-pane label="WCS-API日志管理" name="api">
          <router-view v-if="activeTab === 'api'" />
        </el-tab-pane>
        <el-tab-pane label="PLC日志管理" name="plc">
          <router-view v-if="activeTab === 'plc'" />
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
const activeTab = ref('system')

// 根据当前路由设置活跃标签页
const setActiveTabFromRoute = () => {
  const path = route.path
  if (path.includes('/log/system') || path === '/log') {
    activeTab.value = 'system'
  } else if (path.includes('/log/web')) {
    activeTab.value = 'web'
  } else if (path.includes('/log/tesorrcs')) {
    activeTab.value = 'tesorrcs'
  } else if (path.includes('/log/api')) {
    activeTab.value = 'api'
  } else if (path.includes('/log/plc')) {
    // nan_T 2026-12-16：PLC 日志 tab 的路由识别，之前缺失导致刷新后回落到系统日志
    activeTab.value = 'plc'
  }
}

// 标签页切换处理
const handleTabChange = (tabName: string) => {
  router.push(`/log/${tabName}`)
}

// 刷新处理
const handleRefresh = () => {
  ElMessage.success('数据已刷新')
  // 这里可以添加刷新逻辑，比如重新加载当前页面的数据
  // 可以通过事件总线或provide/inject通知子组件刷新
  window.dispatchEvent(new CustomEvent('log-management-refresh'))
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
.log-management {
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